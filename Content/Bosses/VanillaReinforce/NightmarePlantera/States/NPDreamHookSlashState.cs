using Coralite.Content.Bosses.VanillaReinforce.NightmarePlantera.Core;
using Coralite.Core;
using Coralite.Core.Systems.BossStateSystem;
using Coralite.Helpers;
using InnoVault.StateMachines;
using Terraria;

namespace Coralite.Content.Bosses.VanillaReinforce.NightmarePlantera.States
{
    /// <summary>
    /// 爪击：瞬移到玩家一侧后贴着半圆轨道来回摆，每 30 帧朝玩家甩一记爪痕（左右交替），甩满 4~6 记后
    /// 淡出蓄力再以 50 的速度直冲穿过去，收招时炸一圈噩梦光。<br/>
    /// 节拍：淡出 45 → 爪击 ShootCount×30 + 60 → 蓄力冲刺 80（或冲出 1400 px 就提前收）→ 收招 90。<br/>
    /// 公平阀：爪痕存活 160 帧、落点带 ±0.25 抖动但方向左右严格交替，是可读的节奏而不是乱打。<br/>
    /// 原 <c>HookSlash</c> + 四个 <c>_Son</c>（Phase.P2_Dream.cs:1203-1303）与 BT 序列 <c>BuildHookSlashTree</c>。
    /// </summary>
    [VaultState((int)NightmarePlanteraStateId.hookSlash, typeof(NightmarePlanteraContext))]
    internal sealed class NPDreamHookSlashState : NPDreamStateBase
    {
        private enum Beat
        {
            /// <summary>淡出瞬移</summary>
            Fade,
            /// <summary>半圆轨道甩爪</summary>
            Slash,
            /// <summary>淡出蓄力后直冲</summary>
            Warp,
            /// <summary>收招炸光</summary>
            Recover,
        }

        private static int P2HookDamage() => Helper.ScaleValueForDiffMode(40, 30, 25, 25);

        public override NightmarePlanteraStateId StateIndex => NightmarePlanteraStateId.hookSlash;

        private Beat CurrentBeat => (Beat)BeatIndex;

        /// <summary>贴着玩家哪一侧甩（0 = 右、1 = 左）。掷骰在瞬移那一刻，必须过线（C3）。</summary>
        private int side;

        public override void WriteHot(NightmarePlanteraContext ctx)
        {
            base.WriteHot(ctx);
            ctx.Hot[BossSlots.A] = side;
        }

        public override void ReadHot(NightmarePlanteraContext ctx)
        {
            base.ReadHot(ctx);
            side = (int)ctx.Hot[BossSlots.A];
        }

        protected override void Phase2Update(VaultStateMachine<NightmarePlanteraContext> machine, NightmarePlanteraContext ctx)
        {
            switch (CurrentBeat)
            {
                case Beat.Fade:
                    FadeBeat(ctx);
                    break;
                case Beat.Slash:
                    SlashBeat(ctx);
                    break;
                case Beat.Warp:
                    WarpBeat(ctx);
                    break;
                default:
                    RecoverBeat(ctx);
                    break;
            }
        }

        /// <summary>
        /// 落点：旧代码是 <c>(SonState - 1) * Pi.ToRotationVector2() * rand(500,600)</c>，而 <c>SonState</c> 在
        /// <c>OnTeleport</c> 里刚被掷成 1 或 2 —— 抽到左侧时退开 500~600，抽到右侧时系数为 0，直接落在玩家身上。
        /// 这是既有落点行为，原样保留（D10）；随机数照抽，否则后续序列错位。
        /// </summary>
        private void FadeBeat(NightmarePlanteraContext ctx)
        {
            NightmarePlantera boss = ctx.Boss;
            NPC npc = ctx.Npc;

            if (!FadeTickP2(ctx,
                () => ctx.TargetCenter + (side * -MathHelper.Pi.ToRotationVector2()
                    * boss.NextAttackFloat(500, 600)),
                onTeleport: () =>
                {
                    side = boss.AttackRandom.Next(1, 3) - 1;
                    npc.rotation = (ctx.TargetCenter - npc.Center).ToRotation();
                    ctx.ShootCount = boss.AttackRandom.Next(4, 7);
                }))
            {
                return;
            }

            SwitchBeat(ctx, (int)Beat.Slash);
        }

