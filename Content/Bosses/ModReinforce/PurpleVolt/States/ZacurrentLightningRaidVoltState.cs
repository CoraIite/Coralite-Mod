using Coralite.Content.Bosses.ModReinforce.PurpleVolt.Core;
using Coralite.Core;
using Coralite.Helpers;
using InnoVault.StateMachines;
using System;
using Terraria;
using Terraria.Audio;

namespace Coralite.Content.Bosses.ModReinforce.PurpleVolt.States
{
    /// <summary>
    /// 闪电突袭（紫伏形态单招）：与普通版同骨架，但短冲 7 帧 / 60 px/f、大冲 55 px/f 且带 Z 字折返，
    /// 蓄力期还多一层残影膨胀。两处关键差异：大冲是在<b>蓄力段结束的那一帧</b>就发动（起手更突然），
    /// 冲程中除了追踪还会在 4/20、7/20、13/20、16/20 四个折点各拐一次——这是紫伏形态"读不准落点"的来源。<br/>
    /// 旧 <c>ZacurrentDragon.LightningRaidVolt</c>（AI.LightningRaidVolt.cs:19-257）。
    /// </summary>
    internal static class ZacurrentLightningRaidVoltMove
    {
        /// <summary>大冲伤害（紫伏版更高）。沿用旧值 AI.LightningRaidVolt.cs:139</summary>
        private static int RaidVoltBigDashDamage() => Helper.GetProjDamage(150, 175, 200);

        /// <summary>返回 true 表示整招结束。</summary>
        public static bool Run(ZacurrentDragonContext ctx)
        {
            switch ((ZacurrentRaidBeat)(int)ctx.SonState)
            {
                case ZacurrentRaidBeat.SmallDash:
                    UpdateSmallDash(ctx);
                    return false;
                case ZacurrentRaidBeat.ReadyBigDash:
                    UpdateReady(ctx);
                    return false;
                case ZacurrentRaidBeat.BigDash:
                    return UpdateBigDash(ctx);
                default:
                    return true;
            }
        }

        private static void UpdateSmallDash(ZacurrentDragonContext ctx)
        {
            // 短冲单次时长 / 速度 / 残影弹幕 ai2 / 修正角速度。沿用旧值 AI.LightningRaidVolt.cs:21,32,39,61
            const int RaidVoltSmallDashFrames = 7;

            ZacurrentDragon boss = ctx.Boss;
            NPC npc = ctx.Npc;

            if (ctx.Timer == 0)
            {
                npc.NewProjectileInAI_Server<RedDash>(npc.Center, Vector2.Zero, ZacurrentDirector.SmallDashDamage(), 0
                    , npc.target, RaidVoltSmallDashFrames - 1, npc.whoAmI, 6);

                boss.ElectricSound();
                float targetRot = (ctx.Target.Center - npc.Center).ToRotation();
                if (Vector2.Distance(npc.Center, ctx.Target.Center) < 700f)
                {
                    targetRot += ctx.AttackRandSign() * ctx.AttackRandFloat(0.7f, 1.2f);
                }

                npc.velocity = targetRot.ToRotationVector2() * 60;
                npc.rotation = npc.velocity.ToRotation();
                npc.direction = npc.spriteDirection = Math.Sign(npc.velocity.X);
                boss.IsDashing = true;
            }
            else if (ctx.Timer > RaidVoltSmallDashFrames / 4
                && ctx.Timer < RaidVoltSmallDashFrames)
            {
                float distance = npc.Center.Distance(ctx.Target.Center);
                if (distance < 500f)
                {
                    float factor = 1 - Math.Clamp(distance / 600f, 0.01f, 1);
                    float targetDir = (ctx.Target.Center - npc.Center).ToRotation() + MathHelper.Pi;
                    float velocityDir = npc.velocity.ToRotation().AngleTowards(targetDir, 0.35f * factor);
                    npc.velocity = velocityDir.ToRotationVector2() * 60;
                    npc.rotation = velocityDir;
                }
            }

            ctx.DeclareDirect();
            boss.UpdateAllOldCaches();

            ctx.Timer++;
            if (ctx.Timer <= RaidVoltSmallDashFrames)
            {
                return;
            }

            ctx.Timer = 0;
            ctx.Recorder--;
            if (ctx.Recorder < 1)
            {
                ctx.SonState = (int)ZacurrentRaidBeat.ReadyBigDash;
                ctx.NetUpdate();
            }

            npc.velocity *= 0;
            npc.frameCounter = 0;
            npc.frame.Y = ZacurrentDirector.WingFrameMax;
            boss.IsDashing = false;
        }

