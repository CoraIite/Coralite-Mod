using Coralite.Helpers;

namespace Coralite.Content.Bosses.Rediancie.Core
{
    /// <summary>
    /// 赤玉灵战斗调参中心
    /// </summary>
    internal static class RediancieDirector
    {
        //==================== 弹药环绕几何（Followers，双端同算）====================

        /// <summary>透视投影深度与逐弹药上下起伏</summary>
        public const float ProjectionDepth = 1000f;
        /// <summary>待机环位置插值 0.6、朝向插值 0.2、缩放 0.9 − z×0.2</summary>
        public const float IdleLerp = 0.6f;

        public const float SummonRadiusGrow = 30f;

        //==================== 赤色脉冲 pulse ====================

        public const int PulseCycleFrames = 65;

        //==================== 蓄力大爆炸 accumulate ====================

        /// <summary>85 / 125 / 187 帧三次判定：比玩家高 20 px 以上时 1/2 概率改下砸</summary>
        public static readonly int[] AccumulateSlamCheckFrames = { 85, 125, 187 };

        //==================== 三连炸 explosion ====================

        /// <summary>125 / 187 帧、仅大师模式：比玩家高时 1/2 概率改下砸。沿用旧值 Rediancie.cs:728-735</summary>
        public static readonly int[] ExplosionSlamCheckFrames = { 125, 187 };

        //==================== 赤玉激光 magicShoot ====================

        /// <summary>蓄力 60 帧（环插值爬坡），140 帧后收环（插值 0.1），每 35 帧一发，155 帧收招</summary>
        public const int MagicChargeFrames = 60;

    }
}
