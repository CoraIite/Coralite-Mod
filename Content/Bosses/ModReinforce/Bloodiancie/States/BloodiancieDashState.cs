using Coralite.Content.Bosses.ModReinforce.Bloodiancie.Core;
using Coralite.Content.Bosses.Rediancie;
using Coralite.Content.Particles;
using Coralite.Core;
using InnoVault.PRT;
using InnoVault.StateMachines;
using Terraria;
using Terraria.Audio;
using Terraria.ID;
using Coralite.Helpers;

namespace Coralite.Content.Bosses.ModReinforce.Bloodiancie.States
{
    /// <summary>
    /// 赤色爆冲（大师二阶段近战）：先 45 帧原地转身瞄准（每 4 帧一颗横向星即预告），之后每 65 帧一轮共五轮——
    /// 轮内前 20 帧慢速就位，18 帧起手音效 + 闪光，22 帧瞄向玩家下 / 上 50 px（按 70 帧周期奇偶交替）以 14 px/f 起冲并获得 3 发弹药，
    /// 51 帧前边冲边在前方每 6 帧放一个爆炸，52 帧一记大爆炸，之后 0.97 刹车；370 帧收招。
    /// 旧 <c>Bloodiancie.Dash</c>（AI.cs:415-481），分支结构原样保留（20、21 帧落入冲刺段、起冲前不放爆炸也是旧行为）。
    /// 冲刺速度由目标位置确定性推导，两端各算。
    /// </summary>
    [VaultState((int)BloodiancieStateId.dash, typeof(BloodiancieContext))]
    internal sealed class BloodiancieDashState : BloodiancieStateBase
    {
        private static int DashBoomDamage() => Helper.ScaleValueForDiffMode(20, 30, 35, 30);

        private static int DashBigBoomDamage() => Helper.ScaleValueForDiffMode(100, 100, 90, 80);

        public override BloodiancieStateId StateIndex => BloodiancieStateId.dash;

        /// <summary>瞄准段之后的轮内帧（瞄准段为负值，不会命中任何轮内拍点）。</summary>
        private int CycleTime => (Timer - BloodiancieDirector.DashAimFrames) % 65;

        private bool Aiming => Timer < BloodiancieDirector.DashAimFrames;

        protected override void SharedUpdate(VaultStateMachine<BloodiancieContext> machine, BloodiancieContext ctx)
        {
            // 旧代码 Dash 全程不调常规朝向：就位段与冲刺段保持 rotation 不动
            ctx.DeclareRotation(BloodiancieRotationMode.Keep);

            if (Aiming)
            {
                ctx.DeclareKeep();
                ctx.Npc.rotation = ctx.Npc.rotation.AngleLerp((ctx.Target.Center - ctx.Npc.Center).ToRotation() + MathHelper.PiOver2,
                    Timer / (float)BloodiancieDirector.DashAimFrames);

                if (Timer % 4 == 0 && !Main.dedServ)
                {
                    PRTLoader.NewParticle(ctx.Npc.Center + Main.rand.NextVector2Circular(70f, 70f),
                        Vector2.UnitY * -2, CoraliteContent.ParticleType<HorizontalStar>(), Coralite.RedJadeRed,
                        Main.rand.NextFloat(0.5f, 0.8f));
                }

                ctx.UpdateFollowersIdle(Timer);
                return;
            }

            int realTime = CycleTime;

            if (realTime == 18 && !Main.dedServ)
            {
                SoundEngine.PlaySound(SoundID.Item4, ctx.Npc.Center);
                PRTLoader.NewParticle(ctx.Npc.Center + new Vector2(0, -16), Vector2.Zero,
                    CoraliteContent.ParticleType<Sparkle_Big>(), Coralite.RedJadeRed, 1.5f);
            }

            if (realTime < 20)
            {
                ctx.DeclareChaseX(5f, 0.2f,
                    0.3f, 0.97f);
                ctx.DeclareChaseYWithDeadZone(4f, 0.15f,
                    0.3f, 0.97f);
            }
            else if (realTime == 22)
            {
                ctx.SpawnFollowers(3);
                float offsetY = Timer / 70 % 2 == 0
                    ? 50f
                    : -50f;
                ctx.Npc.velocity = (ctx.Target.Center + new Vector2(0, offsetY) - ctx.Npc.Center).SafeNormalize(Vector2.One) * 14f;
                ctx.Npc.rotation = ctx.Npc.velocity.ToRotation() + MathHelper.PiOver2;
                ctx.DeclareDirect();
            }
            else if (realTime < 51)
            {
                ctx.DeclareKeep();
            }
            else
            {
                ctx.DeclareDamp(0.97f);
                ctx.DeclareRotation(BloodiancieRotationMode.LerpToSpeed, 0.1f);
            }

            ctx.UpdateFollowersIdle(Timer);
        }

        protected override IVaultState<BloodiancieContext> AuthorityUpdate(VaultStateMachine<BloodiancieContext> machine, BloodiancieContext ctx)
        {
            if (!Aiming)
            {
                int realTime = CycleTime;

                if (realTime >= 20 && realTime < 51)
                {
                    if (realTime % 6 == 0)
                    {
                        Projectile.NewProjectile(ctx.Npc.GetSource_FromThis(), Ahead(ctx), Vector2.Zero,
                            ModContent.ProjectileType<Rediancie_Explosion>(), DashBoomDamage(), 5f);
                    }
                }
                else if (realTime == 52)
                {
                    SpawnBigBoom(ctx, Ahead(ctx), DashBigBoomDamage(), 5f);
                }
            }

            if (Timer > BloodiancieDirector.DashAimFrames + (65 * 5))
            {
                return EndAttack(ctx);
            }

            return null;
        }
    }
}