        private static void UpdateReady(ZacurrentDragonContext ctx)
        {
            ZacurrentDragon boss = ctx.Boss;
            NPC npc = ctx.Npc;

            npc.QuickSetDirection();
            boss.SetRotationNormally(ZacurrentDirector.ChargeRotRate);
            ZacurrentRaidShared.HoldRunway(ctx);
            boss.UpdateAllOldCaches();

            if (++npc.frameCounter > 6)
            {
                npc.frameCounter = 0;
                npc.frame.Y--;
            }

            if (!VaultUtils.isServer)
            {
                if (ctx.Timer < ZacurrentDirector.RaidReadyFrames / 2)
                {
                    Vector2 pos = npc.Center + Main.rand.NextVector2Circular(npc.width / 2, npc.width / 2);
                    pos += ctx.Timer / (ZacurrentDirector.RaidReadyFrames / 2) * (ctx.Target.Center - npc.Center).SafeNormalize(Vector2.Zero) * 1000f;
                    ZacurrentDragon.RedElectricParticle(pos);
                }

                if (Main.rand.NextBool())
                {
                    float radius = Helper.Lerp(80f, 250f, ctx.Timer / ZacurrentDirector.RaidReadyFrames);
                    ZacurrentDragon.RedElectricParticle(npc.Center + Main.rand.NextVector2CircularEdge(radius, radius));
                }
            }

            boss.shadowScale = Helper.Lerp(1, 2.5f, ctx.Timer / ZacurrentDirector.RaidReadyFrames);
            boss.shadowAlpha = Helper.Lerp(1, 0, ctx.Timer / ZacurrentDirector.RaidReadyFrames);

            ctx.Timer++;
            if (ctx.Timer <= ZacurrentDirector.RaidReadyFrames && npc.frame.Y >= 1)
            {
                return;
            }

            // 紫伏版在蓄力段结束的这一帧直接发动大冲
            ctx.SonState = (int)ZacurrentRaidBeat.BigDash;
            ctx.Timer = 0;
            boss.IsDashing = true;

            npc.NewProjectileInAI_Server<RedDash>(npc.Center, Vector2.Zero, RaidVoltBigDashDamage(), 0
                , npc.target, ZacurrentDirector.RaidVoltBigDashFrames, npc.whoAmI, 14);

            if (!VaultUtils.isServer)
            {
                SoundEngine.PlaySound(CoraliteSoundID.NoUse_ElectricMagic_Item122, npc.Center);
            }

            Vector2 dir = (ctx.Target.Center - npc.Center).SafeNormalize(Vector2.Zero);
            npc.velocity = dir * 55f;
            npc.rotation = npc.velocity.ToRotation();
            npc.direction = npc.spriteDirection = Math.Sign(npc.velocity.X);
            boss.shadowScale = 1.1f;
            boss.shadowAlpha = 1;
            ctx.DeclareDirect();
            ctx.NetUpdate();
            ZacurrentRaidShared.DashLaunchEffects(ctx, dir, ZacurrentDirector.RaidVoltBigDashFrames);
        }

