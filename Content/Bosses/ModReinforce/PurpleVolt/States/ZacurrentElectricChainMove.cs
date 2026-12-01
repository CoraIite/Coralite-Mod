using Coralite.Content.Bosses.ModReinforce.PurpleVolt.Core;
using Coralite.Content.Particles;
using Coralite.Core;
using Coralite.Helpers;
using System;
using Terraria;
using Terraria.Audio;

namespace Coralite.Content.Bosses.ModReinforce.PurpleVolt.States
{
    /// <summary>
    /// 闪电链（连段件，不作单招出现）：<br/>
    /// Retreat —— 扇一轮翅膀同时向后拉开距离，翅膀走完一圈即出手，退位本身就是预告。<br/>
    /// Roll —— 瞄玩家外侧 500 px（不直冲玩家）以 50 px/f 切进场，随后沿玩家周围 600 px 绕 1.5 圈，
    /// 每 3 帧在身后留一段电链，后留的链寿命更长，绕完一圈时整张网同时还在场上。<br/>
    /// Recover —— 按距离带把身位调回中距（太近继续退、太远追上来），20 帧后收招。<br/>
    /// 旧 <c>ZacurrentDragon.ElectricChain</c>（AI.ElectricChain.cs:13-132）。
    /// </summary>
    internal static class ZacurrentElectricChainMove
    {
        private enum Beat
        {
            /// <summary>扇翅膀 + 拉开距离（旧 SonState 0）</summary>
            Retreat = 0,
            /// <summary>切入 + 绕飞布链（旧 SonState 1）</summary>
            Roll = 1,
            /// <summary>后摇归位（旧 SonState 2）</summary>
            Recover = 2,
        }

        /// <summary>链球伤害。沿用旧值 AI.ElectricChain.cs:58</summary>
        private static int ChainDamage() => Helper.GetProjDamage(200, 250, 300);

        /// <summary>返回 true 表示整招结束。<paramref name="chainTime"/> 为每段电链的基础寿命。</summary>
        public static bool Run(ZacurrentDragonContext ctx, int chainTime)
        {
            switch ((Beat)(int)ctx.SonState)
            {
                case Beat.Roll:
                    UpdateRoll(ctx, chainTime);
                    return false;
                case Beat.Recover:
                    return UpdateRecover(ctx);
                default:
                    UpdateRetreat(ctx, chainTime);
                    return false;
            }
        }

        private static void UpdateRetreat(ZacurrentDragonContext ctx, int chainTime)
        {
            ZacurrentDragon boss = ctx.Boss;
            NPC npc = ctx.Npc;

            if (ctx.Timer == 0)
            {
                npc.frame.Y = 1;
                ctx.Timer = 1;
            }

            boss.SetSpriteDirectionFoTarget();
            boss.SetRotationNormally(ZacurrentDirector.ChargeRotRate);

            if (npc.velocity.Length() < 8f)
            {
                npc.velocity += (npc.Center - ctx.Target.Center).SafeNormalize(Vector2.Zero) * ZacurrentDirector.ChainRetreatAccel;
            }

            ctx.DeclareDirect();

            if (++npc.frameCounter <= ZacurrentDirector.WingFrameTime)
            {
                return;
            }

            npc.frameCounter = 0;
            npc.frame.Y++;
            if (npc.frame.Y <= ZacurrentDirector.WingFrameMax)
            {
                return;
            }

            // 翅膀扇完 = 出手：锁死绕飞起始角，斜切进场
            ctx.SonState = (int)Beat.Roll;
            ctx.Timer = 0;
            ctx.Recorder2 = (npc.Center - ctx.Target.Center).ToRotation() + MathHelper.PiOver4;
            boss.ResetAllOldCaches();
            boss.canDrawShadows = true;
            boss.shadowScale = 1.2f;
            boss.IsDashing = true;

            Vector2 dir = (ctx.Target.Center + (ctx.Recorder2.ToRotationVector2() * 500f) - npc.Center).SafeNormalize(Vector2.Zero);
            npc.velocity = dir * 50f;
            npc.rotation = npc.velocity.ToRotation();
            npc.direction = npc.spriteDirection = Math.Sign(npc.velocity.X);
            ctx.NetUpdate();

            if (!VaultUtils.isServer)
            {
                Helper.PlayPitched("Electric/ElectricShoot", 0.4f, 0, npc.Center);
                SoundEngine.PlaySound(CoraliteSoundID.NoUse_ElectricMagic_Item122, npc.Center);
                ZacurrentDragon.SetBackgroundLight(0.4f, 25, 8);
                WindCircle.Spawn(npc.Center, -dir * 2f, dir.ToRotation(), ZacurrentDragon.ZacurrentPurple,
                    0.6f, 3f, ZacurrentDirector.ChainWindStretch);
            }

            int first = npc.NewProjectileInAI_Server<ElectricChain>(npc.Center, Vector2.Zero, ChainDamage(), 0, npc.target, -1, chainTime);
            if (!VaultUtils.isClient)
            {
                ctx.Recorder = first;
            }
        }

