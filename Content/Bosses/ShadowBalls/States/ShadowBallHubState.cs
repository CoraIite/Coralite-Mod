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
        /// 所有招式的收招出口
        /// </summary>
        public new static IVaultState<ShadowBallContext> EndAttack(ShadowBallContext ctx)
        {
            ShadowBall.AIPhases p = ctx.Boss.GetPhaseByState(ctx.Boss.CurrentStateId);
            if (p != ShadowBall.AIPhases.Others)
                ctx.LastPickedState = ctx.Boss.CurrentStateId;//记录上一个招式

            if (p == ShadowBall.AIPhases.P1_WithSmallBalls)
                ctx.Boss.GetSmallBalls();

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
