using Coralite.Content.Bosses.ModReinforce.Bloodiancie.Core;
using Coralite.Content.Bosses.Rediancie;
using InnoVault.StateMachines;
using Terraria;
using Terraria.Audio;
using Terraria.ID;
using Coralite.Helpers;

namespace Coralite.Content.Bosses.ModReinforce.Bloodiancie.States
{
    /// <summary>
    /// 向上射击（远程基础招）：拉开 250 px 横向距离并把自己维持在玩家上方 250~400 px，弹药环逐渐张开；
    /// 30 帧后、200 帧前每 20 帧从随机一发弹药处向上打出一簇赤玉，每簇消耗 1 弹药，260 帧收招；弹药耗尽立即收招。
    /// 旧 <c>Bloodiancie.UpShoot</c>（AI.cs:571-626）。Y 轴由本状态自管（两端同算），发射音效旧代码写在服务端分支里，改到有画面的一端放。
    /// </summary>
    [VaultState((int)BloodiancieStateId.upShoot, typeof(BloodiancieContext))]
    internal sealed class BloodiancieUpShootState : BloodiancieStateBase
    {
        private static int UpShootDamage() => Helper.GetProjDamage(60, 80, 120);

        private static int UpShootCount() => Helper.ScaleValueForDiffMode(2, 3, 3, 4);

        public override BloodiancieStateId StateIndex => BloodiancieStateId.upShoot;

        /// <summary>出手拍：30 帧起、200 帧前每 20 帧（两端同算）。</summary>
        private bool FireBeat => Timer >= 30
            && Timer < 200
            && Timer % 20 == 0;

        protected override void SharedUpdate(VaultStateMachine<BloodiancieContext> machine, BloodiancieContext ctx)
        {
            ctx.DeclareChaseXBeyond(250f, 7.5f,
                0.2f, 0.3f, 0.97f);
            ctx.DeclareRotation(BloodiancieRotationMode.Normal);

            // Y 自管：够不着高度就上浮、太高了就回落（旧代码的回落钳位等于一帧拍到 +6，原样保留）
            float yLength = ctx.Npc.Center.Y - ctx.Target.Center.Y;
            if (yLength > -250f)
            {
                ctx.Npc.velocity.Y -= 0.25f;
                if (ctx.Npc.velocity.Y < -6f)
                {
                    ctx.Npc.velocity.Y = -6f;
                }
            }
            else if (yLength < -400f)
            {
                ctx.Npc.velocity.Y += 0.2f;
                if (ctx.Npc.velocity.Y < 6f)
                {
                    ctx.Npc.velocity.Y = 6f;
                }
            }
            else
            {
                ctx.Npc.velocity.Y *= 0.98f;
            }

            if (ctx.FollowersEmpty)
            {
                return;
            }

            ctx.UpdateFollowersUpShoot(Timer);

            if (FireBeat && !Main.dedServ)
            {
                SoundEngine.PlaySound(SoundID.Item5, ctx.Npc.Center);
            }
        }

        protected override IVaultState<BloodiancieContext> AuthorityUpdate(VaultStateMachine<BloodiancieContext> machine, BloodiancieContext ctx)
        {
            if (ctx.FollowersEmpty)
            {
                return EndAttack(ctx);
            }

            if (FireBeat)
            {
                int index = Main.rand.Next(ctx.Followers.Count);
                int damage = UpShootDamage();
                int shootCount = UpShootCount();
                Vector2 position = ctx.Followers[index].center;
                for (int i = 0; i < shootCount; i++)
                {
                    Vector2 velocity = new Vector2(0, -10f)
                        .RotatedBy(Main.rand.NextFloat(-0.8f, 0.8f));
                    Projectile.NewProjectile(ctx.Npc.GetSource_FromThis(), position, velocity,
                        ModContent.ProjectileType<Rediancie_Strike>(), damage, 5f, ctx.Npc.target);
                }

                if (!ctx.DespawnFollowers(1))
                {
                    return EndAttack(ctx);
                }
            }

            if (Timer > 260)
            {
                return EndAttack(ctx);
            }

            return null;
        }
    }
}
