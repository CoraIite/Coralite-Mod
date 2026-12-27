using Coralite.Content.Bosses.ShadowBalls.Core;
using Coralite.Helpers;
using InnoVault.PRT;
using InnoVault.StateMachines;
using Terraria;

namespace Coralite.Content.Bosses.ShadowBalls.States
{
    [VaultState((int)SmallShadowBallStates.OnKillAnmi, typeof(SmallShadowBallContext))]
    public class SmallShadowBallOnKillAnmi : SmallShadowBallStateBase
    {
        public override SmallShadowBallStates StateIndex => SmallShadowBallStates.OnKillAnmi;

        public override void OnEnter(VaultStateMachine<SmallShadowBallContext> machine, SmallShadowBallContext ctx)
        {
            for (int i = 0; i < 12; i++)
            {
                float r = Main.rand.NextFloat(MathHelper.TwoPi);

                int type = Main.rand.NextFromList(0, 1, 2, 2);
                type = type switch
                {
                    0 => PRTLoader.GetParticleID<SmallBlackBall>(),
                    1 => PRTLoader.GetParticleID<MiddleBlackBall>(),
                    _ => PRTLoader.GetParticleID<BigBlackBall>(),
                };

                PRTLoader.NewParticle(ctx.Npc.Center + r.ToRotationVector2() * Main.rand.NextFloat(0, 10), (r + Main.rand.NextFloat(-0.6f, 0.6f)).ToRotationVector2() * Main.rand.NextFloat(1f, 7f), type, Color.White, Scale: 1);
            }

            PRTLoader.NewParticle<SmallBallKill>(ctx.Npc.Center, Vector2.Zero, Color.White, Scale: 1);

        }

        protected override void SharedUpdate(VaultStateMachine<SmallShadowBallContext> machine, SmallShadowBallContext ctx, ShadowBall owner)
        {
            ctx.Npc.velocity *= 0.9f;

            if (Timer < 15)
            {
                ctx.Ball.LockDistance = Helper.Lerp(ctx.Ball.LockDistance, 65, 0.2f);
            }
            else if (Timer < 15 + 40)
            {
                float f = (Timer - 15) / 40f;
                f = Helper.BezierEase(f);
                ctx.Ball.lockRotation += 0.01f + 0.4f * f;
                ctx.Ball.LockDistance = Helper.Lerp(65, 0, f);
                ctx.Npc.scale = 1 - f;
            }
            else
                ctx.Npc.Kill();
        }


        protected override IVaultState<SmallShadowBallContext> AuthorityUpdate(VaultStateMachine<SmallShadowBallContext> machine, SmallShadowBallContext ctx, ShadowBall owner)
        {

            return null;
        }

    }
}
