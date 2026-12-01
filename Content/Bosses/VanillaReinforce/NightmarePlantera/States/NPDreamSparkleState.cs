using Coralite.Content.Bosses.VanillaReinforce.NightmarePlantera.Core;
using Coralite.Core;
using Coralite.Helpers;
using InnoVault.StateMachines;
using Terraria;

namespace Coralite.Content.Bosses.VanillaReinforce.NightmarePlantera.States
{
    /// <summary>
    /// 梦境之光：绕着玩家慢慢公转，分两波在玩家周围摆出 14 发会滚动收束的噩梦光；第二段里其中一发会变成美梦光，
    /// 玩家打下它就能推进梦境进度（不打就吃满第二段的尖刺洞）。这是二阶段唯一"给你选择"的一手。<br/>
    /// 节拍：贴脸瞬移 45 → 布光 210（第 10 / 160 帧各一波）→ 布光带惩罚 200（第 80 帧一波、每 20 帧四向尖刺）。<br/>
    /// 原 <c>DreamSparkle</c>（Phase.P2_Dream.cs:1780-1900）。
    /// </summary>
    [VaultState((int)NightmarePlanteraStateId.dreamSparkle, typeof(NightmarePlanteraContext))]
    internal sealed class NPDreamSparkleState : NPDreamStateBase
    {
        private enum Beat
        {
            /// <summary>贴脸瞬移</summary>
            Fade,
            /// <summary>第一段布光</summary>
            Ring,
            /// <summary>第二段布光 + 尖刺惩罚</summary>
            Exchange,
        }

        public override NightmarePlanteraStateId StateIndex => NightmarePlanteraStateId.dreamSparkle;

        private Beat CurrentBeat => (Beat)BeatIndex;

        protected override void Phase2Update(VaultStateMachine<NightmarePlanteraContext> machine, NightmarePlanteraContext ctx)
        {
            switch (CurrentBeat)
            {
                case Beat.Fade:
                    FadeBeat(ctx);
                    break;
                case Beat.Ring:
                    RingBeat(ctx);
                    break;
                default:
                    ExchangeBeat(ctx);
                    break;
            }
        }

        private void FadeBeat(NightmarePlanteraContext ctx)
        {
            NPC npc = ctx.Npc;

            if (!FadeTickP2(ctx,
                () => ctx.Boss.PickTargetTeleportOffset(150f, 200f),
                postTeleport: () =>
                {
                    npc.rotation = (ctx.TargetCenter - npc.Center).ToRotation();
                    npc.velocity = (npc.rotation + MathHelper.Pi).ToRotationVector2();
                    ctx.ShootCount = npc.rotation + MathHelper.Pi;
                }))
            {
                return;
            }

            SwitchBeat(ctx, (int)Beat.Ring);
        }

        private void RingBeat(NightmarePlanteraContext ctx)
        {
            Orbit(ctx);
            ctx.DeclareRotationTowardsVelocity(0.3f);

            if (Timer == 10 || Timer == 160)
            {
                SparkleRing(ctx, 60, 80, -1);
            }

            if (Timer > 210)
            {
                SwitchBeat(ctx, (int)Beat.Exchange);
            }
        }

        /// <summary>
        /// 第二段：旧代码在这里算了一整套绕行数学却<b>没有把结果写回 velocity</b>，本体实际是靠惯性滑行的。
        /// 这是既有手感的一部分，原样保留（D10）——不要"顺手修好"。
        /// </summary>
        private void ExchangeBeat(NightmarePlanteraContext ctx)
        {
            NPC npc = ctx.Npc;
            NightmarePlantera boss = ctx.Boss;

            if (Timer == 80)
            {
                SparkleRing(ctx, 150, 180,
                    boss.AttackRandom.Next(14));
            }

            if (Timer < 140 && Timer % 20 == 0)
            {
                float angle = (npc.Center - ctx.TargetCenter).ToRotation();
                int damage = NightmarePlanteraDirector.P2SparkleDamage();

                for (int i = 0; i < 4; i++)
                {
                    float spoke = angle + (i * MathHelper.PiOver2);
                    npc.NewProjectileDirectInAI_Server<ConfusionHole>(
                        ctx.TargetCenter + (spoke.ToRotationVector2() * 600f),
                        // 旧 Timer 是 float（ai[3]），这里的除法要保持浮点，否则四根刺的旋进会变成阶梯。
                        (spoke + MathHelper.Pi + (Timer / 28f * 0.1f)).ToRotationVector2(),
                        damage, 0, npc.target, 45f, boss.ZenithProjSeed(),
                        700f);
                }

                ctx.NetUpdate();
            }
        }

        /// <summary>绕玩家的公转，两段共用。</summary>
        private void Orbit(NightmarePlanteraContext ctx)
        {
            float currentRot = ctx.ShootCount + (Timer / 400f * MathHelper.TwoPi);
            ctx.DeclareApproach(ctx.TargetCenter + (currentRot.ToRotationVector2() * 500f),
                0.08f, 34f,
                0.85f, 450f);
        }

        /// <summary>
        /// 在玩家周围半径 150 处摆一圈 14 发滚动噩梦光，逐发延迟 6 帧形成扫过去的感觉。<br/>
        /// <paramref name="exchangeIndex"/> ≥ 0 时那一发会变成可被打下的美梦光（ai1 = 1）。
        /// </summary>
        private static void SparkleRing(NightmarePlanteraContext ctx, int rollMin, int rollMaxExclusive, int exchangeIndex)
        {
            NPC npc = ctx.Npc;
            NightmarePlantera boss = ctx.Boss;
            int damage = NightmarePlanteraDirector.P2SparkleDamage();
            int rollingTime = boss.AttackRandom.Next(rollMin, rollMaxExclusive);
            float rot = boss.NextAttackFloat(MathHelper.TwoPi);
            bool exchanged = false;

            for (int i = 0; i < 14; i++)
            {
                Vector2 pos = ctx.TargetCenter
                    + (((i * MathHelper.Pi / 14) + rot).ToRotationVector2() * 150f);

                float ai1 = 0;
                if (!exchanged && i == exchangeIndex)
                {
                    exchanged = true;
                    ai1 = 1;
                }

                npc.NewProjectileInAI_Server<NightmareSparkle_Rolling>(pos, Vector2.Zero, damage, 0, npc.target,
                    rollingTime + (i * 6), ai1, 550f);
            }

            ctx.NetUpdate();
            Helper.PlayPitched(CoraliteSoundID.EmpressOfLight_Dash_Item160, npc.Center, volumeAdjust: -0.2f, pitch: -1f);
        }

        protected override IVaultState<NightmarePlanteraContext> AuthorityUpdate(VaultStateMachine<NightmarePlanteraContext> machine, NightmarePlanteraContext ctx)
            => CurrentBeat == Beat.Exchange && Timer > 200
                ? NPDreamP2State.Commit(ctx)
                : null;
    }
}