        private static bool UpdateBigDash(ZacurrentDragonContext ctx)
        {
            ZacurrentDragon boss = ctx.Boss;
            NPC npc = ctx.Npc;

            boss.UpdateAllOldCaches();

            if (ctx.Timer > ZacurrentDirector.RaidVoltBigDashFrames * 0.4f
                && ctx.Timer < ZacurrentDirector.RaidVoltBigDashFrames * 0.8f)
            {
                float factor = Math.Clamp(npc.Center.Distance(ctx.Target.Center) / 1000f, 0.01f, 1);
                float targetDir = (ctx.Target.Center - npc.Center).ToRotation();
                float velocityDir = npc.velocity.ToRotation().AngleTowards(targetDir, 0.1f * factor);
                npc.velocity = velocityDir.ToRotationVector2() * 55f;
                npc.rotation = velocityDir;
                ctx.DeclareDirect();
            }

            if (ctx.Timer < ZacurrentDirector.RaidVoltBigDashFrames)
            {
                ZacurrentZMove.Apply(ctx, ZacurrentDirector.RaidVoltBigDashFrames);
                npc.rotation = npc.velocity.ToRotation();
                ctx.DeclareDirect();
            }
            else if (ctx.Timer == ZacurrentDirector.RaidVoltBigDashFrames)
            {
                ZacurrentRaidShared.SettleAfterDash(ctx);
            }
            else
            {
                ZacurrentRaidShared.BrakeAfterDash(ctx);
            }

            ctx.Timer++;

            int delay = ctx.Recorder2 > 0 ? 5 : ZacurrentDirector.RaidRestFrames();
            if (ctx.Timer <= ZacurrentDirector.RaidVoltBigDashFrames + delay)
            {
                return false;
            }

            ctx.Timer = 0;
            ctx.Recorder2--;
            if (ctx.Recorder2 < 1)
            {
                return true;
            }

            ctx.Recorder = 2;
            if (Vector2.Distance(npc.Center, ctx.Target.Center) > ZacurrentDirector.SmallDashExtraDistance1)
            {
                ctx.Recorder++;
            }

            ctx.SonState = (int)ZacurrentRaidBeat.SmallDash;
            ctx.NetUpdate();
            return false;
        }
    }

    /// <summary>
    /// Z 字折返：在冲程的四个固定折点把速度各拐一次，左右左右地划过去。
    /// 拍点是确定性的（只看 Timer 与冲程长度），两端各算即可。旧 AI.VoltBreak.cs:136-158
    /// </summary>
    internal static class ZacurrentZMove
    {
        public static void Apply(ZacurrentDragonContext ctx, int dashFrames)
        {
            // 折返冲刺（Z 字）的偏角与四个折点（占冲程的 4/20、7/20、13/20、16/20）。沿用旧值 AI.VoltBreak.cs:138-158
            const float ZMoveAngle = 0.3f;
            const int ZMoveDenominator = 20;

            NPC npc = ctx.Npc;

            if (ctx.Timer == dashFrames * 4 / ZMoveDenominator)
            {
                npc.velocity = npc.velocity.RotatedBy(ZMoveAngle);
            }

            if (ctx.Timer == dashFrames * 7 / ZMoveDenominator)
            {
                npc.velocity = npc.velocity.RotatedBy(-ZMoveAngle * 2);
            }

            if (ctx.Timer == dashFrames * 13 / ZMoveDenominator)
            {
                npc.velocity = npc.velocity.RotatedBy(ZMoveAngle * 2);
            }

            if (ctx.Timer == dashFrames * 16 / ZMoveDenominator)
            {
                npc.velocity = npc.velocity.RotatedBy(-ZMoveAngle);
            }
        }
    }

    /// <summary>紫伏闪电突袭单招。旧壳 ZacurrentDragon.States.cs:182-187</summary>
    [VaultState((int)ZacurrentDragon.AIStates.LightningRaidVolt, typeof(ZacurrentDragonContext))]
    public sealed class ZacurrentLightningRaidVoltState : ZacurrentAttackState
    {
        public override ZacurrentDragon.AIStates StateIndex => ZacurrentDragon.AIStates.LightningRaidVolt;

        protected override void OnStateEnter(ZacurrentDragonContext ctx) => ZacurrentLightningRaidNormalMove.SetStartValue(ctx);

        protected override bool RunAttack(ZacurrentDragonContext ctx) => ZacurrentLightningRaidVoltMove.Run(ctx);
    }
}
