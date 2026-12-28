using Coralite.Helpers;
using InnoVault.StateMachines;

namespace Coralite.Core.Systems.BossStateSystem
{
    /// <summary>
    /// Coralite Boss 专用 <see cref="NpcStateMachine{TContext}"/>，固定使用 <c>ai[0]</c> 同步顶层状态 ID。<br/>
    /// 构造时把自己挂到 <see cref="CoraliteBossContext.Machine"/>，并订阅 <see cref="VaultStateMachine{TContext}.OnStateChanged"/>：
    /// 客户端被 NetSync 换态后新状态实例的 Timer 已被 OnEnter 清零，而带来这次换态的快照里同包装着服务端此刻的计时器
    /// </summary>
    public sealed class CoraliteBossStateMachine<TContext> : NpcStateMachine<TContext>, ICoraliteBossMachine
        where TContext : CoraliteBossContext
    {
        public CoraliteBossStateMachine(TContext context)
            : base(context, CoraliteBossContext.StateAiSlot)
        {
            context.Machine = this;
            OnStateChanged += AdoptHotOnNetSync;
        }

        public ICoraliteBossHotState CurrentHotState => CurrentState as ICoraliteBossHotState;

        private void AdoptHotOnNetSync(IVaultState<TContext> oldState, IVaultState<TContext> newState, StateChangeReason reason)
        {
            if (!Helper.IsClient || reason != StateChangeReason.NetSync)
            {
                return;
            }

            Context.ConsumePendingHotAdopt();
        }
    }
}
