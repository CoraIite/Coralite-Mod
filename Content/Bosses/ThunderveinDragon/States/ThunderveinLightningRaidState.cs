using Coralite.Content.Bosses.ThunderveinDragon.Core;
using Coralite.Core;
using Coralite.Helpers;
using InnoVault.StateMachines;
using System;
using Terraria;
using Terraria.Audio;

namespace Coralite.Content.Bosses.ThunderveinDragon.States
{
    /// <summary>
    /// 闪电突袭：三段乱窜之后接一次长冲，二阶段的长冲沿途留下交错电球。<br/>
    /// 节拍：Chase（保持 350~550 px 的横向带宽，最长 180 帧）→ Zig（3 段 12/14 帧的短冲，首段 ±(0.9~1.1)、后两段 (0.6~1.1) 正负交替）
    /// → Windup（向后扇翅 32/24 帧，反向运动即预告）→ BigDash（40 px/f 长冲 25 帧 → 0.8 刹车 → 40/35 帧后摇）。<br/>
    /// 公平阀：乱窜的偏角只在 700 px 内才加（远距离是直线，看得清）；长冲前的扇翅段身体明显后仰。<br/>
    /// 旧 AI.LightningRaid.cs（P1 :12-208 / P2 :210-417）
    /// </summary>
    [VaultState((int)ThunderveinDragon.AIStates.LightningRaid, typeof(ThunderveinDragonContext))]
    internal sealed class ThunderveinLightningRaidState : ThunderveinStateBase
    {
        public override ThunderveinDragon.AIStates StateIndex => ThunderveinDragon.AIStates.LightningRaid;

        private enum Beat
        {
            /// <summary>拉开跑道（旧 SonState 0）</summary>
            Chase = 0,
            /// <summary>三段乱窜（旧 1）</summary>
            Zig = 1,
            /// <summary>扇翅蓄力（旧 2）</summary>
            Windup = 2,
            /// <summary>长冲 + 刹车 + 后摇（旧 3）</summary>
            BigDash = 3,
        }

        /// <summary>乱窜单段 P1 12 / P2 14 帧，三段共 3×t−2 帧；长冲 25 帧。沿用旧值 AI.LightningRaid.cs:14-15,213-214,118</summary>
        private static int RaidZigFrames(int phase) => phase == 1 ? 12 : 14;

        /// <summary>乱窜弹幕伤害 20/30/70（ai2 55）；长冲 P1 50/60/120、P2 60/70/140（ai2 75）。沿用旧值 AI.LightningRaid.cs:74,152,349</summary>
        private static int RaidZigDamage() => Helper.GetProjDamage(20, 30, 70);

        private static int RaidBigDamage(int phase) => phase == 1 ? Helper.GetProjDamage(50, 60, 120) : Helper.GetProjDamage(60, 70, 140);

        /// <summary>
        /// 向后扇翅时长：旧代码从 frame.Y=4 起每 8 帧（P2 6 帧）推进一帧，超过第 7 帧起跳，即 4×8 = 32 / 4×6 = 24 帧。
        /// 改为按 Timer 判定（客户端可重建），翅膀帧仍按同一节奏推进。AI.LightningRaid.cs:143-148,340-345
        /// </summary>
        private static int RaidFlapFrames(int phase) => phase == 1 ? 32 : 24;

        private static int RaidFlapFrameTicks(int phase) => phase == 1 ? 8 : 6;

        /// <summary>长冲后后摇 P1 40 / P2 35 帧，FTW 15。沿用旧值 AI.LightningRaid.cs:201-203,409-411</summary>
        private static int RaidDelayFrames(int phase) => Main.getGoodWorld ? 15 : (phase == 1 ? 40 : 35);

        private Beat CurrentBeat => (Beat)BeatIndex;

        /// <summary>本帧起了一段乱窜，权威端同帧出短冲判定弹幕。</summary>
        private bool zigThisFrame;

        /// <summary>本帧长冲起跳。</summary>
        private bool bigDashThisFrame;

        protected override void SharedUpdate(VaultStateMachine<ThunderveinDragonContext> machine, ThunderveinDragonContext ctx)
        {
            zigThisFrame = false;
            bigDashThisFrame = false;

            switch (CurrentBeat)
            {
                case Beat.Zig:
                    UpdateZig(ctx);
                    break;
                case Beat.Windup:
                    UpdateWindup(ctx);
                    break;
                case Beat.BigDash:
                    UpdateBigDash(ctx);
                    break;
                default:
                    UpdateChase(ctx);
                    break;
            }
        }

