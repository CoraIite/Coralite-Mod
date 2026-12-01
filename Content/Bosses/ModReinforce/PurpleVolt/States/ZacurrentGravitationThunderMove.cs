using Coralite.Content.Bosses.ModReinforce.PurpleVolt.Core;
using Coralite.Core;
using Coralite.Helpers;
using System;
using Terraria;
using Terraria.Audio;
using Terraria.ID;

namespace Coralite.Content.Bosses.ModReinforce.PurpleVolt.States
{
    /// <summary>
    /// 引力电球（连段件，不作单招出现）：<br/>
    /// Chase —— 边扇翅膀边贴近玩家，嘴前的紫尘从 240 px 收束到 100 px，这就是"要吐球了"的预告；
    /// 翅膀回到第 0 帧且过了 45 帧才进入下一拍，保证每次出手姿态一致。<br/>
    /// Shoot —— 抬头张嘴 10 帧后吐出一颗长时间牵引玩家的雷球。<br/>
    /// Burst / Recover —— 残影膨胀 40 帧（后坐表现），再 30 帧后摇收招。<br/>
    /// 旧 <c>ZacurrentDragon.GravitationThunder</c>（AI.GravitationThunder.cs:12-128）。
    /// </summary>
    internal static class ZacurrentGravitationThunderMove
    {
        private enum Beat
        {
            /// <summary>扇翅膀贴近（旧 SonState 0）</summary>
            Chase = 0,
            /// <summary>抬头吐球（旧 SonState 1）</summary>
            Shoot = 1,
            /// <summary>残影膨胀（旧 SonState 2）</summary>
            Burst = 2,
            /// <summary>后摇（旧 SonState 3）</summary>
            Recover = 3,
        }

        /// <summary>引力雷球伤害。沿用旧值 AI.GravitationThunder.cs:80</summary>
        private static int GravitationBallDamage() => Helper.GetProjDamage(150, 200, 250);

        /// <summary>返回 true 表示整招结束。<paramref name="maxTime"/> 为引力雷球的持续时长。</summary>
        public static bool Run(ZacurrentDragonContext ctx, int maxTime = (60 * 5))
        {
            switch ((Beat)(int)ctx.SonState)
            {
                case Beat.Shoot:
                    UpdateShoot(ctx, maxTime);
                    return false;
                case Beat.Burst:
                    UpdateBurst(ctx);
                    return false;
                case Beat.Recover:
                    ctx.Boss.FlyingFrame();
                    ctx.Timer++;
                    return ctx.Timer > 30;
                default:
                    UpdateChase(ctx);
                    return false;
            }
        }

        private static void UpdateChase(ZacurrentDragonContext ctx)
        {
            ZacurrentDragon boss = ctx.Boss;
            NPC npc = ctx.Npc;
            Vector2 pos = boss.GetMousePos();

            if (!VaultUtils.isServer)
            {
                // 嘴前的汇聚尘：散布半径随蓄力收束，收完即出手
                float edge = (240f
                    - (140f * Math.Clamp(ctx.Timer / 45, 0, 1))) / 2;
                Vector2 center = pos + Helper.NextVec2Dir(edge - 1, edge);
                Dust dust = Dust.NewDustPerfect(pos, DustID.PortalBoltTrail,
                    (pos - center).SafeNormalize(Vector2.Zero) * Main.rand.NextFloat(2f, 4f),
                    newColor: ZacurrentDragon.ZacurrentDustPurple,
                    Scale: Main.rand.NextFloat(ZacurrentDirector.GravitationDustScaleMin, ZacurrentDirector.GravitationDustScaleMax));
                dust.noGravity = true;
            }

            npc.QuickSetDirection();
            boss.GetLengthToTargetPos(ctx.Target.Center, out float xLength, out float yLength);

            if (xLength > 50f)
            {
                Helper.Movement_SimpleOneLine(ref npc.velocity.X, npc.direction, 8f,
                    0.3f, 0.6f, 0.95f);
            }
            else
            {
                npc.velocity.X *= 0.95f;
            }

            if (npc.directionY < 0)
            {
                boss.FlyingUp(0.35f, 15f, ZacurrentDirector.GravitationRiseDamp);
            }
            else if (yLength > 70f)
            {
                Helper.Movement_SimpleOneLine(ref npc.velocity.Y, npc.directionY, 5f,
                    0.3f, 0.5f, 0.95f);
                boss.FlyingFrame();
            }
            else
            {
                npc.velocity.Y *= 0.95f;
                boss.FlyingFrame();
            }

            boss.SetRotationNormally();
            ctx.DeclareDirect();

            ctx.Timer++;
            if (npc.frame.Y == 0 && ctx.Timer > 45)
            {
                ctx.SonState = (int)Beat.Shoot;
                ctx.Timer = 0;
                ctx.NetUpdate();
            }
        }

        private static void UpdateShoot(ZacurrentDragonContext ctx, int maxTime)
        {
            ZacurrentDragon boss = ctx.Boss;
            NPC npc = ctx.Npc;

            npc.velocity *= 0.96f;
            ctx.DeclareDirect();
            npc.QuickSetDirection();
            boss.TurnToNoRot();

            // 抬头到位才开始数出手帧
            if (npc.frame.Y != 4)
            {
                boss.FlyingFrame();
                return;
            }

            ctx.Timer++;
            if (ctx.Timer <= 10)
            {
                return;
            }

            ctx.SonState = (int)Beat.Burst;
            ctx.Timer = 0;
            ctx.NetUpdate();

            Vector2 mouth = boss.GetMousePos();
            if (!VaultUtils.isClient)
            {
                npc.NewProjectileDirectInAI<PurpleGravitationThunderBall>(mouth,
                    (ctx.Target.Center - mouth).SafeNormalize(Vector2.Zero) * 2f,
                    GravitationBallDamage(), 0, npc.target, maxTime);
            }

            if (!VaultUtils.isServer)
            {
                SoundEngine.PlaySound(CoraliteSoundID.NoUse_Electric_Item93, npc.Center);
            }

            boss.canDrawShadows = true;
            boss.ResetAllOldCaches();
        }

        private static void UpdateBurst(ZacurrentDragonContext ctx)
        {
            ZacurrentDragon boss = ctx.Boss;
            NPC npc = ctx.Npc;

            boss.UpdateAllOldCaches();

            float factor = Helper.SqrtEase(ctx.Timer / 40);
            boss.shadowScale = Helper.Lerp(1f, 1.5f, factor);
            boss.shadowAlpha = Helper.Lerp(1f, 0f, factor);

            // 帧图快速走完回到 0（吐完球抖一下）
            if (npc.frame.Y != 0 && ++npc.frameCounter > 1)
            {
                npc.frameCounter = 0;
                if (++npc.frame.Y > ZacurrentDirector.WingFrameMax)
                {
                    npc.frame.Y = 0;
                }
            }

            ctx.Timer++;
            if (ctx.Timer <= 40)
            {
                return;
            }

            boss.canDrawShadows = false;
            ctx.Timer = 0;
            ctx.SonState = (int)Beat.Recover;
            ctx.NetUpdate();
        }
    }
}
