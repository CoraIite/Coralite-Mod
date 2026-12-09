using Coralite.Content.Bosses.Rediancie.Core;
using InnoVault.StateMachines;
using System;
using Terraria;
using Coralite.Helpers;

namespace Coralite.Content.Bosses.Rediancie.States
{
    /// <summary>
    /// 蓄力大爆炸（大师近战）：以较快速度追逐玩家 325 帧、尘越蓄越密，之后刹停；330 帧在前方大爆炸 + 震屏并获得 6 发弹药，340 帧收招。
    /// 85 / 125 / 187 帧比玩家高时 1/2 概率改下砸。旧 <c>Rediancie.Accumulate</c>（Rediancie.cs:564-631）。
    /// </summary>
    [VaultState((int)RediancieStateId.accumulate, typeof(RediancieContext))]
    internal sealed class RediancieAccumulateState : RediancieStateBase
    {
        private static int AccumulateBoomDamage() => Helper.GetProjDamage(30, 45, 70);

        public override RediancieStateId StateIndex => RediancieStateId.accumulate;

        protected override void SharedUpdate(VaultStateMachine<RediancieContext> machine, RediancieContext ctx)
        {
            if (Timer < 325)
            {
                ctx.DeclareChaseX(7.5f, 0.12f, 0.15f, 0.97f);
                ctx.DeclareChaseYWithDeadZone(4.5f, 0.06f, 0.08f, 0.97f);

                if (Timer % 5 == 0)
                {
                    ChargeDust(ctx, Timer / 25, 0.2f);
                }
            }
            else
            {
                ctx.DeclareDamp(0.995f);
            }

            if (Timer == 330)
            {
                Shake(ctx, 10, 6f, 20);
                ctx.SpawnFollowers(6);
            }

            ctx.DeclareRotation(RediancieRotationMode.Normal);
            ctx.UpdateFollowersIdle(Timer);
        }

        protected override IVaultState<RediancieContext> AuthorityUpdate(VaultStateMachine<RediancieContext> machine, RediancieContext ctx)
        {
            if (Array.IndexOf(RediancieDirector.AccumulateSlamCheckFrames, Timer) >= 0
                && AboveTarget(ctx) && Main.rand.NextBool(2))
            {
                return Create(RediancieStateId.slamDown);
            }

            if (Timer == 330)
            {
                SpawnBigBoom(ctx, Ahead(ctx), AccumulateBoomDamage(), 8f);
            }

            if (Timer > 340)
            {
                return EndAttack(ctx);
            }

            return null;
        }
    }
}
