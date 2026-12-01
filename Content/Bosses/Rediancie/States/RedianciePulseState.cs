using Coralite.Content.Bosses.Rediancie.Core;
using Coralite.Helpers;
using InnoVault.StateMachines;
using Terraria;
using Terraria.ID;

namespace Coralite.Content.Bosses.Rediancie.States
{
    /// <summary>
    /// 赤色脉冲（大师二阶段远程）：悬停在玩家上方，弹药聚成朝向玩家的斜环蓄力 125 帧，之后每 65 帧从炮口射一发大型赤玉弹幕（每发消耗 1 弹药），
    /// 255 帧后收环，275 帧收招；弹药耗尽立即收招。旧 <c>Rediancie.Pulse</c>（Rediancie.cs:452-506）。
    /// 预告：炮口尘越蓄越大；蓄力段弹药环持续收拢即承诺。
    /// </summary>
    [VaultState((int)RediancieStateId.pulse, typeof(RediancieContext))]
    internal sealed class RedianciePulseState : RediancieStateBase
    {
        /// <summary>弹幕：伤害 20/25/30、速度 12、瞄准散布 48 px、击退 5。沿用旧值 Rediancie.cs:493-496</summary>
        private static int PulseDamage() => Helper.GetProjDamage(20, 25, 30);

        public override RediancieStateId StateIndex => RediancieStateId.pulse;

        /// <summary>本帧是否到了出手拍（realTime % 65 == 0，蓄力段除外），两端同算。</summary>
        private bool FireBeat => Timer >= 125
            && (Timer - 60) % RediancieDirector.PulseCycleFrames == 0;

        protected override void SharedUpdate(VaultStateMachine<RediancieContext> machine, RediancieContext ctx)
        {
            // 炮口尘：散布 7、回吸 6 px/f、基础缩放 1.1、蓄满再加 2。沿用旧值 Rediancie.cs:472,478
            const float PulseDustSpread = 7f;

            ctx.DeclareHoverAboveTarget();
            ctx.DeclareRotation(RediancieRotationMode.Normal);

            ctx.AimGeometry(out Vector2 targetDir, out float factor, out Vector2 muzzle);
            int realTime = Timer - 60;

            if (Timer < 125)
            {
                if (!ctx.FollowersEmpty)
                {
                    ctx.UpdateFollowersPulse(Timer, muzzle, targetDir, factor, -1,
                        0.1f + (0.5f * Timer / 60));
                }

                if (!Main.dedServ)
                {
                    for (int i = 0; i < 2; i++)
                    {
                        Helper.SpawnTrailDust(muzzle + Main.rand.NextVector2Circular(PulseDustSpread, PulseDustSpread),
                            DustID.GemRuby, (d) => -targetDir * 6f, Scale: 1.1f);
                    }
                }

                return;
            }

            if (Timer < 255)
            {
                float cycle = realTime % RediancieDirector.PulseCycleFrames;
                if (!ctx.FollowersEmpty)
                {
                    ctx.UpdateFollowersPulse(Timer, muzzle, targetDir, factor, cycle);
                }

                if (!Main.dedServ)
                {
                    Helper.SpawnTrailDust(muzzle + Main.rand.NextVector2Circular(PulseDustSpread, PulseDustSpread),
                        DustID.GemRuby, (d) => -targetDir * 6f,
                        Scale: 1.1f + (2f * cycle / RediancieDirector.PulseCycleFrames));
                }
            }
            else
            {
                ctx.UpdateFollowersIdle(Timer, 0.08f);
            }

            // 出手音效两端各放（旧代码在服务端守卫外，客户端也响）
            if (FireBeat && ctx.CanDespawnFollower() && !Main.dedServ)
            {
                Helper.PlayPitched("RedJade/RedJadeBeam", 0.13f, 0f, ctx.Npc.Center);
            }
        }

        protected override IVaultState<RediancieContext> AuthorityUpdate(VaultStateMachine<RediancieContext> machine, RediancieContext ctx)
        {
            // 旧代码：蓄力段弹药已空 → UpdateFollower_Pulse 内部收招
            if (Timer < 125)
            {
                return ctx.FollowersEmpty ? EndAttack(ctx) : null;
            }

            if (Timer < 255 && ctx.FollowersEmpty)
            {
                return EndAttack(ctx);
            }

            if (FireBeat)
            {
                if (!ctx.CanDespawnFollower())
                {
                    return EndAttack(ctx);
                }

                ctx.AimGeometry(out _, out _, out Vector2 muzzle);
                Vector2 velocity = (ctx.Target.Center - ctx.Npc.Center + Main.rand.NextVector2CircularEdge(48f, 48f))
                    .SafeNormalize(Vector2.UnitY) * 12f;
                Projectile.NewProjectile(ctx.Npc.GetSource_FromThis(), muzzle, velocity,
                    ModContent.ProjectileType<RedPulse>(), PulseDamage(), 5f, ctx.Npc.target);

                if (!ctx.DespawnFollowers(1))
                {
                    return EndAttack(ctx);
                }
            }

            if (Timer > 275)
            {
                return EndAttack(ctx);
            }

            return null;
        }
    }
}