        private void UpdateChase(ThunderveinDragonContext ctx)
        {
            ctx.Npc.QuickSetDirection();
            ctx.DeclareChase(ctx.Target.Center, ThunderveinDirector.RaidChase);
            ctx.DeclareRotationNormal();

            ctx.Boss.GetLengthToTargetPos(ctx.Target.Center, out float xLength, out float yLength);
            bool ready = xLength > 350f
                && yLength < 250f
                && Timer > 20;
            if (Timer <= 180 && !ready)
            {
                return;
            }

            ctx.Boss.DashFrame();
            ctx.Boss.ResetAllOldCaches();
            SwitchBeat(ctx, (int)Beat.Zig);
        }

        /// <summary>乱窜：每 12/14 帧换一次方向，共 3 段。旧 :68-131</summary>
        private void UpdateZig(ThunderveinDragonContext ctx)
        {
            NPC npc = ctx.Npc;
            ctx.DeclareDashing();
            ctx.ShadowScale = ThunderveinDirector.DashShadowScale;
            ctx.DeclareDirect();

            int zigFrames = RaidZigFrames(ctx.Phase);
            if (T == 0 || T % zigFrames == 0)
            {
                npc.TargetClosest();
                zigThisFrame = true;

                float targetRot = (ctx.Target.Center - npc.Center).ToRotation();
                // 偏角无条件抽取（两端 RNG 同序推进），只有 700 px 内才真正应用
                float offset = T == 0
                    ? ctx.AttackRandSign() * ctx.AttackRandFloat(0.9f, 1.1f)
                    : (T / zigFrames > 1 ? -1 : 1) * ctx.AttackRandFloat(0.6f, 1.1f);
                if (ctx.TargetDistance < 700f)
                {
                    targetRot += offset;
                }

                npc.velocity = targetRot.ToRotationVector2() * (T == 0 ? 35f : 30f);
                npc.rotation = npc.velocity.ToRotation();
                npc.direction = npc.spriteDirection = Math.Sign(npc.velocity.X);

                if (!Main.dedServ)
                {
                    SoundEngine.PlaySound(CoraliteSoundID.NoUse_Electric_Item93, npc.Center);
                }
            }

            ctx.Boss.UpdateAllOldCaches();

            if (Timer <= (zigFrames * 3) - 2)
            {
                return;
            }

            npc.velocity *= 0;
            npc.frame.X = 0;
            npc.frame.Y = 4;
            npc.frameCounter = 0;
            npc.rotation = LevelRotation(npc);
            npc.TargetClosest();
            SwitchBeat(ctx, (int)Beat.Windup);
        }

        /// <summary>
        /// 扇翅蓄力：从翅膀帧 4 起每 8/6 帧推一格，推过第 7 格起冲（= 32/24 帧）。<br/>
        /// 旧代码靠 <c>frameCounter</c> 计数，这里改为纯 Timer 推导，客户端可重建。旧 :132-177
        /// </summary>
        private void UpdateWindup(ThunderveinDragonContext ctx)
        {
            NPC npc = ctx.Npc;
            ctx.DrawShadows = true;
            ctx.CurrentSurrounding = true;
            ctx.ShadowScale = ThunderveinDirector.DashShadowScale;
            npc.QuickSetDirection();
            ctx.DeclareRotationNormal(0.2f);

            if (npc.velocity.Length() < 8f)
            {
                npc.velocity += (npc.Center - ctx.Target.Center).SafeNormalize(Vector2.Zero) * 0.65f;
            }

            ctx.DeclareDirect();
            ctx.Boss.UpdateAllOldCaches();
            npc.frame.Y = Math.Min(4 + (Timer / RaidFlapFrameTicks(ctx.Phase)), 7);

            if (Timer < RaidFlapFrames(ctx.Phase))
            {
                return;
            }

            ctx.Boss.DashFrame();
            Vector2 dir = (ctx.Target.Center - npc.Center).SafeNormalize(Vector2.Zero);
            npc.velocity = dir * 40f;
            npc.rotation = npc.velocity.ToRotation();
            npc.direction = npc.spriteDirection = Math.Sign(npc.velocity.X);
            bigDashThisFrame = true;
            PlayLaunchCue(ctx, dir);
            SwitchBeat(ctx, (int)Beat.BigDash);
        }

