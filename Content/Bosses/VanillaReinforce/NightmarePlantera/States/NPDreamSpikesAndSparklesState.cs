using Coralite.Content.Bosses.VanillaReinforce.NightmarePlantera.Core;
using Coralite.Core.Systems.BossStateSystem;
using Coralite.Helpers;
using InnoVault.StateMachines;
using System;
using Terraria;

namespace Coralite.Content.Bosses.VanillaReinforce.NightmarePlantera.States
{
    /// <summary>
    /// 尖刺与闪光：瞬移到玩家一侧，落地先在对侧铺开一排 8 个尖刺洞封掉退路，随后沿半径 850 的半圆轨道缓摆，
    /// 每 12 帧补两个带预测提前量的尖刺洞、每 28 帧吐一发噩梦光，逼玩家在越来越窄的缝里走位。<br/>
    /// 节拍：淡出 45 → 铺刺与吐光 300 → 收招 30。<br/>
    /// 公平阀：尖刺洞都有 60~120 帧的生长预警，本体全程在远处不逼身。<br/>
    /// 原 <c>SpikesAndSparkles</c>（Phase.P2_Dream.cs:1305-1394）。
    /// </summary>
    [VaultState((int)NightmarePlanteraStateId.spikesAndSparkles, typeof(NightmarePlanteraContext))]
    internal sealed class NPDreamSpikesAndSparklesState : NPDreamStateBase
    {
        private enum Beat
        {
            /// <summary>淡出瞬移 + 铺开首排尖刺</summary>
            Fade,
            /// <summary>绕行补刺</summary>
            Body,
            /// <summary>收招</summary>
            Recover,
        }

        public override NightmarePlanteraStateId StateIndex => NightmarePlanteraStateId.spikesAndSparkles;

        private Beat CurrentBeat => (Beat)BeatIndex;

        /// <summary>贴着玩家哪一侧摆（0 = 右、1 = 左）。掷骰在瞬移那一刻，必须过线（C3）。</summary>
        private int side;

        public override void WriteHot(NightmarePlanteraContext ctx)
        {
            base.WriteHot(ctx);
            ctx.Hot[BossSlots.A] = side;
        }

        public override void ReadHot(NightmarePlanteraContext ctx)
        {
            base.ReadHot(ctx);
            side = (int)ctx.Hot[BossSlots.A];
        }

        protected override void Phase2Update(VaultStateMachine<NightmarePlanteraContext> machine, NightmarePlanteraContext ctx)
        {
            switch (CurrentBeat)
            {
                case Beat.Fade:
                    FadeBeat(ctx);
                    break;
                case Beat.Body:
                    BodyBeat(ctx);
                    break;
                default:
                    ctx.Boss.DoRotation(0.3f);
                    CircleMovement(ctx, Timer, 650f, 56f,
                        0.7f, 550f,
                        0.34f, ctx.ShootCount);
                    break;
            }
        }

        /// <summary>
        /// 落点在刚掷出的那一侧 700~800（旧式 <c>((SonState-1)*Pi).ToRotationVector2()</c>，<c>SonState</c> 已在
        /// <c>OnTeleport</c> 里掷成 1 或 2），落地立刻在对侧铺刺。
        /// </summary>
        private void FadeBeat(NightmarePlanteraContext ctx)
        {
            NightmarePlantera boss = ctx.Boss;
            NPC npc = ctx.Npc;

            if (!FadeTickP2(ctx,
                () => ctx.TargetCenter + ((side * MathHelper.Pi).ToRotationVector2()
                    * boss.NextAttackFloat(700, 800)),
                onTeleport: () =>
                {
                    side = boss.AttackRandom.Next(1, 3) - 1;
                    npc.rotation = (ctx.TargetCenter - npc.Center).ToRotation();
                    // 旧代码把 3~4 写进 ShootCount 却没有再读过；抽取本身要保留，否则后续随机序列会整体错位。
                    ctx.ShootCount = boss.AttackRandom.Next(3, 5);
                    OpeningHoles(ctx);
                }))
            {
                return;
            }

            SwitchBeat(ctx, (int)Beat.Body);
        }

