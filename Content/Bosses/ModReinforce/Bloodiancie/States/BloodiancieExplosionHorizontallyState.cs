using Coralite.Content.Bosses.ModReinforce.Bloodiancie.Core;
using InnoVault.StateMachines;
using Terraria;
using Coralite.Helpers;

namespace Coralite.Content.Bosses.ModReinforce.Bloodiancie.States
{
    /// <summary>
    /// 横向爆炸（大师近战）：160 帧里维持 300~350 px 的横向站位并跟住高度，170 帧在前方炸开并贴地送出一道血浪，
    /// 同时补 8 发弹药，210 帧收招。旧 <c>Bloodiancie.ExplosionHorizontally</c>（AI.cs:365-413）。
    /// 预告：站位段每 5 帧撒尘、越站越密。
    /// </summary>
    [VaultState((int)BloodiancieStateId.explosionHorizontally, typeof(BloodiancieContext))]
    internal sealed class BloodiancieExplosionHorizontallyState : BloodiancieStateBase
    {
        private static int HorizontalBoomDamage() => Helper.ScaleValueForDiffMode(55, 55, 50, 45);

        public override BloodiancieStateId StateIndex => BloodiancieStateId.explosionHorizontally;

        protected override void SharedUpdate(VaultStateMachine<BloodiancieContext> machine, BloodiancieContext ctx)
        {
            if (Timer < 160)
            {
                ctx.DeclareChaseXBand(300f, 350f,
                    9.5f, 0.3f,
                    0.4f, 0.97f);
                ctx.DeclareChaseYWithDeadZone(7.5f, 0.3f,
                    0.4f, 0.97f);

                if (Timer % 5 == 0)
                {
                    ChargeDust(ctx, Timer / 13, 0.2f);
                }
            }
            else
            {
                ctx.DeclareDamp(0.997f);
            }

            // 补 8 发弹药（两端同算，数量随包纠正）
            if (Timer == 170)
            {
                ctx.SpawnFollowers(8);
            }

            ctx.DeclareRotation(BloodiancieRotationMode.Normal);
            ctx.UpdateFollowersIdle(Timer);
        }

        protected override IVaultState<BloodiancieContext> AuthorityUpdate(VaultStateMachine<BloodiancieContext> machine, BloodiancieContext ctx)
        {
            if (Timer == 170)
            {
                SpawnBigBoom(ctx, Ahead(ctx), HorizontalBoomDamage(), 8f);

                Vector2 waveVelocity = new Vector2(ctx.Target.Center.X > ctx.Npc.Center.X ? 1 : -1, 0) * 12f;
                Projectile.NewProjectile(ctx.Npc.GetSource_FromThis(), ctx.Npc.Center, waveVelocity,
                    ModContent.ProjectileType<BloodWave>(), 1, 8f);
            }

            if (Timer > 210)
            {
                return EndAttack(ctx);
            }

            return null;
        }
    }
}