        private static void UpdateRoll(ZacurrentDragonContext ctx, int chainTime)
        {
            ZacurrentDragon boss = ctx.Boss;
            NPC npc = ctx.Npc;

            boss.UpdateAllOldCaches();

            float factor = ctx.Timer / 60;
            float currentRot = ctx.Recorder2 + (factor * MathHelper.TwoPi * 1.5f);
            Vector2 center = ctx.Target.Center + (currentRot.ToRotationVector2() * 600f);
            Vector2 dir = center - npc.Center;

            float speed = npc.velocity.Length();
            float aimSpeed = Math.Clamp(dir.Length() / 300f, 0, 1) * 100f;
            npc.velocity = npc.velocity.ToRotation().AngleTowards(dir.ToRotation(), 0.35f).ToRotationVector2()
                * Helper.Lerp(speed, aimSpeed, 0.85f);
            npc.rotation = npc.velocity.ToRotation();
            ctx.DeclareDirect();

            ctx.Timer++;
            if (ctx.Timer % 3 == 0)
            {
                // 后留的链活得更久，绕完一圈时整张网同时在场
                float life = chainTime + (ctx.Timer / 3 * 30);
                int next = npc.NewProjectileInAI_Server<ElectricChain>(npc.Center, Vector2.Zero, ChainDamage(), 0, npc.target, ctx.Recorder, life);
                if (!VaultUtils.isClient)
                {
                    ctx.Recorder = next;
                }
            }

            if (ctx.Timer <= 60)
            {
                return;
            }

            ctx.SonState = (int)Beat.Recover;
            ctx.Timer = 0;
            boss.IsDashing = false;
            boss.canDrawShadows = false;
            npc.velocity *= 0.2f;
            ctx.NetUpdate();
        }

        private static bool UpdateRecover(ZacurrentDragonContext ctx)
        {
            ZacurrentDragon boss = ctx.Boss;
            NPC npc = ctx.Npc;

            boss.FlyingFrame();
            boss.SetSpriteDirectionFoTarget();
            boss.TurnToNoRot();

            float distance = npc.Center.Distance(ctx.Target.Center);
            if (distance < 400f)
            {
                if (npc.velocity.Length() < 8f)
                {
                    npc.velocity += (npc.Center - ctx.Target.Center).SafeNormalize(Vector2.Zero) * ZacurrentDirector.ChainRetreatAccel;
                }
            }
            else if (distance > 900f)
            {
                if (npc.velocity.Length() < 12f)
                {
                    npc.velocity += (ctx.Target.Center - npc.Center).SafeNormalize(Vector2.Zero) * ZacurrentDirector.ChainRetreatAccel;
                }
            }
            else
            {
                npc.velocity *= 0.95f;
            }

            ctx.DeclareDirect();

            ctx.Timer++;
            return ctx.Timer > 20;
        }
    }
}
