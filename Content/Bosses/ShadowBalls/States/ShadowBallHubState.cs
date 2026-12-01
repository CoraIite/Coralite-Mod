using Coralite.Content.Bosses.ShadowBalls.Core;
using InnoVault.StateMachines;
using Terraria;

namespace Coralite.Content.Bosses.ShadowBalls.States
{
    /// <summary>
    /// 连接段
    /// </summary>
    [VaultState((int)ShadowBallStates.Hub, typeof(ShadowBallContext))]
    public sealed class ShadowBallHubState : ShadowBallStateBase
    {
        public override ShadowBallStates StateIndex => ShadowBallStates.Hub;

        protected override void SharedUpdate(VaultStateMachine<ShadowBallContext> machine, ShadowBallContext ctx)
            => ctx.SetVelocityLetItGo();

        protected override IVaultState<ShadowBallContext> AuthorityUpdate(VaultStateMachine<ShadowBallContext> machine, ShadowBallContext ctx)
        {
            if (Timer <0)
                return null;

            return Commit(ctx);
        }

        /// <summary>
        /// 所有招式的收招出口。<see cref="ShadowBallDirector.HubFrames"/> &gt; 0 时进 hub 喘息；
        /// 为 0 时直接提交下一招，不多占一帧（旧代码零间隔，引入 hub 不得改变节奏）。<br/>
        /// Commit 建不出状态时退到 hub 驻留一帧再试，绝不让状态机停在收招那一帧（绝不锁空）。
        /// </summary>
        public new static IVaultState<ShadowBallContext> EndAttack(ShadowBallContext ctx)
        {
            if (ctx.Boss.GetPhaseByState(ctx.Boss.CurrentStateId)!=ShadowBall.AIPhases.Others)
                ctx.LastPickedState = ctx.Boss.CurrentStateId;//记录上一个招式

            return Commit(ctx) ?? Create(ShadowBallStates.Hub);
        }

        public static IVaultState<ShadowBallContext> Commit(ShadowBallContext ctx)
        {
            ShadowBall boss = ctx.Boss;

            ctx.Npc.TargetClosest();
            ctx.NetUpdate();

            boss.SmallBallStartAttack();
            return Accept(ctx, ctx.Roll());
        }

        public static IVaultState<ShadowBallContext> CommitTest(ShadowBallContext ctx, ShadowBallStates id)
        {
            ShadowBall boss = ctx.Boss;
            boss.SmallBallStartAttack();
            return Accept(ctx, id);
        }

        public static IVaultState<ShadowBallContext> Accept(ShadowBallContext ctx, ShadowBallStates id)
        {
            //if (id is not (ShadowBallStates.SummonSmallShdowBall or ShadowBallStates.P1Test or ShadowBallStates.P2Test))
            //    ctx.LastPickedState = (int)id;

            ctx.Recorder1 = 0;
            ctx.Recorder2 = 0;
            if (ctx.Boss.P2Draw)
            {
                ctx.Recorder3_P2Only = 0;
            }
            return Create(id);
        }
    }
}
