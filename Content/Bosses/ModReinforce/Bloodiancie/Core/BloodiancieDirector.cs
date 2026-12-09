using Coralite.Helpers;

namespace Coralite.Content.Bosses.ModReinforce.Bloodiancie.Core
{
    /// <summary>
    /// 赤血玉灵战斗调参中心：集中管理复用的常量与阶段档位。<br/>
    /// 本轮是结构迁移，战斗设计不变：每条常量注明来源，查不到设计理由的一律写“沿用旧值 AI.cs:行号”（迁移前的行号）。
    /// 弹药机制与循环表的口径与赤玉灵同源，见 <c>Content/Bosses/Rediancie/Rediancie_AI_Description.md</c>。
    /// </summary>
    internal static class BloodiancieDirector
    {
        //==================== 运动 / 朝向（宿主 ApplyDeclaredMovement 消费）====================

        public const float ChaseDeadZoneDamp = 0.96f;

        //==================== 弹药环绕几何（Followers，双端同算）====================

        /// <summary>透视投影深度与逐弹药上下起伏。沿用旧值 AI.cs:1167-1169</summary>
        public const float ProjectionDepth = 1000f;
        /// <summary>待机环位置插值 0.6、朝向插值 0.2、缩放 0.9 − z×0.2。沿用旧值 AI.cs:1030,1170-1173</summary>
        public const float IdleLerp = 0.6f;

        public const float SummonRadiusGrow = 30f;

        //==================== 赤色脉冲 pulse ====================

        /// <summary>蓄力 100 帧（前 60 帧插值爬坡），之后每 45 帧一发直到 255 帧，275 帧收招。沿用旧值 AI.cs:218-259</summary>
        public const int PulseChargeFrames = 100;

        //==================== 赤色爆冲 dash ====================

        /// <summary>起手期 45 帧只转身不移动，朝向按 Timer/45 插值指向玩家。沿用旧值 AI.cs:421-429</summary>
        public const int DashAimFrames = 45;

        //==================== 赤玉激光 magicShoot ====================

        /// <summary>蓄力 60 帧（环插值爬坡），140 帧后收环（插值 0.1），每 15 帧一发，155 帧收招。沿用旧值 AI.cs:706-737</summary>
        public const int MagicChargeFrames = 60;

    }
}
