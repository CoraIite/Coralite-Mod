using Coralite.Content.Bosses.VanillaReinforce.NightmarePlantera.Core;
using Coralite.Core;
using Coralite.Helpers;
using InnoVault.StateMachines;
using System;
using Terraria;

namespace Coralite.Content.Bosses.VanillaReinforce.NightmarePlantera.States
{
    /// <summary>
    /// 蝙蝠与乌鸦：二阶段最长的一手（约 9 秒）。绕着玩家大圈巡航，左右夹击的蝙蝠封走位、瞄准的蝙蝠逼移动、
    /// 绕圈的乌鸦占空间；撒满之后淡出瞬移到侧面爆一圈蝙蝠，再原地收束自旋补两圈，最后贴身绕小圈收招。<br/>
    /// 节拍：淡出 45 → 就位 30 → 撒弹绕行 320（末 45 帧淡出）→ 收束自旋 120 → 收招 40。<br/>
    /// 原 <c>BatsAndCrows</c>（Phase.P2_Dream.cs:978-1201，224 行的单体方法，这里按拍拆开）。
    /// </summary>
    [VaultState((int)NightmarePlanteraStateId.batsAndCrows, typeof(NightmarePlanteraContext))]
    internal sealed class NPDreamBatsAndCrowsState : NPDreamStateBase
    {
        /// <summary>每一拍自己摆触手（收束段要绕本体转 3 圈），外壳不能再摆一次。</summary>
        protected override bool AutoTentacle => false;

        private enum Beat
        {
            /// <summary>淡出瞬移</summary>
            Fade,
            /// <summary>就位（转到轨道上）</summary>
            Settle,
            /// <summary>绕行撒弹</summary>
            Orbit,
            /// <summary>收束自旋</summary>
            Spin,
            /// <summary>贴身收招</summary>
            Recover,
        }

        public override NightmarePlanteraStateId StateIndex => NightmarePlanteraStateId.batsAndCrows;

        private Beat CurrentBeat => (Beat)BeatIndex;

        protected override void Phase2Update(VaultStateMachine<NightmarePlanteraContext> machine, NightmarePlanteraContext ctx)
        {
            switch (CurrentBeat)
            {
                case Beat.Fade:
                    FadeBeat(ctx);
                    break;
                case Beat.Settle:
                    SettleBeat(ctx);
                    break;
                case Beat.Orbit:
                    OrbitBeat(ctx);
                    break;
                case Beat.Spin:
                    SpinBeat(ctx);
                    break;
                default:
                    RecoverBeat(ctx);
                    break;
            }
        }

        private void FadeBeat(NightmarePlanteraContext ctx)
        {
            NightmarePlantera boss = ctx.Boss;
            NPC npc = ctx.Npc;

            boss.NormallySetTentacle();

            if (!FadeTickP2(ctx,
                () => boss.PickTargetTeleportOffset(600, 800),
                postTeleport: () =>
                {
                    npc.rotation = (ctx.TargetCenter - npc.Center).ToRotation();
                    // ShootCount 存的是"本体相对玩家的方位角"，绕行段用它当轨道基准角。
                    ctx.ShootCount = (npc.Center - ctx.TargetCenter).ToRotation();
                }))
            {
                return;
            }

            SwitchBeat(ctx, (int)Beat.Settle);
        }

        /// <summary>就位：先沿轨道转 30 帧，再把轨道基准角重新对齐到当前方位，避免撒弹段一开始就横穿玩家。</summary>
        private void SettleBeat(NightmarePlanteraContext ctx)
        {
            Orbit(ctx);

            if (Timer <= 30)
            {
                return;
            }

            ctx.ShootCount = (ctx.Npc.Center - ctx.TargetCenter).ToRotation();
            SwitchBeat(ctx, (int)Beat.Orbit);
        }

        private void OrbitBeat(NightmarePlanteraContext ctx)
        {
            NPC npc = ctx.Npc;
            NightmarePlantera boss = ctx.Boss;
            Orbit(ctx);

            float targetRot = (ctx.TargetCenter - npc.Center).ToRotation();
            int damage = NightmarePlanteraDirector.P2SparkleDamage();

            if (Timer % 10 == 0)
            {
                for (int i = -1; i < 2; i += 2)
                {
                    float angle = targetRot + (i * 0.6f)
                        + boss.NextAttackFloat(-0.04f, 0.04f);
                    npc.NewProjectileInAI_Server<NightmareBat>(boss.GetPhase1MousePos(),
                        angle.ToRotationVector2() * 18f, damage, 1, -1, boss.ZenithProjSeed(), 0);
                }

                ctx.NetUpdate();
                Helper.PlayPitched(CoraliteSoundID.Fairy_NPCHit5, npc.Center, pitch: 0.2f);
            }

            if (Timer > 20 && Timer % 20 == 0)
            {
                float angle = targetRot + boss.NextAttackFloat(-0.55f, 0.55f);
                npc.NewProjectileInAI_Server<NightmareBat>(boss.GetPhase1MousePos(),
                    angle.ToRotationVector2() * 10f, damage, 1, -1, boss.ZenithProjSeed(), 0);
                ctx.NetUpdate();
            }

            if (Timer > 40 && Timer % 28 == 0)
            {
                float rot = boss.NextAttackFloat(MathHelper.TwoPi);
                for (int i = 0; i < 3; i++)
                {
                    npc.NewProjectileInAI_Server<NightmareCrow>(boss.GetPhase1MousePos(),
                        (rot + (i * MathHelper.TwoPi / 3)).ToRotationVector2() * 11f,
                        damage, 1, -1, boss.ZenithProjSeedNeg2(), 0,
                        boss.NextAttackFromList(-1, 1) * 0.017f);
                }

                ctx.NetUpdate();
                Helper.PlayPitched(CoraliteSoundID.BloodThron_Item113, npc.Center, pitch: 0.2f);
            }

            SpinFadeOut(ctx, 320, npc.Center);

            if (Timer <= 320)
            {
                return;
            }

            Land(ctx);
            SwitchBeat(ctx, (int)Beat.Spin);
        }

