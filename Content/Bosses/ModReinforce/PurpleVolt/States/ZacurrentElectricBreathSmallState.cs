using Coralite.Content.Bosses.ModReinforce.PurpleVolt.Core;
using Coralite.Core;
using Coralite.Helpers;
using InnoVault.StateMachines;
using System;
using Terraria;
using Terraria.Audio;
using Terraria.Graphics.CameraModifiers;
using Terraria.ID;

namespace Coralite.Content.Bosses.ModReinforce.PurpleVolt.States
{
    /// <summary>两种电流吐息共用的小件：侧翼就位飞行与嘴部预警尘。旧 AI.ElectricBreathSmall.cs:112-216</summary>
    internal static class ZacurrentBreathShared
    {
        /// <summary>
        /// 侧翼就位：飞到玩家左 / 右 400 px、指定高度处，同时把吐息角慢慢转向玩家。
        /// <paramref name="targetY"/> 为相对玩家的高度偏移，<paramref name="mouthDust"/> 决定进入 750 px 后是否张嘴铺预警。
        /// 返回 true 表示"追不上，整招放弃"。旧 AI.ElectricBreathSmall.cs:112-182
        /// </summary>
        public static bool FlyToSide(ZacurrentDragonContext ctx, int maxTime, float targetY, bool mouthDust = true)
        {
            ZacurrentDragon boss = ctx.Boss;
            NPC npc = ctx.Npc;

            if (ctx.Timer == 0)
            {
                ctx.Recorder = (ctx.Target.Center - npc.Center).ToRotation();
            }

            ctx.Recorder = ctx.Recorder.AngleTowards((ctx.Target.Center - npc.Center).ToRotation(), 0.08f);

            Vector2 targetPos = ctx.Target.Center + new Vector2(ctx.Recorder2 > 0 ? -ZacurrentDirector.BreathSideOffset : ZacurrentDirector.BreathSideOffset, targetY);
            boss.GetLengthToTargetPos(targetPos, out float xLength, out float yLength);

            npc.direction = targetPos.X > npc.Center.X ? 1 : -1;
            npc.directionY = targetPos.Y > npc.Center.Y ? 1 : -1;
            boss.SetSpriteDirectionFoTarget();
            boss.SetRotationNormally();

            if (xLength > 300f)
            {
                Helper.Movement_SimpleOneLine(ref npc.velocity.X, npc.direction, 24f,
                    0.4f, 0.6f, ZacurrentDirector.BallChaseDamp);
            }
            else if (xLength < 100f)
            {
                Helper.Movement_SimpleOneLine(ref npc.velocity.X, -npc.direction, 24f,
                    0.4f, 0.6f, ZacurrentDirector.BallChaseDamp);
            }
            else
            {
                npc.velocity.X *= 0.92f;
                ctx.Timer += 20;
            }

            if (npc.directionY < 0)
            {
                boss.FlyingUp(0.9f, 20f, 0.85f);
            }
            else if (yLength > 50f)
            {
                Helper.Movement_SimpleOneLine(ref npc.velocity.Y, npc.directionY, 16f,
                    0.45f, 1f, ZacurrentDirector.BallChaseDamp);
                boss.FlyingFrame();
            }
            else
            {
                npc.velocity.Y *= 0.9f;
                boss.FlyingFrame();
            }

            ctx.DeclareDirect();

            if (mouthDust && npc.Distance(ctx.Target.Center) < 750f)
            {
                boss.OpenMouse = true;
                MouthDust(ctx);

                if (!VaultUtils.isServer && ctx.Timer % 2 == 0 && Main.rand.NextBool(3))
                {
                    // 落点指示：粒子始终追着射线终点，玩家看粒子就知道这一发往哪打
                    ElectricParticle_PurpleFollow.Spawn(BreathEnd(ctx), Main.rand.NextVector2CircularEdge(28f, 28f)
                        , () => BreathEnd(ctx));
                }
            }
            else
            {
                boss.OpenMouse = false;
            }

            ctx.Timer++;
            if (ctx.Timer <= maxTime)
            {
                return false;
            }

            // 追不上就别演：直接放弃整招
            if (npc.Distance(ctx.Target.Center) > 1400f)
            {
                return true;
            }

            ctx.SonState++;
            ctx.Timer = 0;
            boss.OpenMouse = true;
            ctx.NetUpdate();
            return false;
        }

        /// <summary>当前吐息角下的射线终点（玩家距离 + 延伸量）。</summary>
        public static Vector2 BreathEnd(ZacurrentDragonContext ctx)
        {
            Vector2 mouth = ctx.Boss.GetMousePos();
            return mouth + (ctx.Recorder.ToRotationVector2() * ((ctx.Target.Center - mouth).Length() + 200f));
        }