        /// <summary>落地首排：8 个尖刺洞在本体对侧扇形铺开，全部朝玩家方向生长。</summary>
        private void OpeningHoles(NightmarePlanteraContext ctx)
        {
            NPC npc = ctx.Npc;
            NightmarePlantera boss = ctx.Boss;
            float rot = (side * MathHelper.Pi) + MathHelper.Pi;
            int damage = NightmarePlanteraDirector.P2SparkleDamage();
            int half = 8 / 2;

            for (int i = -half; i < half; i++)
            {
                Vector2 dir = (rot + (i * 0.4f)).ToRotationVector2();
                Vector2 pos = ctx.TargetCenter
                    + (dir * boss.NextAttackFloat(500, 800))
                    + ((ctx.Target?.velocity ?? Vector2.Zero) * 15f);

                npc.NewProjectileInAI_Server<ConfusionHole>(pos, -dir, damage, 0, npc.target,
                    120f, boss.ZenithProjSeed(),
                    boss.AttackRandom.Next(800, 1200));
            }

            ctx.NetUpdate();
        }

        private void BodyBeat(NightmarePlanteraContext ctx)
        {
            NPC npc = ctx.Npc;
            NightmarePlantera boss = ctx.Boss;

            ctx.DeclareRotationTowardsTarget(0.3f);

            float angle = (side * MathHelper.Pi)
                + (MathHelper.PiOver4 / 2 * MathF.Sin(Timer * 0.0314f));
            ctx.DeclareApproach(ctx.TargetCenter + (angle.ToRotationVector2() * 850f),
                0.08f, 30f,
                0.25f, 400f);

            int damage = NightmarePlanteraDirector.P2SparkleDamage();

            if (Timer % 12 == 0)
            {
                // 提前量按玩家速度的平方缩放：站着不动不会被预判，跑得越快洞铺得越远。
                Vector2 velocity = ctx.Target?.velocity ?? Vector2.Zero;
                Vector2 future = velocity * velocity.Length() * 3f;
                Vector2 aim = ctx.TargetCenter + future;

                Vector2 pos = aim
                    + (npc.rotation.ToRotationVector2().RotatedBy(boss.NextAttackFloat(-0.4f, 0.4f))
                        * boss.NextAttackFloat(500, 800));
                npc.NewProjectileInAI_Server<ConfusionHole>(pos, (aim - pos).SafeNormalize(Vector2.Zero), damage, 0, npc.target,
                    boss.AttackRandom.Next(60, 80),
                    boss.ZenithProjSeed(),
                    boss.AttackRandom.Next(600, 900));

                float upDown = (Timer % 24 == 0 ? 0 : MathHelper.Pi)
                    + boss.NextAttackFloat(MathHelper.PiOver2 - 0.3f,
                        MathHelper.PiOver2 + 0.3f);
                pos = aim + (upDown.ToRotationVector2()
                    * boss.AttackRandom.Next(500, 700));
                npc.NewProjectileInAI_Server<ConfusionHole>(pos,
                    (aim - pos).SafeNormalize(Vector2.Zero).RotatedBy(boss.NextAttackFloat(-0.2f, 0.2f)),
                    damage, 0, npc.target, 75f, boss.ZenithProjSeed(),
                    boss.AttackRandom.Next(800, 1200));

                ctx.NetUpdate();
            }

            if (Timer % 28 == 0)
            {
                npc.NewProjectileInAI_Server<NightmareSparkle_Normal>(npc.Center, npc.rotation.ToRotationVector2(), damage, 0);
                ctx.NetUpdate();
            }

            if (Timer <= 300)
            {
                return;
            }

            ctx.ShootCount = (npc.Center - ctx.TargetCenter).ToRotation();
            SwitchBeat(ctx, (int)Beat.Recover);
        }

        protected override IVaultState<NightmarePlanteraContext> AuthorityUpdate(VaultStateMachine<NightmarePlanteraContext> machine, NightmarePlanteraContext ctx)
            => CurrentBeat == Beat.Recover && Timer > 30
                ? NPDreamP2State.Commit(ctx)
                : null;
    }
}