        /// <summary>落点：玩家侧方 680~820、上下随机 200 内，垂直下落并当场炸一圈蝙蝠。</summary>
        private static void Land(NightmarePlanteraContext ctx)
        {
            NightmarePlantera boss = ctx.Boss;
            NPC npc = ctx.Npc;

            npc.velocity = new Vector2(0, 48f);
            boss.alpha = 1;
            boss.canDrawWarp = false;

            int direction = Math.Sign(ctx.TargetCenter.X - npc.Center.X);
            npc.Center = ctx.TargetCenter + new Vector2(
                direction * boss.AttackRandom.Next(680, 820),
                boss.AttackRandom.Next(-200, 200));
            npc.rotation = MathHelper.PiOver2;

            SnapTentacles(ctx);
            ctx.ShootCount = (npc.Center - ctx.TargetCenter).ToRotation();

            BatRing(ctx, 10f, 1, 0.015f);
        }

        /// <summary>收束自旋：转速由 0.35 衰减到 0，每 30 帧一圈蝙蝠（自转方向交替）、每 55 帧一圈乌鸦。</summary>
        private void SpinBeat(NightmarePlanteraContext ctx)
        {
            NPC npc = ctx.Npc;
            NightmarePlantera boss = ctx.Boss;
            Vector2 center = npc.Center;
            float rolling = 120f;

            float rotFactor = Math.Clamp(1 - (Timer / rolling), 0, 1);
            npc.rotation += rotFactor * 0.35f;

            CircleMovement(ctx, Timer, 640f, 40f,
                0.4f, 720f,
                0.14f, ctx.ShootCount);

            SpinFog(ctx);
            SpinTentacles(ctx, center, npc.Center, Timer / rolling, 3f);

            if (Timer % 30 == 0)
            {
                BatRing(ctx, 10f, 0,
                    (Timer % 60 == 0 ? 1 : -1) * 0.015f);
            }

            if (Timer > 20 && Timer % 55 == 0)
            {
                int damage = NightmarePlanteraDirector.P2SparkleDamage();
                for (int i = 0; i < NightmarePlanteraDirector.P2BatsRingCount; i++)
                {
                    npc.NewProjectileInAI_Server<NightmareCrow>(boss.GetPhase1MousePos(),
                        (npc.rotation + (i * MathHelper.TwoPi / NightmarePlanteraDirector.P2BatsRingCount)).ToRotationVector2()
                            * 12f,
                        damage, 1, -1, boss.ZenithProjSeed(), 0, -0.0175f);
                }

                ctx.NetUpdate();
                Helper.PlayPitched(CoraliteSoundID.BloodThron_Item113, npc.Center, pitch: 0.2f);
            }

            if (Timer > rolling)
            {
                SwitchBeat(ctx, (int)Beat.Recover);
            }
        }

        private void RecoverBeat(NightmarePlanteraContext ctx)
        {
            ctx.Boss.DoRotation(0.3f);
            CircleMovement(ctx, Timer, 100f, 30f);
            ctx.Boss.NormallySetTentacle();
        }

        /// <summary>沿 ShootCount 基准角的大圈巡航，全招通用。</summary>
        private void Orbit(NightmarePlanteraContext ctx)
        {
            ctx.Boss.NormallySetTentacle();
            CircleMovement(ctx, Timer, 650f, 56f,
                0.7f, 550f,
                0.34f, ctx.ShootCount);
            ctx.Boss.DoRotation(0.3f);
        }

        /// <summary>以本体头朝向为基准炸一圈 7 只蝙蝠。</summary>
        private static void BatRing(NightmarePlanteraContext ctx, float speed, float ai1, float spin)
        {
            NPC npc = ctx.Npc;
            NightmarePlantera boss = ctx.Boss;
            int damage = NightmarePlanteraDirector.P2SparkleDamage();

            for (int i = 0; i < NightmarePlanteraDirector.P2BatsRingCount; i++)
            {
                npc.NewProjectileInAI_Server<NightmareBat>(boss.GetPhase1MousePos(),
                    (npc.rotation + (i * MathHelper.TwoPi / NightmarePlanteraDirector.P2BatsRingCount)).ToRotationVector2() * speed,
                    damage, 1, -1, boss.ZenithProjSeedNeg2(), ai1, spin);
            }

            ctx.NetUpdate();
            Helper.PlayPitched(CoraliteSoundID.BloodThron_Item113, npc.Center, pitch: 0.2f);
        }

        protected override IVaultState<NightmarePlanteraContext> AuthorityUpdate(VaultStateMachine<NightmarePlanteraContext> machine, NightmarePlanteraContext ctx)
            => CurrentBeat == Beat.Recover && Timer > 40
                ? NPDreamP2State.Commit(ctx)
                : null;
    }
}