        /// <summary>嘴部与落点两头的预警尘。纯本地。旧 AI.ElectricBreathSmall.cs:187-216</summary>
        public static void MouthDust(ZacurrentDragonContext ctx)
        {
            if (VaultUtils.isServer)
            {
                return;
            }

            Vector2 mouth = ctx.Boss.GetMousePos();
            Vector2 dir = ctx.Recorder.ToRotationVector2();

            if (Main.rand.NextBool())
            {
                Dust dust = Dust.NewDustPerfect(mouth + (dir * Main.rand.NextFloat(20f, 150f)), DustID.PortalBoltTrail
                    , dir.RotateByRandom(-ZacurrentDirector.CannonDustJitter, ZacurrentDirector.CannonDustJitter) * Main.rand.NextFloat(2f, ZacurrentDirector.CannonDustSpeedMax)
                    , newColor: ZacurrentDragon.ZacurrentDustPurple
                    , Scale: Main.rand.NextFloat(ZacurrentDirector.GravitationDustScaleMin, ZacurrentDirector.GravitationDustScaleMax));
                dust.noGravity = true;
            }

            if (Main.rand.NextBool())
            {
                Dust dust = Dust.NewDustPerfect(BreathEnd(ctx) + Main.rand.NextVector2Circular(32f, 32f), DustID.PortalBoltTrail
                    , -dir.RotateByRandom(-ZacurrentDirector.CannonDustJitter, ZacurrentDirector.CannonDustJitter) * Main.rand.NextFloat(2f, ZacurrentDirector.CannonDustSpeedMax)
                    , newColor: ZacurrentDragon.ZacurrentDustPurple
                    , Scale: Main.rand.NextFloat(ZacurrentDirector.GravitationDustScaleMin, ZacurrentDirector.GravitationDustScaleMax));
                dust.noGravity = true;
            }
        }

        /// <summary>吐息期的距离带巡航（中间带衰减系数与通用巡航不同，单列一份）。旧 AI.ElectricBreathSmall.cs:33-45</summary>
        public static void CruiseWhileBreathing(ZacurrentDragonContext ctx, float middleDamp)
        {
            NPC npc = ctx.Npc;
            float distance = npc.Center.Distance(ctx.Target.Center);

            if (distance < 400f)
            {
                if (npc.velocity.Length() < 8f)
                {
                    npc.velocity += (npc.Center - ctx.Target.Center).SafeNormalize(Vector2.Zero) * ZacurrentDirector.BallFlyAccel;
                }
            }
            else if (distance > 900f)
            {
                if (npc.velocity.Length() < 20f)
                {
                    npc.velocity += (ctx.Target.Center - npc.Center).SafeNormalize(Vector2.Zero) * ZacurrentDirector.BallFlyAccel;
                }
            }
            else
            {
                npc.velocity *= middleDamp;
            }

            ctx.DeclareDirect();
        }
    }

    /// <summary>
    /// 电流吐息·小（普通形态单招）：左右各来一发的短吐息。<br/>
    /// Fly —— 沿一条弧线（最高 200 px）绕到玩家侧翼，进入 750 px 就张嘴铺预警尘与落点指示粒子。<br/>
    /// Breath —— 准备 26~35 帧（难度越高越短）后吐出，吐息期瞄准速率只有 0.005 rad/f，基本是"吐出去就定了"。<br/>
    /// 吐完把 <see cref="ZacurrentDragonContext.Recorder2"/> 取反，换到另一侧再来一轮，两轮后收招。<br/>
    /// 旧 <c>ZacurrentDragon.ElectricBreathSmall</c>（AI.ElectricBreathSmall.cs:13-110）。
    /// </summary>
    internal static class ZacurrentElectricBreathSmallMove
    {
        private enum Beat
        {
            /// <summary>第一轮就位（旧 SonState 0）</summary>
            Fly1 = 0,
            /// <summary>第一轮吐息（旧 1）</summary>
            Breath1 = 1,
            /// <summary>第二轮就位（旧 2）</summary>
            Fly2 = 2,
            /// <summary>第二轮吐息（旧 3）</summary>
            Breath2 = 3,
        }

        /// <summary>吐息前的准备时长（难度越高越短 = 预告越窄）。沿用旧值 AI.ElectricBreathSmall.cs:47</summary>
        private static int BreathSmallReadyFrames() => Helper.ScaleValueForDiffMode(35, 33, 29, 26);

        /// <summary>小吐息伤害。沿用旧值 AI.ElectricBreathSmall.cs:82</summary>
        private static int BreathSmallDamage() => Helper.GetProjDamage(110, 130, 150);

        /// <summary>返回 true 表示整招结束。</summary>
        public static bool Run(ZacurrentDragonContext ctx)
        {
            Beat beat = (Beat)(int)ctx.SonState;
            if (beat is Beat.Breath1 or Beat.Breath2)
            {
                return UpdateBreath(ctx);
            }

            // 弧线就位：高度按 sin(sqrt(t)) 走，起手绕高、临近压平
            float arcY = -MathF.Sin(MathF.Sqrt(ctx.Timer / (60 * 6)) * MathHelper.Pi) * 200f;
            return ZacurrentBreathShared.FlyToSide(ctx, (60 * 6), arcY);
        }

