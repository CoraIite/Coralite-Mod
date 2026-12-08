using Coralite.Content.Bosses.VanillaReinforce.NightmarePlantera.Core;
using Coralite.Core.Systems.BossStateSystem;
using Coralite.Helpers;
using InnoVault.StateMachines;
using Terraria;

namespace Coralite.Content.Bosses.VanillaReinforce.NightmarePlantera.States
{
    /// <summary>
    /// 幻影撕咬：绕着玩家高速公转，沿途撒只有 1 点伤害的假咬吓走位，每一轮结束才真咬一口；三轮之后本体扑上来咬。<br/>
    /// 节拍结构：公转撒假咬（ShootCount 帧）→ 真咬 → 再等 40 帧换轮，共三轮 → 淡出瞬移 → 扑咬 71 帧（第 10、20 帧各一口）→ 后摇 15 帧。<br/>
    /// 公平阀：假咬伤害 1、真咬前 50 帧张嘴预警、本体扑咬前的淡出与瞬移都是可见预告；ShootCount 每轮重抽（8×3 ~ 8×7），
    /// 所以真咬的时刻学不成固定拍子，但每一口都有自己的张嘴预警。
    /// </summary>
    [VaultState((int)NightmarePlanteraStateId.illusionBite, typeof(NightmarePlanteraContext))]
    internal sealed class NPNightmareIllusionBiteState : NPNightmareStateBase
    {
        private enum Beat
        {
            /// <summary>公转撒假咬</summary>
            Orbit,
            /// <summary>淡出瞬移到玩家身边</summary>
            Fade,
            /// <summary>扑咬</summary>
            Bite,
            /// <summary>后摇</summary>
            Recover,
        }

        public override NightmarePlanteraStateId StateIndex => NightmarePlanteraStateId.illusionBite;

        private Beat CurrentBeat => (Beat)BeatIndex;

        /// <summary>已经打完的公转轮数（槽 A）。旧代码用 <c>SonState</c> 兼任轮数与子拍，这里拆开。</summary>
        private int round;

        public override void OnEnter(VaultStateMachine<NightmarePlanteraContext> machine, NightmarePlanteraContext ctx)
        {
            base.OnEnter(machine, ctx);
            round = 0;
        }

        protected override void Phase3Update(VaultStateMachine<NightmarePlanteraContext> machine, NightmarePlanteraContext ctx)
        {
            switch (CurrentBeat)
            {
                case Beat.Orbit:
                    OrbitBeat(ctx);
                    break;
                case Beat.Fade:
                    FadeBeat(ctx);
                    break;
                case Beat.Bite:
                    BiteBeat(ctx);
                    break;
                default:
                    RecoverBeat(ctx);
                    break;
            }
        }

        /// <summary>绕玩家公转（400 帧一圈、半径 500），沿途撒假咬，本轮计时到点真咬一口。</summary>
        private void OrbitBeat(NightmarePlanteraContext ctx)
        {
            NightmarePlantera boss = ctx.Boss;
            NPC npc = ctx.Npc;

            float currentRot = boss.EXai1 + (Timer / (float)400 * MathHelper.TwoPi);
            ctx.DeclareApproach(ctx.TargetCenter + (currentRot.ToRotationVector2() * 500f),
                0.08f, 34f,
                0.85f, 450f);
            ctx.DeclareRotationTowardsVelocity(0.3f);

            int shootCount = (int)ctx.ShootCount;

            if (Timer < shootCount && Timer % 8 == 0)
            {
                npc.NewProjectileDirectInAI_Server<NightmareBite>(
                    ctx.TargetCenter + boss.NextAttackVector2CircularEdge(400f, 400f),
                    Vector2.Zero, 1, 0, npc.target,
                    2f, 40f, boss.ZenithProjSeed());
            }

            if (Timer == shootCount)
            {
                Vector2 pos = boss.PickTargetTeleportOffset(NightmarePlanteraDirector.P3BiteTeleportMin, NightmarePlanteraDirector.P3BiteTeleportMax);
                npc.NewProjectileDirectInAI_Server<NightmareBite>(
                    pos + boss.NextAttackVector2CircularEdge(100f, 100f),
                    Vector2.Zero, NightmarePlanteraDirector.P3BiteDamage(), 0, npc.target,
                    1f, 50f, boss.ZenithProjSeedNeg2());
                ctx.NetUpdate();
            }

            if (Timer <= shootCount + 40)
            {
                return;
            }

            round++;
            boss.EXai1 = (npc.Center - ctx.TargetCenter).ToRotation();
            ctx.ShootCount = boss.PickIllusionBiteShootCount();
            SwitchBeat(ctx, round >= 3 ? (int)Beat.Fade : (int)Beat.Orbit);
        }

        private void FadeBeat(NightmarePlanteraContext ctx)
        {
            NPC npc = ctx.Npc;

            if (!FadeTickP3(ctx,
                () => ctx.Boss.PickTargetTeleportOffset(NightmarePlanteraDirector.P3BiteTeleportMin, NightmarePlanteraDirector.P3BiteTeleportMax),
                onTeleport: () => npc.NewProjectileInAI_Server<NightmareBite>(npc.Center, Vector2.Zero,
                    NightmarePlanteraDirector.P3BiteDamage(), 4, ai0: 0, ai1: NightmarePlanteraDirector.P3BiteAi1, ai2: ctx.Boss.ZenithProjSeedNeg2()),
                postTeleport: () => npc.rotation = (ctx.TargetCenter - npc.Center).ToRotation()))
            {
                return;
            }

            SwitchBeat(ctx, (int)Beat.Bite);
        }

        /// <summary>扑咬本体：第 10、20 帧各一口，离得远就加速追、贴上就刹。</summary>
        private void BiteBeat(NightmarePlanteraContext ctx)
        {
            NPC npc = ctx.Npc;
            ctx.MeleeDamage = true;

            if (Timer == 10 || Timer == 20)
            {
                npc.NewProjectileInAI_Server<NightmareBite>(npc.Center, Vector2.Zero,
                    NightmarePlanteraDirector.P3BiteDamage(), 4, ai0: 0, ai1: NightmarePlanteraDirector.P3BiteAi1, ai2: ctx.Boss.ZenithProjSeedNeg2());
                ctx.NetUpdate();
            }

            LungeToTarget(ctx, 0.3f, 220f, 0.8f,
                30f, 0.8f);

            if (Timer > 71)
            {
                SwitchBeat(ctx, (int)Beat.Recover);
            }
        }

        private void RecoverBeat(NightmarePlanteraContext ctx)
        {
            ctx.DeclareDamp(0.88f);
            if (Timer > 5)
            {
                ctx.Boss.DoRotation(0.04f);
            }
        }

        protected override IVaultState<NightmarePlanteraContext> AuthorityUpdate(VaultStateMachine<NightmarePlanteraContext> machine, NightmarePlanteraContext ctx)
            => CurrentBeat == Beat.Recover && Timer > 15
                ? NPNightmareP3State.Commit(ctx)
                : null;

        public override void WriteHot(NightmarePlanteraContext ctx)
        {
            base.WriteHot(ctx);
            ctx.Hot[BossSlots.A] = round;
        }

        public override void ReadHot(NightmarePlanteraContext ctx)
        {
            base.ReadHot(ctx);
            round = (int)ctx.Hot[BossSlots.A];
        }
    }
}
