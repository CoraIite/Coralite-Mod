using Coralite.Content.Bosses.ShadowBalls.Core;
using Coralite.Content.Particles;
using Coralite.Core;
using Coralite.Helpers;
using InnoVault.StateMachines;
using Terraria;

namespace Coralite.Content.Bosses.ShadowBalls.States
{
    [VaultState((int)ShadowBallStates.OnKillAnmi, typeof(ShadowBallContext))]
    public sealed class OnKillAnmi : ShadowBallStateBase
    {
        public override ShadowBallStates StateIndex => ShadowBallStates.OnKillAnmi;

        public override void OnEnter(VaultStateMachine<ShadowBallContext> machine, ShadowBallContext ctx)
        {
            base.OnEnter(machine, ctx);

            ctx.Npc.dontTakeDamage = true;

            //让所有弹幕趋势
            foreach (var proj in Main.ActiveProjectiles)
                if (proj.ModProjectile is IShadowBallProj sbp)
                    sbp.StopAttack();
        }

        protected override void SharedUpdate(VaultStateMachine<ShadowBallContext> machine, ShadowBallContext ctx)
        {
            ctx.SetVelocitySlowDown(0.95f);

            if (Timer < 60)
            {
                ctx.Boss.LockDistancePercent = Helper.Lerp(ctx.Boss.LockDistancePercent, 0.6f, 0.15f);
                ctx.CoreOffsetRadius = Helper.Lerp(ctx.CoreOffsetRadius, 0, 0.1f);
                ctx.CoreOffset_AngledTo_P2(0.2f);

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
            else if (Timer < 60 + 15)
            {
                ctx.Boss.LockDistancePercent = Helper.Lerp(ctx.Boss.LockDistancePercent, 2, 0.2f);
            }
            else
            {
                foreach (var shadowLock in ctx.Boss.shadowLocks)
                    shadowLock.SpawnGore(ctx.Boss);

                ShadowBall.MurcuryLaserSound(ctx.Npc.Center);
                Helper.PlayPitched(CoraliteSoundID.BottleExplosion_Item107, ctx.Npc.Center, pitch: -0.1f, volume: 0.35f);

                ctx.Npc.Kill();
            }
        }

        protected override IVaultState<ShadowBallContext> AuthorityUpdate(VaultStateMachine<ShadowBallContext> machine, ShadowBallContext ctx)
        {
            return null;

            //return EndAttack(ctx);
        }
    }
}