        private static bool UpdateBreath(ZacurrentDragonContext ctx)
        {
            ZacurrentDragon boss = ctx.Boss;
            NPC npc = ctx.Npc;

            boss.SetRotationNormally();
            ctx.Recorder = ctx.Recorder.AngleTowards((ctx.Target.Center - npc.Center).ToRotation(), 0.005f);
            ZacurrentBreathShared.CruiseWhileBreathing(ctx, 0.9f);

            int readyTime = BreathSmallReadyFrames();
            ctx.Timer++;

            if (ctx.Timer == 1)
            {
                if (!VaultUtils.isServer)
                {
                    Helper.PlayPitched(CoraliteSoundID.TeslaTurret_Electric_NPCHit53, npc.Center);
                }

                return false;
            }

            if (ctx.Timer < readyTime)
            {
                ZacurrentBreathShared.MouthDust(ctx);
                boss.FlyingFrame();

                if (!VaultUtils.isServer && ctx.Timer % 5 == 0)
                {
                    PurpleThunderParticle.Spawn(boss.GetMousePos,
                        (ctx.Recorder + Main.rand.NextFloat(-ZacurrentDirector.BreathSparkSpread, ZacurrentDirector.BreathSparkSpread)).ToRotationVector2()
                            * Main.rand.NextFloat(12f, 18f),
                        9, 15,
                        9, 20f,
                        Main.rand.NextFromList(ZacurrentDragon.ZacurrentPurple, ZacurrentDragon.ZacurrentPink));
                }

                return false;
            }

            if (ctx.Timer == readyTime)
            {
                Fire(ctx);
                return false;
            }

            if (ctx.Timer < 30 + readyTime + 15)
            {
                npc.velocity *= 0.95f;
                ctx.DeclareDirect();
                boss.FlyingFrame();
                return false;
            }

            boss.currentSurrounding = false;
            boss.OpenMouse = false;

            // 换一侧再来一轮，两轮打完收招
            ctx.Recorder2 = -ctx.Recorder2;
            if (ctx.SonState > (int)Beat.Fly2)
            {
                return true;
            }

            ctx.Timer = 0;
            ctx.SonState++;
            ctx.NetUpdate();
            return false;
        }

        private static void Fire(ZacurrentDragonContext ctx)
        {
            ZacurrentDragon boss = ctx.Boss;
            NPC npc = ctx.Npc;

            boss.currentSurrounding = true;
            Vector2 dir = ctx.Recorder.ToRotationVector2();

            if (!VaultUtils.isServer)
            {
                boss.ElectricSound();
                SoundEngine.PlaySound(CoraliteSoundID.BubbleShield_Electric_NPCHit43, npc.Center);

                PunchCameraModifier modifier = new PunchCameraModifier(npc.Center, dir,
                    20, 20f, 20, ZacurrentDirector.ShakeFalloffDistance);
                Main.instance.CameraModifiers.Add(modifier);
                ZacurrentDragon.SetBackgroundLight(0.25f, ZacurrentDirector.BallSkySeadeFrames, ZacurrentDirector.BallSkyExchange);
            }

            if (!VaultUtils.isClient)
            {
                Vector2 mouth = boss.GetMousePos();
                npc.NewProjectileDirectInAI<PurpleElectricBreath>(ZacurrentBreathShared.BreathEnd(ctx), mouth, BreathSmallDamage(), 0, npc.target
                    , 30, npc.whoAmI, 70);
            }

            npc.velocity = -dir * 8f;
            ctx.DeclareDirect();
        }

        /// <summary>进招初始值：先绕到玩家的背面那一侧。旧 AI.ElectricBreathSmall.cs:218-221</summary>
        public static void SetStartValue(ZacurrentDragonContext ctx)
            => ctx.Recorder2 = -MathF.Sign(ctx.Target.Center.X - ctx.Npc.Center.X);
    }

    /// <summary>小吐息单招。旧壳 ZacurrentDragon.States.cs:203-208</summary>
    [VaultState((int)ZacurrentDragon.AIStates.ElectricBreathSmall, typeof(ZacurrentDragonContext))]
    public sealed class ZacurrentElectricBreathSmallState : ZacurrentAttackState
    {
        public override ZacurrentDragon.AIStates StateIndex => ZacurrentDragon.AIStates.ElectricBreathSmall;

        protected override void OnStateEnter(ZacurrentDragonContext ctx) => ZacurrentElectricBreathSmallMove.SetStartValue(ctx);

        protected override bool RunAttack(ZacurrentDragonContext ctx) => ZacurrentElectricBreathSmallMove.Run(ctx);
    }
}
