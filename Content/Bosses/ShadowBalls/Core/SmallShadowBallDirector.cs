using Coralite.Helpers;

namespace Coralite.Content.Bosses.ShadowBalls.Core
{
    /// <summary>
    /// 一些常量
    /// </summary>
    internal static class SmallShadowBallDirector
    {
        #region 全局
        /// <summary>预警线的长度（40 格）</summary>
        public const float AimLineLength = 16 * 40;

        #endregion

        /// <summary>小球激光伤害</summary>
        public static int SpikeLaserDamage() => Helper.ScaleValueForDiffMode(30, 50, 40, 40);
    }
}
