using Coralite.Content.Bosses.ModReinforce.Bloodiancie.Core;
using Coralite.Content.Bosses.Rediancie;
using InnoVault.StateMachines;
using Terraria;
using Coralite.Helpers;

namespace Coralite.Content.Bosses.ModReinforce.Bloodiancie.States
{
    /// <summary>
    /// 多段爆炸（近战基础招，也是出场后的固定首招）：<br/>
    /// 前段 210 帧追着玩家、每 70 帧在前方一记大爆炸并补 2 发弹药；后段加速追击到 310 帧、每 10 帧一个小爆炸；
    /// 310 帧收尾大爆炸 + 补 8 发弹药，随后 0.9 硬刹到 320 帧收招。旧 <c>Bloodiancie.Explosion</c>（AI.cs:483-569）。
    /// 预告：前段的尘随 70 帧周期由疏到密，后段越冲越密。
    /// </summary>
    [VaultState((int)BloodiancieStateId.explosion, typeof(BloodiancieContext))]
    internal sealed class BloodiancieExplosionState : BloodiancieStateBase
    {
        private static int ExplosionBoomDamage() => Helper.ScaleValueForDiffMode(50, 50, 45, 45);

        private static int ExplosionRushDamage() => Helper.ScaleValueForDiffMode(30, 35, 35, 30);

        /// <summary>310 帧收尾大爆炸（伤害 80/80/75/70、击退 8）+ 8 发弹药，之后 0.9 硬刹到 320 帧收招。沿用旧值 AI.cs:549-563</summary>
        private static int ExplosionFinalDamage() => Helper.ScaleValueForDiffMode(80, 80, 75, 70);

        public override BloodiancieStateId StateIndex => BloodiancieStateId.explosion;

        /// <summary>前段：追击 + 每 70 帧大爆炸。</summary>
        private bool FirstStage => Timer <= 210;

        /// <summary>后段：加速追击 + 每 10 帧小爆炸。</summary>
        private bool RushStage => Timer > 210 && Timer < 310;

        protected override void SharedUpdate(VaultStateMachine<BloodiancieContext> machine, BloodiancieContext ctx)
        {
            const float ExplosionDamp = 0.97f;

            if (FirstStage)
            {
                ctx.DeclareChaseX(9f, 0.28f,
                    0.38f, ExplosionDamp);
                ctx.DeclareChaseYWithDeadZone(6.5f, 0.2f,
                    0.25f, ExplosionDamp);

                if (Timer % 3 == 0)
                {
                    ChargeDust(ctx, Timer % 70 / 10,
                        0.06f);
                }

                // 每 70 帧补 2 发弹药（两端同算，数量随包纠正）
                if (Timer % 70 == 0)
                {
                    ctx.SpawnFollowers(2);
                }
            }
            else if (RushStage)
            {
                ctx.DeclareChaseX(11.5f, 0.38f,
                    0.54f, ExplosionDamp);
                ctx.DeclareChaseYWithDeadZone(7.5f, 0.3f,
                    0.44f, ExplosionDamp);

                if (Timer % 5 == 0)
                {
                    ChargeDust(ctx, Timer / 25,
                        0.2f, 3f);
                }
            }
            else
            {
                // 收尾：310 帧补 8 发弹药后一路硬刹
                if (Timer == 310)
                {
                    ctx.SpawnFollowers(8);
                }

                ctx.DeclareDamp(0.9f);
            }

            ctx.DeclareRotation(BloodiancieRotationMode.Normal);
            ctx.UpdateFollowersIdle(Timer);
        }

        protected override IVaultState<BloodiancieContext> AuthorityUpdate(VaultStateMachine<BloodiancieContext> machine, BloodiancieContext ctx)
        {
            if (FirstStage)
            {
                if (Timer % 70 == 0)
                {
                    Projectile.NewProjectile(ctx.Npc.GetSource_FromThis(), Ahead(ctx), Vector2.Zero,
                        ModContent.ProjectileType<Rediancie_BigBoom>(), ExplosionBoomDamage(), 5f);
                }
            }
            else if (RushStage)
            {
                if (Timer % 10 == 0)
                {
                    Projectile.NewProjectile(ctx.Npc.GetSource_FromThis(), Ahead(ctx), Vector2.Zero,
                        ModContent.ProjectileType<Rediancie_Explosion>(), ExplosionRushDamage(), 5f);
                }
            }
            else if (Timer == 310)
            {
                SpawnBigBoom(ctx, Ahead(ctx), ExplosionFinalDamage(), 8f);
            }

            if (Timer >= 320)
            {
                return EndAttack(ctx);
            }

            return null;
        }
    }
}
