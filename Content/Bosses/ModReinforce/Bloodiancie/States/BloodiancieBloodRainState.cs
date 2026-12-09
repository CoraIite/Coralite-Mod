using Coralite.Content.Bosses.ModReinforce.Bloodiancie.Core;
using InnoVault.StateMachines;
using Terraria;
using Coralite.Helpers;

namespace Coralite.Content.Bosses.ModReinforce.Bloodiancie.States
{
    /// <summary>
    /// 血雨（远程，仅二阶段大师）：追着玩家蓄力 150 帧，160 帧在前方炸开并横向抛出血球（血球自己爆成血雨），同时补 8 发弹药，180 帧收招。
    /// 旧 <c>Bloodiancie.BloodRain</c>（AI.cs:262-307）。预告：蓄力段每 5 帧撒尘、越来越密。
    /// </summary>
    [VaultState((int)BloodiancieStateId.bloodRain, typeof(BloodiancieContext))]
    internal sealed class BloodiancieBloodRainState : BloodiancieStateBase
    {
        private static int BloodRainBoomDamage() => Helper.ScaleValueForDiffMode(55, 55, 50, 45);

        public override BloodiancieStateId StateIndex => BloodiancieStateId.bloodRain;

        protected override void SharedUpdate(VaultStateMachine<BloodiancieContext> machine, BloodiancieContext ctx)
        {
            if (Timer < 150)
            {
                ctx.DeclareChaseXBeyond(50f, 9.5f,
                    0.25f, 0.3f, 0.97f);
                ctx.DeclareChaseYWithDeadZone(6.5f, 0.2f,
                    0.4f, 0.97f);

                if (Timer % 5 == 0)
                {
                    ChargeDust(ctx, Timer / 15, 0.2f);
                }
            }
            else
            {
                ctx.DeclareDamp(0.995f);
            }

            // 补 8 发弹药（两端同算，数量随包纠正）
            if (Timer == 160)
            {
                ctx.SpawnFollowers(8);
            }

            ctx.DeclareRotation(BloodiancieRotationMode.Normal);
            ctx.UpdateFollowersFirework(Timer);
        }

        protected override IVaultState<BloodiancieContext> AuthorityUpdate(VaultStateMachine<BloodiancieContext> machine, BloodiancieContext ctx)
        {
            if (Timer == 160)
            {
                SpawnBigBoom(ctx, Ahead(ctx), BloodRainBoomDamage(), 8f);

                Vector2 ballVelocity = new Vector2(ctx.Target.Center.X > ctx.Npc.Center.X ? 1 : -1, 0) * 12f;
                Projectile.NewProjectile(ctx.Npc.GetSource_FromThis(), ctx.Npc.Center, ballVelocity,
                    ModContent.ProjectileType<BloodBall>(), 1, 8f);
            }

            if (Timer > 180)
            {
                return EndAttack(ctx);
            }

            return null;
        }
    }
}
