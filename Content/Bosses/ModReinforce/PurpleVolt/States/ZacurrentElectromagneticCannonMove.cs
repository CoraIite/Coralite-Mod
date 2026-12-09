using Coralite.Content.Bosses.ModReinforce.PurpleVolt.Core;
using Coralite.Core;
using Coralite.Helpers;
using Terraria;
using Terraria.Graphics.CameraModifiers;
using Terraria.ID;

namespace Coralite.Content.Bosses.ModReinforce.PurpleVolt.States
{
    /// <summary>
    /// 电磁炮（连段件，本 boss 唯一的持续射线）：<br/>
    /// Chase —— 高速飞到玩家上方 300 px（最多 4 秒）。<br/>
    /// Roll —— 垂直切出去绕 45 帧，摆出侧身姿态。<br/>
    /// Aim —— 前 10 帧还跟着玩家转，之后角度锁死并沿射线方向铺满 1220 px 的预警尘，抬头到位后 35 帧开火。<br/>
    /// Burst —— 2.5 秒射线，只以 0.017 rad/f（约每秒 58°）扫动，这个慢扫速就是逃生道：绕着龙跑就能出线。<br/>
    /// Recover —— 25 帧后摇。<br/>
    /// 旧 <c>ZacurrentDragon.ElectromagneticCannon</c>（AI.ElectromagneticCannon.cs:11-188）。
    /// </summary>
    internal static class ZacurrentElectromagneticCannonMove
    {
        private enum Beat
        {
            /// <summary>飞到玩家上方（旧 SonState 0）</summary>
            Chase = 0,
            /// <summary>绕飞半圈（旧 SonState 1）</summary>
            Roll = 1,
            /// <summary>锁定瞄准（旧 SonState 2）</summary>
            Aim = 2,
            /// <summary>射线持续（旧 SonState 3）</summary>
            Burst = 3,
            /// <summary>后摇（旧 SonState 4）</summary>
            Recover = 4,
        }

        /// <summary>射线伤害与出膛参数：从 1800 px 外朝嘴部生成（弹幕自己向外延伸）。沿用旧值 AI.ElectromagneticCannon.cs:126-129</summary>
        private static int CannonDamage() => Helper.GetProjDamage(100, 130, 150);

        /// <summary>返回 true 表示整招结束。</summary>
        public static bool Run(ZacurrentDragonContext ctx)
        {
            switch ((Beat)(int)ctx.SonState)
            {
                case Beat.Roll:
                    UpdateRoll(ctx);
                    return false;
                case Beat.Aim:
                    UpdateAim(ctx);
                    return false;
                case Beat.Burst:
                    UpdateBurst(ctx);
                    return false;
                case Beat.Recover:
                    ctx.Boss.TurnToNoRot();
                    ctx.Boss.FlyingFrame();
                    return ++ctx.Timer > 25;
                default:
                    UpdateChase(ctx);
                    return false;
            }
        }

        private static void UpdateChase(ZacurrentDragonContext ctx)
        {
            ZacurrentDragon boss = ctx.Boss;
            NPC npc = ctx.Npc;
            Vector2 targetPos = ctx.Target.Center + new Vector2(0, -300f);

            npc.direction = npc.spriteDirection = targetPos.X > npc.Center.X ? 1 : -1;
            npc.directionY = targetPos.Y > npc.Center.Y ? 1 : -1;
            boss.SetRotationNormally();
            boss.GetLengthToTargetPos(targetPos, out float xLength, out float yLength);

            if (xLength > 400f)
            {
                Helper.Movement_SimpleOneLine(ref npc.velocity.X, npc.direction, 24f,
                    0.6f, 0.8f, ZacurrentDirector.BallChaseDamp);
            }
            else
            {
                npc.velocity.X *= ZacurrentDirector.BallChaseDamp;
            }

            if (npc.directionY < 0)
            {
                boss.FlyingUp(0.55f, 20f, ZacurrentDirector.GravitationRiseDamp);
            }
            else if (yLength > ZacurrentDirector.BallChaseDeadZoneY)
            {
                Helper.Movement_SimpleOneLine(ref npc.velocity.Y, npc.directionY, 18f,
                    0.4f, 0.8f, ZacurrentDirector.BallChaseDamp);
                boss.FlyingFrame();
            }
            else
            {
                npc.velocity.Y *= ZacurrentDirector.BallChaseDamp;
                // 高度已经对上，加速把就位段走完
                ctx.Timer += 2;
                boss.FlyingFrame();
            }

            ctx.DeclareDirect();

            ctx.Timer++;
            bool arrived = xLength < 400f && yLength < 100f;
            if (ctx.Timer <= (60 * 4) && !arrived)
            {
                return;
            }

            ctx.SonState = (int)Beat.Roll;
            ctx.Timer = 0;
            boss.ResetAllOldCaches();
            boss.canDrawShadows = true;
            boss.IsDashing = true;
            boss.shadowScale = 1.15f;
            boss.shadowAlpha = 1;
            boss.currentSurrounding = true;
            ctx.NetUpdate();

            npc.velocity = (ctx.Target.Center - npc.Center).SafeNormalize(Vector2.Zero)
                .RotatedBy(-npc.direction * MathHelper.PiOver2) * 20f;
        }