        private void SlashBeat(NightmarePlanteraContext ctx)
        {
            NPC npc = ctx.Npc;
            NightmarePlantera boss = ctx.Boss;
            HookSlashMovement(ctx, Timer, side);

            int slashFrames = (int)ctx.ShootCount * 30;
            if (Timer < slashFrames && Timer % 30 == 0)
            {
                Vector2 away = (npc.Center - ctx.TargetCenter).SafeNormalize(Vector2.One);
                float angle = away.ToRotation()
                    + (Timer % (30 * 2) == 0 ? MathHelper.PiOver4 : -MathHelper.PiOver4)
                    + boss.NextAttackFloat(-0.25f, 0.25f);

                npc.NewProjectileInAI_Server<HookSlash>(npc.Center + (away * 64f), Vector2.Zero,
                    P2HookDamage(), 0, npc.target,
                    ai0: boss.ZenithProjSeed0(), ai1: angle, ai2: 160f);
                ctx.NetUpdate();
            }

            if (Timer < slashFrames + 60)
            {
                return;
            }

            Helper.PlayPitched(CoraliteSoundID.EmpressOfLight_Dash_Item160, npc.Center, pitch: -0.7f);
            boss.canDrawWarp = true;
            SwitchBeat(ctx, (int)Beat.Warp);
        }

        /// <summary>蓄力：20 帧淡出、20 帧淡回，第 40 帧一口气冲出去。</summary>
        private void WarpBeat(NightmarePlanteraContext ctx)
        {
            NightmarePlantera boss = ctx.Boss;
            NPC npc = ctx.Npc;
            int half = 20;

            if (Timer < half * 2)
            {
                Drift(ctx);
                ctx.DeclareRotationTowardsTarget(0.3f);

                float sign = Timer < half ? -1f : 1f;
                boss.alpha += sign * (0.5f / 20f);
                boss.warpScale -= sign * (1.5f / 20f);

                // 前半段还在淡出，冲刺与提前收招的判定都不参与——旧代码在这里直接 return。
                if (Timer < half)
                {
                    return;
                }
            }

            if (Timer == half * 2)
            {
                boss.alpha = 1;
                boss.warpScale = 0;
                boss.canDrawWarp = false;
                npc.velocity += npc.rotation.ToRotationVector2() * 20f;
                if (npc.velocity.Length() > 50f)
                {
                    npc.velocity = npc.velocity.SafeNormalize(Vector2.Zero) * 50f;
                }

                ctx.NetUpdate();
            }

            if (Timer >= half * 2)
            {
                ctx.MeleeDamage = true;
            }

            if (Timer > 80
                || Vector2.Distance(npc.Center, ctx.TargetCenter) > 1400f)
            {
                SwitchBeat(ctx, (int)Beat.Recover);
            }
        }

        /// <summary>蓄力时被动往外飘，给冲刺留出助跑距离。</summary>
        private static void Drift(NightmarePlanteraContext ctx)
        {
            NPC npc = ctx.Npc;
            if (npc.velocity.Length() >= 12f)
            {
                return;
            }

            npc.velocity += (npc.Center - ctx.TargetCenter).SafeNormalize(Vector2.Zero) * 0.15f;
        }

        private void RecoverBeat(NightmarePlanteraContext ctx)
        {
            NPC npc = ctx.Npc;
            ctx.MeleeDamage = true;
            ctx.DeclareDamp(0.96f);
            ctx.DeclareRotationTowardsTarget(0.3f);

            if (Timer != 14)
            {
                return;
            }

            int damage = NightmarePlanteraDirector.P2SparkleDamage();
            for (int i = 0; i < 7; i++)
            {
                Vector2 dir = (npc.rotation + (i * 1f / 7 * MathHelper.TwoPi)).ToRotationVector2();
                npc.NewProjectileInAI_Server<NightmareSparkle_Normal>(npc.Center, dir, damage, 0);
            }

            ctx.NetUpdate();
        }

        protected override IVaultState<NightmarePlanteraContext> AuthorityUpdate(VaultStateMachine<NightmarePlanteraContext> machine, NightmarePlanteraContext ctx)
            => CurrentBeat == Beat.Recover && Timer > 90
                ? NPDreamP2State.Commit(ctx)
                : null;
    }
}
