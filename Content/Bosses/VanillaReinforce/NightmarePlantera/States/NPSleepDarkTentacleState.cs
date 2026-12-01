using Coralite.Content.Bosses.VanillaReinforce.NightmarePlantera.Core;
using Coralite.Core;
using Coralite.Helpers;
using InnoVault.StateMachines;
using Terraria;
using Terraria.Audio;

namespace Coralite.Content.Bosses.VanillaReinforce.NightmarePlantera.States
{
    /// <summary>
    /// 黑暗之触：瞄准 30 帧后吐出抓取触手，血越少同时吐得越多、缠得越久。
    /// </summary>
    [VaultState((int)NightmarePlanteraStateId.darkTentacle, typeof(NightmarePlanteraContext))]
    internal sealed class NPSleepDarkTentacleState : NightmarePlanteraStateBase
    {
        public override NightmarePlanteraStateId StateIndex => NightmarePlanteraStateId.darkTentacle;

        protected override void SharedUpdate(VaultStateMachine<NightmarePlanteraContext> machine, NightmarePlanteraContext ctx)
        {
            NPSleepingP1State.Phase1Tick(ctx);
            ctx.MeleeDamage = true;

            if (Timer < 30)
            {
                ctx.DeclareRotationTowardsTarget(0.1f);
                return;
            }

            if (Timer == 30)
            {
                SoundEngine.PlaySound(CoraliteSoundID.SpiderStaff_Item83, ctx.Npc.Center);
                ctx.Npc.velocity = -ctx.Npc.rotation.ToRotationVector2() * 6f;
            }
        }

        protected override IVaultState<NightmarePlanteraContext> AuthorityUpdate(VaultStateMachine<NightmarePlanteraContext> machine, NightmarePlanteraContext ctx)
        {
            NPC npc = ctx.Npc;

            if (Timer == 30)
            {
                int notFreeTime = 60;
                int maxFreeTime = 240;
                int extraTentacle = 0;

                if (npc.life < npc.lifeMax * NightmarePlanteraDirector.P1Tier1LifeRatio)
                {
                    notFreeTime += -20;
                    maxFreeTime += 80;
                    extraTentacle += 2;
                }

                if (npc.life < npc.lifeMax * NightmarePlanteraDirector.P1Tier2LifeRatio)
                {
                    notFreeTime += -20;
                    maxFreeTime += 80;
                    extraTentacle += 2;
                }

                int index = npc.NewNpcInAI_Server<NightmareCatcher>(npc.Center, npc.whoAmI, ai2: notFreeTime, ai3: maxFreeTime);
                Main.npc[index].velocity = npc.rotation.ToRotationVector2() * 8f;

                for (int i = 0; i < extraTentacle; i++)
                {
                    int index2 = npc.NewNpcInAI_Server<NightmareCatcher>(npc.Center, npc.whoAmI,
                        ai2: notFreeTime * 0.75f,
                        ai3: maxFreeTime * 0.75f);
                    float angle = Main.rand.NextFromList(-1.1f, 1.1f)
                        + Main.rand.NextFloat(-0.2f, 0.2f);
                    Main.npc[index2].velocity = (npc.rotation + angle).ToRotationVector2() * 8f;
                }

                ctx.NetUpdate();
            }

            return Timer >= 75 ? EndAttack(ctx) : null;
        }
    }
}