        private static void UpdateRoll(ZacurrentDragonContext ctx)
        {
            ZacurrentDragon boss = ctx.Boss;
            NPC npc = ctx.Npc;

            boss.UpdateAllOldCaches();
            npc.velocity = npc.velocity.RotatedBy(-npc.spriteDirection * MathHelper.TwoPi / 60f);
            npc.rotation = npc.velocity.ToRotation();
            ctx.DeclareDirect();

            ctx.Timer++;
            if (ctx.Timer <= 45)
            {
                return;
            }

            ctx.SonState = (int)Beat.Aim;
            ctx.Timer = 0;
            boss.TurnToNoRot();
            boss.IsDashing = false;
            ctx.NetUpdate();
        }

        private static void UpdateAim(ZacurrentDragonContext ctx)
        {
            ZacurrentDragon boss = ctx.Boss;
            NPC npc = ctx.Npc;

            npc.velocity *= 0.9f;
            ctx.DeclareDirect();
            boss.UpdateAllOldCaches();

            // 前 10 帧还跟手，之后 Recorder 里的角度就锁死了
            if (ctx.Timer < 10)
            {
                npc.QuickSetDirection();
                boss.TurnToNoRot();
                ctx.Recorder = (ctx.Target.Center - npc.Center).ToRotation();
            }

            if (!VaultUtils.isServer)
            {
                Vector2 muzzle = npc.Center + ((npc.rotation - (npc.direction * 0.25f)).ToRotationVector2() * 60f);
                Vector2 dir = ctx.Recorder.ToRotationVector2();
                for (int i = 0; i < 3; i++)
                {
                    Dust dust = Dust.NewDustPerfect(muzzle + (dir * Main.rand.NextFloat(20f, 1220f)),
                        DustID.PortalBoltTrail,
                        dir.RotateByRandom(-ZacurrentDirector.CannonDustJitter, ZacurrentDirector.CannonDustJitter) * Main.rand.NextFloat(2f, ZacurrentDirector.CannonDustSpeedMax),
                        newColor: ZacurrentDragon.ZacurrentDustPurple,
                        Scale: Main.rand.NextFloat(ZacurrentDirector.GravitationDustScaleMin, ZacurrentDirector.GravitationDustScaleMax));
                    dust.noGravity = true;
                }
            }

            if (npc.frame.Y != ZacurrentDirector.BallSwingFrameY)
            {
                boss.FlyingFrame();
                return;
            }

            ctx.Timer++;
            if (ctx.Timer <= 35)
            {
                return;
            }

            ctx.SonState = (int)Beat.Burst;
            ctx.Timer = 0;
            npc.velocity *= 0;
            npc.TargetClosest();
            ctx.NetUpdate();

            Vector2 mouth = boss.GetMousePos();
            if (!VaultUtils.isClient)
            {
                npc.NewProjectileDirectInAI<PurpleElectromagneticCannon>(mouth + (ctx.Recorder.ToRotationVector2() * 1800f), mouth,
                    CannonDamage(), 0, npc.target, ZacurrentDirector.CannonBurstFrames, npc.whoAmI, 85);
            }

            if (!VaultUtils.isServer)
            {
                Helper.PlayPitched(CoraliteSoundID.PhantasmalDeathray_Zombie104, npc.Center, pitch: 0.3f);

                PunchCameraModifier modifier = new PunchCameraModifier(npc.Center, ctx.Recorder.ToRotationVector2() * 2f,
                    24, 20f, 20, ZacurrentDirector.ShakeFalloffDistance);
                Main.instance.CameraModifiers.Add(modifier);

                ZacurrentDragon.SetBackgroundLight(0.6f,
                    ZacurrentDirector.CannonBurstFrames * 3 / 4,
                    14);
            }

            boss.canDrawShadows = true;
            boss.ResetAllOldCaches();
        }

        private static void UpdateBurst(ZacurrentDragonContext ctx)
        {
            ZacurrentDragon boss = ctx.Boss;
            NPC npc = ctx.Npc;

            boss.UpdateAllOldCaches();

            // 朝向取射线远端，死区放宽，防止射线扫过头顶时来回翻面
            boss.SetSpriteDirectionFoTarget(boss.GetMousePos() + (ctx.Recorder.ToRotationVector2() * 2000f), 80f);
            boss.TurnToNoRot(1);
            ctx.Recorder = ctx.Recorder.AngleTowards((ctx.Target.Center - boss.GetMousePos()).ToRotation(), 0.017f);
            boss.FlyingFrame();

            float factor = Helper.SqrtEase(ctx.Timer / ZacurrentDirector.CannonBurstFrames);
            boss.shadowScale = Helper.Lerp(1f, 2f, factor);
            boss.shadowAlpha = Helper.Lerp(1f, 0f, factor);

            ctx.Timer++;
            if (!VaultUtils.isServer && ctx.Timer > 0 && ctx.Timer % 20 == 0)
            {
                PunchCameraModifier modifier = new PunchCameraModifier(npc.Center, Helper.NextVec2Dir(),
                    7, 12f, 20, ZacurrentDirector.ShakeFalloffDistance);
                Main.instance.CameraModifiers.Add(modifier);
            }

            if (ctx.Timer <= ZacurrentDirector.CannonBurstFrames)
            {
                return;
            }

            boss.canDrawShadows = false;
            boss.currentSurrounding = false;
            ctx.Timer = 0;
            ctx.SonState = (int)Beat.Recover;
            npc.QuickSetDirection();
            boss.TurnToNoRot();
            ctx.NetUpdate();
        }
    }
}
