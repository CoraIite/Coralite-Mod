using Coralite.Helpers;

namespace Coralite.Content.Bosses.VanillaReinforce.NightmarePlantera.Core
{
    /// <summary>
    /// 梦魇世纪花的调参中心
    /// </summary>
    internal static class NightmarePlanteraDirector
    {
        //==================== 全局 ====================

        /// <summary>天空效果的存活倒计时，每帧重置。沿用旧值 Phase.P2_Dream.cs:38</summary>
        public const int SkyTimeleft = 100;

        //==================== P1 入梦 ====================

        /// <summary>两档提速血线 15/16 与 13/16。沿用旧值 Phase.P1_Sleeping.cs:67,73</summary>
        public const float P1Tier1LifeRatio = 15f / 16f;
        public const float P1Tier2LifeRatio = 13f / 16f;

        /// <summary>沉眠之雾：蓄力 160 帧、收招 200 帧；蓄力圈半径 60 收到 10。沿用旧值 Phase.P1_Sleeping.cs:179-212</summary>
        public const int FogChargeFrames = 160;

        //==================== P3 公共 ====================

        public const int P3FadeDustCount = 16;
        /// <summary>咬击落点：以玩家为心的环形随机半径。沿用旧值 Phase3_Nightemare.cs:270,363</summary>
        public const float P3BiteTeleportMin = 450f;
        public const float P3BiteTeleportMax = 600f;

        //==================== 幻影撕咬 illusionBite ====================

        public const float P3BiteAi1 = 60f;

        //==================== 三重尖刺地狱 tripleSpikeHell ====================

        public const int TripleRollingFrames = 120;

        //==================== 三阶段补充（写状态时补齐的裸数字） ====================

        /// <summary>三阶段咬击类弹幕的统一伤害档位。整个三阶段十几处都是这一组数，集中到一处。沿用旧值 Phase3_Nightemare.cs:246 等</summary>
        public static int P3BiteDamage() => Helper.ScaleValueForDiffMode(30, 20, 15, 15);

        //==================== P2 公共 ====================

        /// <summary>咬击落点：以扑击对象为心的环形随机半径</summary>
        public const float P2BiteTeleportMin = 450f;
        public const float P2BiteTeleportMax = 600f;
        /// <summary>二阶段咬击类弹幕的统一伤害档位。整个二阶段十几处都是这一组数</summary>
        public static int P2BiteDamage() => Helper.ScaleValueForDiffMode(20, 10, 10, 10);

        //==================== 转圈咬 rollingThenBite / 下方闪光咬 belowSparkleThenBite ====================

        /// <summary>二阶段噩梦光 / 裂缝咬击的伤害档位。沿用旧值 :601,675</summary>
        public static int P2SparkleDamage() => Helper.ScaleValueForDiffMode(20, 10, 5, 5);

        //==================== 蝙蝠与乌鸦 batsAndCrows ====================

        /// <summary>落点爆一圈 7 只蝙蝠，速度 10、自转 0.015</summary>
        public const int P2BatsRingCount = 7;

    }
}
