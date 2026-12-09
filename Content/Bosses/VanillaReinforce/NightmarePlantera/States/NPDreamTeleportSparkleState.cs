using Coralite.Content.Bosses.VanillaReinforce.NightmarePlantera.Core;
using Coralite.Core;
using Coralite.Core.Systems.BossStateSystem;
using Coralite.Helpers;
using InnoVault.StateMachines;
using System;
using Terraria;

namespace Coralite.Content.Bosses.VanillaReinforce.NightmarePlantera.States
{
    /// <summary>
    /// 瞬移闪光：贴脸瞬移 → 退到 650 处扇形吐光 → 远瞬移 → 绕玩家两整圈边转边钉刺 → 再贴脸两次吐光 → 收招。<br/>
    /// 节拍（旧 <c>SonState</c> 0~7 原样保留）：近瞬移 → 吐光 65 → 远瞬移 → 自旋 240 → 近瞬移 → 吐光 65 → 近瞬移 → 收招 25。<br/>
    /// 原 <c>TeleportSparkle</c>（Phase.P2_Dream.cs:1645-1778）。
    /// </summary>
    [VaultState((int)NightmarePlanteraStateId.teleportSparkle, typeof(NightmarePlanteraContext))]
    internal sealed class NPDreamTeleportSparkleState : NPDreamStateBase
    {
        public override NightmarePlanteraStateId StateIndex => NightmarePlanteraStateId.teleportSparkle;

        /// <summary>拍号直接沿用旧 <c>SonState</c> 的 0~7 编号：它本来就是一串线性节拍，<c>BeatIndex</c> 已随热字段过线。</summary>
        protected override void Phase2Update(VaultStateMachine<NightmarePlanteraContext> machine, NightmarePlanteraContext ctx)
        {
            switch (BeatIndex)
            {
                case 1:
                case 5:
                    VolleyBeat(ctx);
                    break;
                case 2:
                    FarTeleportBeat(ctx);
                    break;
                case 3:
                    SpinBeat(ctx);
                    break;
                case 7:
                    RecoverBeat(ctx);
                    break;
                default:
                    NearTeleportBeat(ctx);
                    break;
            }
        }

        /// <summary>贴脸瞬移：落到玩家前进方向 150~200，落地把速度朝背离玩家的方向推一格，准备退开吐光。</summary>
        private void NearTeleportBeat(NightmarePlanteraContext ctx)
        {
            NPC npc = ctx.Npc;

            if (!FadeTickP2(ctx,
                () => ctx.Boss.PickTargetTeleportOffset(150f, 200f),
                fadeTime: 30,
                postTeleport: () =>
                {
                    npc.rotation = (ctx.TargetCenter - npc.Center).ToRotation();
                    npc.velocity = (npc.rotation + MathHelper.Pi).ToRotationVector2();
                    ctx.ShootCount = npc.rotation + MathHelper.Pi;
                }))
            {
                return;
            }

            SwitchBeat(ctx, BeatIndex + 1);
        }

        /// <summary>退到 650 处，每 15 帧吐一扇噩梦光，扇宽随时间变宽。</summary>
        private void VolleyBeat(NightmarePlanteraContext ctx)
        {
            NPC npc = ctx.Npc;
            ctx.Boss.DoRotation(0.3f);

            ctx.DeclareApproach(ctx.TargetCenter + (ctx.ShootCount.ToRotationVector2() * 650f),
                0.08f, 30f,
                0.25f, 400f);

            if (Timer > 15 && Timer % 15 == 0)
            {
                float howmany = 3f
                    * ((Timer - 25f) / 15) / 2f;
                int damage = NightmarePlanteraDirector.P2SparkleDamage();

                for (float i = -(int)howmany; i < howmany; i++)
                {
                    npc.NewProjectileInAI_Server<NightmareSparkle_Normal>(npc.Center,
                        (npc.rotation + (i * 0.25f)).ToRotationVector2(), damage, 0);
                }

                ctx.NetUpdate();
                Helper.PlayPitched(CoraliteSoundID.CrystalSerpent_Item109, npc.Center, pitch: -0.5f);
            }

            if (Timer > 65)
            {
                SwitchBeat(ctx, BeatIndex + 1);
            }
        }

        /// <summary>远瞬移：落到 400~600，朝向随机，速度切到轨道切线方向准备自旋。</summary>
        private void FarTeleportBeat(NightmarePlanteraContext ctx)
        {
            NightmarePlantera boss = ctx.Boss;
            NPC npc = ctx.Npc;

            if (!FadeTickP2(ctx,
                () => boss.PickTargetTeleportOffset(400f, 600f),
                fadeTime: 30,
                postTeleport: () =>
                {
                    npc.rotation = boss.NextAttackFloat(MathHelper.TwoPi);
                    ctx.ShootCount = (npc.Center - ctx.TargetCenter).ToRotation();
                    npc.velocity = (ctx.ShootCount + MathHelper.PiOver2).ToRotationVector2();
                }))
            {
                return;
            }

            SwitchBeat(ctx, BeatIndex + 1);
        }

        /// <summary>自旋：240 帧绕玩家两整圈（半径 700），自身每帧转 0.55，每 6 帧朝玩家钉一根摆动的长刺。</summary>
        private void SpinBeat(NightmarePlanteraContext ctx)
        {
            NPC npc = ctx.Npc;
            NightmarePlantera boss = ctx.Boss;
            int rolling = 240;

            npc.rotation += 0.55f;

            float currentRot = ctx.ShootCount + (Timer / (float)rolling * 2f * MathHelper.TwoPi);
            ctx.DeclareApproach(ctx.TargetCenter + (currentRot.ToRotationVector2() * 700f),
                0.35f, 56f,
                0.85f, 300f);

            if (Timer % 6 == 0)
            {
                Vector2 dir = (ctx.TargetCenter - npc.Center).SafeNormalize(Vector2.One);
                float swing = MathF.Cos(Timer / 6 * (MathHelper.TwoPi / 12f))
                    * 1.6f;

                npc.NewProjectileInAI_Server<ConfusionHole>(npc.Center, dir.RotatedBy(swing),
                    NightmarePlanteraDirector.P2SparkleDamage(), 0, npc.target,
                    30f, boss.ZenithProjSeed(), 1300f);
                ctx.NetUpdate();
            }

            if (Timer > rolling)
            {
                SwitchBeat(ctx, BeatIndex + 1);
            }
        }

        /// <summary>收招：25 帧内从 150 拉到 450 并顺时针扫开 PiOver4。</summary>
        private void RecoverBeat(NightmarePlanteraContext ctx)
        {
            float factor = Timer / 25f;
            Vector2 anchor = ctx.TargetCenter
                + ((ctx.ShootCount + (factor * MathHelper.PiOver4)).ToRotationVector2()
                    * Helper.Lerp(150f, 450f, factor));

            ctx.DeclareApproach(anchor, 0.3f, 30f,
                0.25f, 400f);
            ctx.Boss.DoRotation(0.3f);
        }

        protected override IVaultState<NightmarePlanteraContext> AuthorityUpdate(VaultStateMachine<NightmarePlanteraContext> machine, NightmarePlanteraContext ctx)
            => BeatIndex == 7 && Timer > 25f
                ? NPDreamP2State.Commit(ctx)
                : null;
    }
}
