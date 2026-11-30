using Coralite.Helpers;

namespace Coralite.Content.Bosses.ShadowBalls.Core
{
    /// <summary>
    /// 影子球（本体）的共用参数与非状态参数；仅由状态中单个方法使用的常量就近定义在该方法内。<br/>
    /// </summary>
    internal static class ShadowBallDirector
    {
        #region 全局 / 主控

        /// <summary>脱战下沉加速度。沿用旧值 ShadowBall.cs:360。</summary>
        public const float DespawnGravity = 0.25f;

        /// <summary>脱战请求离场的帧数。沿用旧值 ShadowBall.cs:359。</summary>
        public const int DespawnEncourageFrames = 10;

        /// <summary>自发光颜色（紫）。沿用旧值 ShadowBall.cs:365。</summary>
        public static readonly Vector3 SelfLight = new Vector3(1f, 0.5f, 1.8f);

        #endregion

        /// <summary>旋转激光的蓄力时长</summary>
        public static int RollingLaserChannelTime()
            => Helper.ScaleValueForDiffMode(90, 90, 80, 70);
    }
}
