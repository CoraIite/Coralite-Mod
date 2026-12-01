using Coralite.Helpers;

namespace Coralite.Content.Bosses.VanillaReinforce.SlimeEmperor.Core
{
    /// <summary>
    /// 史莱姆皇帝战斗调参中心：集中管理复用的常量与难度档位。<br/>
    /// 本轮是结构迁移，战斗设计不变：每条常量注明来源，查不到设计理由的一律写“沿用旧值 &lt;旧文件&gt;:&lt;行&gt;”（迁移前的行号）。
    /// 招式集合与循环表的设计口径见同目录上级的 <c>SlimeEmperor_AI_Description.md</c>。
    /// </summary>
    internal static class SlimeEmperorDirector
    {
        //==================== 通用：形变与超时 ====================

        /// <summary>缩进王冠四拍的形变目标（泰山压顶 / 王冠冲击 / 移位分裂共用同一段前摇）。沿用旧值 AI.BodySlam.cs:23-49</summary>
        public static readonly Vector2[] CrownShrinkTargets =
        [
            new Vector2(1.1f, 0.7f),
            new Vector2(0.6f, 0.8f),
            new Vector2(0.7f, 0.5f),
            new Vector2(0.4f, 0.6f),
        ];
        /// <summary>四拍的完成阈值，依次看 Y / X / Y / X 小于该值。沿用旧值 AI.BodySlam.cs:23-49</summary>
        public static readonly float[] CrownShrinkDone = [0.75f, 0.65f, 0.55f, 0.45f];
        /// <summary>四拍的判据取哪个轴（true 看 Y）。</summary>
        public static readonly bool[] CrownShrinkDoneByY = [true, false, true, false];

        //==================== 通用跳跃机（Jump）====================

        public const int JumpProbeStep = 16;
        public const float JumpScaleLerp = 0.15f;

        //==================== 小跳步 MiniJump / 大跳 BigJump ====================

        public const float BallScatterSpeedMin = 2f;
        public const float BallScatterSpeedMax = 5f;

        //==================== 王冠冲击 CrownStrike ====================

        public const float CrownStrikeDustScatter = 80f;

        //==================== 尖刺凝胶球 SpikeGelBall ====================

        /// <summary>落地后压扁 (1.2, 0.9) 插值 0.2，X &gt; 1.15 时射出。沿用旧值 AI.SpikeGelBall.cs:17</summary>
        public const float SpikeFlatX = 1.2f;
        public const float SpikeFlatY = 0.9f;
        public const float SpikeScaleLerp = 0.2f;
        public const float SpikeFlatDone = 1.15f;
        /// <summary>回弹 (0.8, 1.25)，Y &gt; 1.2 转复原；复原 (1, 1) 到 |X − 1| &lt; 0.05。沿用旧值 AI.SpikeGelBall.cs:37-40</summary>
        public const float SpikeStretchX = 0.8f;
        public const float SpikeStretchY = 1.25f;
        public const float SpikeStretchDone = 1.2f;

        //==================== 瞬移（泰山压顶 / 移位分裂共用）====================

        /// <summary>蓄 60 帧（挑战 SpeedBonus2_1 为 30）后瞬移。沿用旧值 AI.BodySlam.cs:60-62，AI.TransportSplit.cs:59</summary>
        public const int TeleportReadyFrames = 60;

        //==================== 通用表现 / 脱战 / 死亡 ====================

        /// <summary>凝胶尘的统一配色与 alpha。沿用旧值 AI.Split.cs:61-62</summary>
        public static readonly Color GelDustColor = new(78, 136, 255, 80);
        public const int GelDustAlpha = 150;

    }
}
