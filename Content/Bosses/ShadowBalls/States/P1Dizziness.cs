using Coralite.Content.Bosses.ShadowBalls.Core;
using Coralite.Content.Particles;
using Coralite.Core;
using Coralite.Core.Systems.BossStateSystem;
using Coralite.Helpers;
using InnoVault.PRT;
using InnoVault.StateMachines;
using Terraria;

namespace Coralite.Content.Bosses.ShadowBalls.States
{
    [VaultState((int)ShadowBallStates.P1Dizziness, typeof(ShadowBallContext))]
    public sealed class P1Dizziness : ShadowBallStateBase
    {
        public override ShadowBallStates StateIndex => ShadowBallStates.P1Dizziness;

        public override void OnEnter(VaultStateMachine<ShadowBallContext> machine, ShadowBallContext ctx)
        {
            base.OnEnter(machine, ctx);

            ctx.Npc.dontTakeDamage = false;

            for (int i = 0; i < 8; i++)
            {
                float r = Main.rand.NextFloat(MathHelper.TwoPi);
                ctx.SpawnMercuryDust(ctx.Npc.Center + r.ToRotationVector2() * Main.rand.NextFloat(12, 30), r);
            }

            //让所有弹幕趋势
            foreach (var proj in Main.ActiveProjectiles)
                if (proj.ModProjectile is IShadowBallProj sbp)
                    sbp.StopAttack();

            ShadowBall.MurcuryLaserSound(ctx.Npc.Center);
            Helper.PlayPitched(CoraliteSoundID.BottleExplosion_Item107, ctx.Npc.Center, pitch: -0.1f, volume: 0.35f);

            PRTLoader.NewParticle<MercuryExplosion>(ctx.Npc.Center, Vector2.Zero, Color.White, 1);
        }

        public override void OnExit(VaultStateMachine<ShadowBallContext> machine, ShadowBallContext ctx)
        {
            ctx.Npc.dontTakeDamage = true;
        }

        public int DizzyTime
            => Helper.ScaleValueForDiffMode(60 * 6, 60 * 6, 60 * 5, 60 * 3);

        protected override void SharedUpdate(VaultStateMachine<ShadowBallContext> machine, ShadowBallContext ctx)
        {
            ctx.SetVelocitySlowDown(0.95f);
            ctx.CoreOffset_BackToCenter(0.1f);
            ctx.Boss.LockDistancePercent = Helper.Lerp(ctx.Boss.LockDistancePercent, 1, 0.15f);

            if (Timer == DizzyTime)
            {
                ctx.Boss.SwitchLockState(ShadowBall.LockStates.Normal);
                return;
            }
            else if (Timer > DizzyTime)
            {
                ctx.Boss.CommonShellBreath(2);

                ctx.Boss.LayerAlpha = Helper.Lerp(ctx.Boss.LayerAlpha, 1f, 0.15f);
                return;
            }

            if (Timer == 1)//眩晕锁环状态，生成眩晕粒子
            {
                ctx.Boss.SwitchLockState(ShadowBall.LockStates.Dizziness);
                for (int i = 0; i < 2; i++)
                    DizzyStar.Spawn(ctx.DizzyStarCenter(), i * MathHelper.TwoPi / 2, DizzyTime, 15, ctx.DizzyStarCenter);
            }

            ctx.SetRotationLetItGo();
            ctx.Boss.ShellBreath_ShowCore(2);
            ctx.Boss.LayerAlpha = Helper.Lerp(ctx.Boss.LayerAlpha, 0.2f, 0.1f);

            //生成水银破碎粒子
            if (Timer % 5 == 0)
            {
                float r = Main.rand.NextFloat(MathHelper.TwoPi);
                Vector2 dir = r.ToRotationVector2();
                ctx.SpawnMercuryDust(ctx.Npc.Center + dir * Main.rand.NextFloat(12, 30), r);

                for (int i = 0; i < 3; i++)
                {
                    dir = dir.RotateByRandom(-0.2f, 0.2f);
                    LiquidTrailParticle p = LiquidTrailParticle.Spawn(ctx.Npc.Center + dir * Main.rand.NextFloat(12, 30), dir * Main.rand.NextFloat(3, 6), Color.Silver, Main.rand.NextFloat(0.05f, 0.15f), Color.Transparent);

                    if (p != null)
                        p.velYAdd = 0.3f;
                }
            }
        }

        protected override IVaultState<ShadowBallContext> AuthorityUpdate(VaultStateMachine<ShadowBallContext> machine, ShadowBallContext ctx)
        {
            if (Timer == DizzyTime - 2)
            {
                if (ctx.Hot[BossSlots.H] > 1)
                    return ShadowBallHubState.CommitTest(ctx, ShadowBallStates.P1ToP2Exchange);
            }

            if (Timer <= DizzyTime + 60)
                return null;

            ShadowBallStates targetState;

            if (ctx.Hot[BossSlots.H] > 1)
            {
                targetState = ShadowBallStates.P1ToP2Exchange;
            }
            else
            {
                if (ctx.Boss.GetSmallBalls() == 0)
                {
                    targetState = ShadowBallStates.SummonSmallShdowBall;
                }
                else
                    return ShadowBallHubState.EndAttack(ctx);
            }

            return ShadowBallHubState.CommitTest(ctx, targetState);
        }
    }
}
