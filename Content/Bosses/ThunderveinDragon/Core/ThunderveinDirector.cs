using Coralite.Helpers;
using Terraria;

namespace Coralite.Content.Bosses.ThunderveinDragon.Core
{
    /// <summary>
    /// 荒雷龙战斗调参中心
    /// </summary>
    internal static class ThunderveinDirector
    {
        //==================== 运动 / 朝向（宿主 ApplyDeclaredMovement 消费）====================

        /// <summary>落雷追击：保持 400～600 px 的横向带宽，X 18/0.35/0.6，Y 阈值 70、15/0.25/0.6，向上飞 0.4/15/0.93。沿用旧值 AI.FallingThunder.cs:32-49</summary>
        public static readonly ThunderveinChaseProfile FallingChase = new(400f, 600f, 18f, 0.35f, 0.6f, 70f, 15f, 0.25f, 0.6f, true, 0.4f, 15f, 0.93f, false);
        
        /// <summary>闪电突袭追击：带宽 350～550 px，其余同落雷。沿用旧值 AI.LightningRaid.cs:30-48</summary>
        public static readonly ThunderveinChaseProfile RaidChase = new(350f, 550f, 18f, 0.35f, 0.6f, 70f, 15f, 0.25f, 0.6f, true, 0.4f, 15f, 0.93f, false);
        /// <summary>吐息追击（目标点玩家头顶 300）：X 超 400 才前进 18/0.3/0.6，Y 70、15/0.25/0.6，向上飞 0.75/20/0.9。沿用旧值 AI.LightningBreath.cs:34-50</summary>
        public static readonly ThunderveinChaseProfile BreathChase = new(0f, 400f, 18f, 0.3f, 0.6f, 70f, 15f, 0.25f, 0.6f, true, 0.75f, 20f, 0.9f, false);
        /// <summary>电磁炮追击：同吐息但向上飞 0.55/20/0.9。沿用旧值 AI.ElectromagneticCannon.cs:33-49</summary>
        public static readonly ThunderveinChaseProfile CannonChase = new(0f, 400f, 18f, 0.3f, 0.6f, 70f, 15f, 0.25f, 0.6f, true, 0.55f, 20f, 0.9f, false);
        /// <summary>冥雷追击：带宽 200～600 px，X 18/0.3/0.6，向上飞 0.55/20/0.9。沿用旧值 AI.StygianThunder.cs:43-61</summary>
        public static readonly ThunderveinChaseProfile StygianChase = new(200f, 600f, 18f, 0.3f, 0.6f, 70f, 15f, 0.25f, 0.6f, true, 0.55f, 20f, 0.9f, false);
        /// <summary>近身贴脸（放电）：X 超 50 才动 6/0.15/0.4，Y 70、4/0.15/0.3，向上飞 0.35/15/0.9。沿用旧值 AI.Discharging.cs:31-47</summary>
        public static readonly ThunderveinChaseProfile CloseChase = new(0f, 50f, 6f, 0.15f, 0.4f, 70f, 4f, 0.15f, 0.3f, true, 0.35f, 15f, 0.9f, false);
        /// <summary>近身贴脸（电球 / 引力雷球）：同放电，飞行帧张嘴。沿用旧值 AI.LightningBall.cs:38-54</summary>
        public static readonly ThunderveinChaseProfile CloseChaseOpenMouth = new(0f, 50f, 6f, 0.15f, 0.4f, 70f, 4f, 0.15f, 0.3f, true, 0.35f, 15f, 0.9f, true);
        /// <summary>十字雷蓄力：X 超 150 才动 8/0.2/0.4，Y 阈值 100，张嘴。沿用旧值 AI.CrossLightingBall.cs:38-54</summary>
        public static readonly ThunderveinChaseProfile CrossChase = new(0f, 150f, 8f, 0.2f, 0.4f, 100f, 4f, 0.15f, 0.3f, true, 0.35f, 15f, 0.9f, true);
        /// <summary>冲刺放电蓄力段：X 超 50 才动 4/0.15/0.4，Y 70、4/0.15/0.3，无向上飞分支；飞行帧由该拍自管。沿用旧值 AI.DashDischarging.cs:92-118</summary>
        public static readonly ThunderveinChaseProfile DashDischargeCharge = new(0f, 50f, 4f, 0.15f, 0.4f, 70f, 4f, 0.15f, 0.3f, false, 0f, 0f, 1f, false, false);

        //==================== 短冲 SmallDash（AI.SmallDash.cs）====================

        /// <summary>冲刺类残影放大 1.15</summary>
        public const float DashShadowScale = 1.15f;

        //==================== 闪电突袭 LightningRaid（AI.LightningRaid.cs）====================

        public const int RaidBigDashFrames = 25;

        //==================== 闪电吐息 / 电磁炮吐息 LightningBreath（AI.LightningBreath.cs）====================

        /// <summary>后摇 25 帧（吐息 / 放电 / 电磁炮 / 冲刺放电 / 十字雷共用）</summary>
        public const int RecoverFrames = 25;

        //==================== 落雷 FallingThunder（AI.FallingThunder.cs）====================

        public const int FallingSmashFrames = 12;

        //==================== 放电 Discharging（AI.Discharging.cs）====================

        /// <summary>放电爆发 35 帧；蓄力 40 帧且翅膀帧回 0 才挥翅。沿用旧值 AI.Discharging.cs:15,25,57</summary>
        public const int DischargeBurstFrames = 35;
        /// <summary>挥翅：速度 0.96 衰减，翅膀帧到 4 后 10 帧出手。沿用旧值 AI.Discharging.cs:66,80</summary>
        public const float SwingDamp = 0.96f;
        public const int SwingFrames = 10;

        //==================== 电磁炮 ElectromagneticCannon（AI.ElectromagneticCannon.cs；仅由引力雷球接招进入）====================

        /// <summary>电磁炮持续 100 帧；追击最长 240 帧；瞄准锁向 10 帧、翅膀到位后 35 帧出手。沿用旧值 AI.ElectromagneticCannon.cs:13,22,93,118</summary>
        public const int CannonBurstFrames = 100;

    }
}
