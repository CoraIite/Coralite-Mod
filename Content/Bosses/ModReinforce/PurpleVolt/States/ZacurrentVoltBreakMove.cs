using Coralite.Content.Bosses.ModReinforce.PurpleVolt.Core;
using Coralite.Core;
using Coralite.Helpers;
using System;
using Terraria;
using Terraria.Audio;

namespace Coralite.Content.Bosses.ModReinforce.PurpleVolt.States
{
    /// <summary>
    /// 电伏击穿（紫伏连段件）：<br/>
    /// Approach —— 绕到玩家左边或右边 700 px（方向由 <see cref="ZacurrentDragonContext.Recorder"/> 锁死），到位或 3 秒超时都进下一拍。<br/>
    /// Charge —— 36 帧收翅蓄力，红电沿横向铺出 1000 px 跑道、残影膨胀到 2.5——预告的是一条<b>水平</b>轨迹，
    /// 所以躲法是上下走，不是左右跑。<br/>
    /// Dash —— 55 px/f 横穿全场，途中 Z 字折返四次，每 3 帧向自己脚下 400 px 丢一发落雷（横穿轨迹下方会留下一排雷）。<br/>
    /// 旧 <c>ZacurrentDragon.VoltBreak</c>（AI.VoltBreak.cs:13-197）。
    /// </summary>
    internal static class ZacurrentVoltBreakMove
    {
        /// <summary>横冲伤害。沿用旧值 AI.VoltBreak.cs:107</summary>
        private static int BreakDashDamage() => Helper.GetProjDamage(130, 160, 200);

        private static int BreakThunderDamage() => Helper.GetProjDamage(100, 150, 200);

        /// <summary>返回 true 表示整招结束。</summary>
        public static bool Run(ZacurrentDragonContext ctx)
        {
            switch ((ZacurrentRaidBeat)(int)ctx.SonState)
            {
                case ZacurrentRaidBeat.ReadyBigDash:
                    UpdateCharge(ctx);
                    return false;
                case ZacurrentRaidBeat.BigDash:
                    return UpdateDash(ctx);
                default:
                    UpdateApproach(ctx);
                    return false;
            }
        }

        private static void UpdateApproach(ZacurrentDragonContext ctx)
        {
            ZacurrentDragon boss = ctx.Boss;
            NPC npc = ctx.Npc;

            Vector2 targetPos = ctx.Target.Center + new Vector2(ctx.Recorder * 700f, 0);
            Vector2 dir = targetPos - npc.Center;

            float speed = npc.velocity.Length();
            float aimSpeed = Math.Clamp(dir.Length() / 300f, 0, 1) * 60f;
            npc.velocity = dir.ToRotation().ToRotationVector2() * Helper.Lerp(speed, aimSpeed, 0.85f);
            ctx.DeclareDirect();

            boss.SetSpriteDirectionFoTarget(targetPos);
            boss.SetRotationNormally();
            boss.FlyingFrame();

            ctx.Timer++;
            if (ctx.Timer <= (60 * 3)
                && Vector2.Distance(targetPos, npc.Center) >= 80f)
            {
                return;
            }

            ctx.SonState = (int)ZacurrentRaidBeat.ReadyBigDash;
            ctx.Timer = 0;
            npc.frame.Y = 8;
            ctx.NetUpdate();

            if (!VaultUtils.isServer)
            {
                Helper.PlayPitched("Electric/Charge", 1f, 0, npc.Center);
            }
        }

