using Coralite.Content.Bosses.ShadowBalls.Core;
using InnoVault.StateMachines;
using Terraria;

namespace Coralite.Content.Bosses.ShadowBalls.States
{
    [VaultState((int)ShadowBallStates.EscapeAnmi, typeof(ShadowBallContext))]
    public sealed class EscapeAnmi : ShadowBallStateBase
    {
        public override ShadowBallStates StateIndex => ShadowBallStates.EscapeAnmi;

        public override void OnEnter(VaultStateMachine<ShadowBallContext> machine, ShadowBallContext ctx)
        {
            base.OnEnter(machine, ctx);

            //让所有弹幕趋势
            foreach (var proj in Main.ActiveProjectiles)
                if (proj.ModProjectile is IShadowBallProj sbp)
                    sbp.StopAttack();
        }

        public override void OnExit(VaultStateMachine<ShadowBallContext> machine, ShadowBallContext ctx)
        {
            ctx.Npc.dontTakeDamage = !ctx.Boss.P2Draw;
        }

        protected override void SharedUpdate(VaultStateMachine<ShadowBallContext> machine, ShadowBallContext ctx)
        {
        }

        protected override IVaultState<ShadowBallContext> AuthorityUpdate(VaultStateMachine<ShadowBallContext> machine, ShadowBallContext ctx)
        {
            ctx.Npc.TargetClosest();

            return EndAttack(ctx);
        }
    }
}
