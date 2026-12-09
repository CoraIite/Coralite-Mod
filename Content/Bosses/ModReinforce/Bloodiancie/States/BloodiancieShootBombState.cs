using Coralite.Content.Bosses.ModReinforce.Bloodiancie.Core;
using Coralite.Core;
using InnoVault.StateMachines;
using Terraria;
using Terraria.Audio;

namespace Coralite.Content.Bosses.ModReinforce.Bloodiancie.States
{
    /// <summary>
    /// 射出炸弹（远程）：贴近玩家蓄力 60 帧，70 帧一次性甩出 7 枚扇形炸弹（飞行时间与初速随机、落点罩住玩家，引爆倒计时 2~8 秒），
    /// 每枚消耗 1 发弹药，弹药耗尽就少甩几枚（第一枚永远会出），120 帧收招。旧 <c>Bloodiancie.ShootBomb</c>（AI.cs:628-684）。
    /// 旧代码一帧内把甩出音效放了 7 遍（炸弹数量还随弹药变化），改成开火帧在有画面的一端放一次。
    /// </summary>
    [VaultState((int)BloodiancieStateId.shootBomb, typeof(BloodiancieContext))]
    internal sealed class BloodiancieShootBombState : BloodiancieStateBase
    {
        public override BloodiancieStateId StateIndex => BloodiancieStateId.shootBomb;

        protected override void SharedUpdate(VaultStateMachine<BloodiancieContext> machine, BloodiancieContext ctx)
        {
            if (Timer < 60)
            {
                ctx.DeclareChaseXBeyond(50f, 9.5f,
                    0.2f, 0.3f, 0.97f);
                ctx.DeclareChaseYWithDeadZone(7.5f, 0.2f,
                    0.4f, 0.97f);

                if (Timer % 5 == 0)
                {
                    ChargeDust(ctx, Timer / 5, 0.2f);
                }
            }
            else
            {
                ctx.DeclareDamp(0.995f);
            }

            if (Timer == 70 && !Main.dedServ)
            {
                SoundEngine.PlaySound(CoraliteSoundID.WhipSwing_Item152, ctx.Npc.Center);
            }

            ctx.DeclareRotation(BloodiancieRotationMode.Normal);
            ctx.UpdateFollowersIdle(Timer);
        }

        protected override IVaultState<BloodiancieContext> AuthorityUpdate(VaultStateMachine<BloodiancieContext> machine, BloodiancieContext ctx)
        {
            if (Timer == 70)
            {
                // 含 Main.rand 的飞行时间 / 初速 / 引信整体留在权威端，弹幕本身由 NewProjectile 自动同步
                Vector2 targetVec = ctx.Target.Center - ctx.Npc.Center;
                Vector2 dir = targetVec.SafeNormalize(Vector2.Zero);
                float length = targetVec.Length();

                for (int i = -3; i < 4; i++)
                {
                    int shootTime = Main.rand.Next(45, 80);
                    float velLength = length * Main.rand.NextFloat(0.55f, 2f) / shootTime;
                    if (velLength > 16f)
                    {
                        velLength = 16f;
                    }

                    Projectile.NewProjectile(ctx.Npc.GetSource_FromAI(), ctx.Npc.Center,
                        dir.RotatedBy(i * 0.3f) * velLength,
                        ModContent.ProjectileType<RedBomb>(), 1, 4f,
                        ai0: shootTime, ai2: Main.rand.Next(120, 480));

                    // 第一枚永远会出：旧代码先生成再判弹药，弹药耗尽才停下
                    if (!ctx.DespawnFollowers(1))
                    {
                        break;
                    }
                }
            }

            if (Timer > 120)
            {
                return EndAttack(ctx);
            }

            return null;
        }
    }
}