        private static void UpdateCharge(ZacurrentDragonContext ctx)
        {
            // 收翅蓄力段长度（帧图从第 8 帧倒着收回去）。沿用旧值 AI.VoltBreak.cs:40,47
            const int BreakChargeFrames = 6 * 6;

            ZacurrentDragon boss = ctx.Boss;
            NPC npc = ctx.Npc;

            boss.SetSpriteDirectionFoTarget();
            boss.TurnToNoRot();

            // 前半段还允许微调身位，后半段锁死（起手位置即承诺）
            if (ctx.Timer < BreakChargeFrames / 2)
            {
                Vector2 targetPos = ctx.Target.Center + new Vector2(ctx.Recorder * 650f, 0);
                boss.GetLengthToTargetPos(targetPos, out float xLength, out float yLength);

                if (xLength > 50f)
                {
                    Helper.Movement_SimpleOneLine(ref npc.velocity.X, npc.direction, 8f,
                        0.3f, 0.6f, ZacurrentDirector.BallChaseDamp);
                }
                else
                {
                    npc.velocity.X *= ZacurrentDirector.BallChaseDamp;
                }

                if (npc.directionY < 0)
                {
                    boss.FlyingUp(0.35f, 15f, ZacurrentDirector.GravitationRiseDamp);
                }
                else if (yLength > ZacurrentDirector.BallChaseDeadZoneY)
                {
                    Helper.Movement_SimpleOneLine(ref npc.velocity.Y, npc.directionY, 8f,
                        0.3f, 0.5f, ZacurrentDirector.BallChaseDamp);
                }
                else
                {
                    npc.velocity.Y *= ZacurrentDirector.GravitationRiseDamp;
                }
            }

            ctx.DeclareDirect();
            boss.UpdateAllOldCaches();

            if (++npc.frameCounter > 6)
            {
                npc.frameCounter = 0;
                npc.frame.Y--;
            }

            if (!VaultUtils.isServer)
            {
                if (ctx.Timer < BreakChargeFrames / 2)
                {
                    // 横向铺出跑道：预告的是水平轨迹
                    Vector2 pos = npc.Center + Main.rand.NextVector2Circular(npc.width / 2, npc.width / 2);
                    pos += ctx.Timer / (BreakChargeFrames / 2) * new Vector2(-ctx.Recorder, 0) * 1000f;
                    ZacurrentDragon.RedElectricParticle(pos);
                }

                if (Main.rand.NextBool())
                {
                    float radius = Helper.Lerp(80f, 250f, ctx.Timer / BreakChargeFrames);
                    ZacurrentDragon.RedElectricParticle(npc.Center + Main.rand.NextVector2CircularEdge(radius, radius));
                }
            }

            boss.shadowScale = Helper.Lerp(1, 2.5f, ctx.Timer / BreakChargeFrames);
            boss.shadowAlpha = Helper.Lerp(1, 0, ctx.Timer / BreakChargeFrames);

            ctx.Timer++;
            if (ctx.Timer <= BreakChargeFrames)
            {
                return;
            }

            ctx.SonState = (int)ZacurrentRaidBeat.BigDash;
            ctx.Timer = 0;
            boss.IsDashing = true;

            npc.NewProjectileInAI_Server<RedDash>(npc.Center, Vector2.Zero, BreakDashDamage(), 0
                , npc.target, ZacurrentDirector.BreakDashFrames, npc.whoAmI, 14);

            if (!VaultUtils.isServer)
            {
                SoundEngine.PlaySound(CoraliteSoundID.NoUse_ElectricMagic_Item122, npc.Center);
            }

            // 冲刺方向是纯水平的，与蓄力期铺出的跑道一致
            Vector2 dashDir = new Vector2(-ctx.Recorder, 0);
            npc.velocity = dashDir * 55f;
            npc.rotation = npc.velocity.ToRotation();
            npc.direction = npc.spriteDirection = Math.Sign(npc.velocity.X);
            boss.shadowScale = 1.1f;
            boss.shadowAlpha = 1;
            ctx.DeclareDirect();
            ctx.NetUpdate();

            // 镜头与风环按"朝玩家"的方向踢（旧行为，与实际冲刺方向可以不同）
            ZacurrentRaidShared.DashLaunchEffects(ctx, (ctx.Target.Center - npc.Center).SafeNormalize(Vector2.Zero), ZacurrentDirector.BreakDashFrames);
        }

        private static bool UpdateDash(ZacurrentDragonContext ctx)
        {
            ZacurrentDragon boss = ctx.Boss;
            NPC npc = ctx.Npc;

            boss.UpdateAllOldCaches();

            if (ctx.Timer < ZacurrentDirector.BreakDashFrames)
            {
                ZacurrentZMove.Apply(ctx, ZacurrentDirector.BreakDashFrames);
                npc.rotation = npc.velocity.ToRotation();
                ctx.DeclareDirect();

                if (ctx.Timer % 3 == 0)
                {
                    npc.NewProjectileInAI_Server<PurpleSmallThunderFall>(npc.Center + new Vector2(0, 400f), Vector2.Zero
                        , BreakThunderDamage(), 0, npc.target
                        , 35f + ctx.Timer, npc.whoAmI, 65);
                }
            }
            else if (ctx.Timer == ZacurrentDirector.BreakDashFrames)
            {
                ZacurrentRaidShared.SettleAfterDash(ctx);
            }
            else
            {
                ZacurrentRaidShared.BrakeAfterDash(ctx);
            }

            ctx.Timer++;
            return ctx.Timer > ZacurrentDirector.BreakDashFrames + ZacurrentDirector.RaidRestFrames();
        }

        /// <summary>进招初始值：掷出从左边还是右边横穿。旧 AI.VoltBreak.cs:200-203</summary>
        public static void SetStartValue(ZacurrentDragonContext ctx)
            => ctx.Recorder = ctx.AttackRandom.Next(2) == 0 ? -1 : 1;
    }
}