        private static void PlayLaunchCue(ThunderveinDragonContext ctx, Vector2 dir)
        {
            if (Main.dedServ)
            {
                return;
            }

            SoundEngine.PlaySound(CoraliteSoundID.NoUse_ElectricMagic_Item122, ctx.Npc.Center);
            ThunderveinDragon.SetBackgroundLight(0.4f,
                ThunderveinDirector.RaidBigDashFrames - 3, 8);
            Shake(ctx, dir * 2.3f, 14,
                5f, 20);
        }

        /// <summary>长冲 25 帧 → 刹车 → 后摇。旧 :178-207 / :375-415</summary>
        private void UpdateBigDash(ThunderveinDragonContext ctx)
        {
            NPC npc = ctx.Npc;
            ctx.DrawShadows = true;
            ctx.ShadowScale = ThunderveinDirector.DashShadowScale;
            ctx.Boss.UpdateAllOldCaches();

            int bigDash = ThunderveinDirector.RaidBigDashFrames;
            if (T < bigDash)
            {
                ctx.IsDashing = true;
                ctx.CurrentSurrounding = true;
                ctx.DeclareKeep();
                return;
            }

            if (T == bigDash)
            {
                npc.direction = npc.spriteDirection = Math.Sign(npc.velocity.X);
                npc.rotation = LevelRotation(npc);
                ctx.DeclareKeep();
                return;
            }

            ctx.DeclareDamp(0.8f);
            ctx.Boss.FlyingFrame();
            if (Math.Abs(npc.velocity.X) < 2f)
            {
                npc.QuickSetDirection();
                npc.rotation = LevelRotation(npc);
            }
        }

        protected override void OnBeatAdopted(ThunderveinDragonContext ctx, int previousBeat)
        {
            if (CurrentBeat == Beat.BigDash)
            {
                PlayLaunchCue(ctx, ctx.Npc.velocity.SafeNormalize(Vector2.Zero));
            }
        }

        protected override IVaultState<ThunderveinDragonContext> AuthorityUpdate(VaultStateMachine<ThunderveinDragonContext> machine, ThunderveinDragonContext ctx)
        {
            NPC npc = ctx.Npc;

            if (zigThisFrame)
            {
                zigThisFrame = false;
                ctx.NetUpdate();
                int type = ctx.Phase == 1 ? ModContent.ProjectileType<LightningDash>() : ModContent.ProjectileType<StrongLightningDash>();
                npc.NewProjectileDirectInAI(npc.Center, Vector2.Zero, type, RaidZigDamage(), 0,
                    -1, RaidZigFrames(ctx.Phase), npc.whoAmI, 55f);
            }

            if (bigDashThisFrame)
            {
                bigDashThisFrame = false;
                ctx.NetUpdate();
                int type = ctx.Phase == 1 ? ModContent.ProjectileType<LightningDash>() : ModContent.ProjectileType<StrongLightningDash>();
                // 一阶段长冲的 owner 是目标玩家，二阶段是 -1（沿用旧值 AI.LightningRaid.cs:155-156 / :352-353）
                npc.NewProjectileDirectInAI(npc.Center, Vector2.Zero, type, RaidBigDamage(ctx.Phase), 0,
                    ctx.Phase == 1 ? npc.target : -1, ThunderveinDirector.RaidBigDashFrames, npc.whoAmI, 75f);
            }

            // 二阶段长冲途中每 9 帧留一颗交错电球
            if (ctx.Phase != 1 && CurrentBeat == Beat.BigDash && T < ThunderveinDirector.RaidBigDashFrames
                && T % 9 == 0)
            {
                npc.NewProjectileDirectInAI<StrongerCrossLightingBall>(npc.Center, Vector2.Zero,
                    RaidBigDamage(ctx.Phase), 0, -1, npc.whoAmI,
                    npc.rotation + MathHelper.PiOver4 + (T / 20f * MathHelper.PiOver2)
                        + 0.001f);
            }

            if (CurrentBeat == Beat.BigDash && Timer > ThunderveinDirector.RaidBigDashFrames + RaidDelayFrames(ctx.Phase))
            {
                return EndAttack(ctx);
            }

            return null;
        }
    }
}
