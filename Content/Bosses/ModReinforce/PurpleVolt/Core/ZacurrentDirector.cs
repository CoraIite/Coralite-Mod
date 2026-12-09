using Coralite.Helpers;

namespace Coralite.Content.Bosses.ModReinforce.PurpleVolt.Core
{
    /// <summary>
    /// 兹雷龙调参中心：集中管理复用的常量与难度参数。<br/>
    /// 每条注释写“为什么是这个数”；查不到原因的写“沿用旧值 &lt;文件&gt;:&lt;行&gt;”——本 boss 的招式节拍是作者手调的成品，
    /// 绝大多数常量属于后者，改动任何一条都会改变已上线的手感（D10）。
    /// </summary>
    internal static class ZacurrentDirector
    {
        //==================== 全局：脱战 / 兜底 / 通用表现 ====================

        /// <summary>
        /// hub 停留帧数。旧代码招式返回 true 的当帧就 <c>PickNextState</c> 立刻切下一招，没有间隙，
        /// 所以取 0：hub 只是提交口，不占帧，节奏不变。<br/>
        /// 用 <c>static readonly</c> 而不是 <c>const</c>：它是可调旋钮，写成 const 会让编译期把 0 折进去、
        /// 把 hub 里"停留一帧"的那条分支判成不可达代码（CS0162）。
        /// </summary>
        public static readonly int HubFrames = 0;

        /// <summary>震屏衰减距离，所有招式共用。沿用旧值 AI.Roar.cs:40</summary>
        public const float ShakeFalloffDistance = 1000f;
        /// <summary>电球音效音高。沿用旧值 AI.Roar.cs:30</summary>
        public const float ElectricOrbPitch = 0.4f;
        /// <summary>“向后扇一下翅膀”的每帧步进（帧图 0..7 走完即进入下一拍）。沿用旧值 AI.ElectricChain.cs:32</summary>
        public const int WingFrameTime = 5;
        /// <summary>飞行帧图的最后一帧下标（0..7 共 8 帧，第 8 帧是冲刺专用图）。沿用旧值 ZcurrentAI.cs:603</summary>
        public const int WingFrameMax = 7;
        /// <summary>蓄力期朝向插值速率（比常规 0.08 快，让蓄力姿态立刻对准玩家）。沿用旧值 AI.PointerBall.cs:23</summary>
        public const float ChargeRotRate = 0.2f;

        //==================== 短冲（身位调整；紫伏版更短更快） ====================

        /// <summary>冲刺伤害。沿用旧值 AI.SmallDash.cs:18</summary>
        public static int SmallDashDamage() => Helper.GetProjDamage(20, 30, 70);
        /// <summary>距离越远追加的短冲次数门槛。沿用旧值 AI.SmallDash.cs:74-77</summary>
        public const float SmallDashExtraDistance1 = 700f;

        //==================== 指针电球 / 追踪雷球（扇翅膀蓄力 → 三波环形撒球） ====================

        /// <summary>撒球间隔与波数：3 波、每 15 帧一波、每波 3 颗。沿用旧值 AI.PointerBall.cs:62,64,76</summary>
        public const int AimShootInterval = 15;
        public const int AimShootCount = 3;
        /// <summary>每颗球的角度抖动。沿用旧值 AI.PointerBall.cs:69</summary>
        public const float AimSpreadJitter = 0.2f;

        //==================== 闪电链（扇翅膀 → 斜切冲刺 → 绕玩家转圈布链 → 后摇） ====================

        public const float ChainRetreatAccel = 0.65f;

        //==================== 选招池 ====================

        // ==== 追加区（按招式分区，逐招落地时追加在此之后） ====

        #region 闪电链：起手风环

        /// <summary>起手风环的拉伸比（横向拉长 1.25）。沿用旧值 AI.ElectricChain.cs:56</summary>
        public static readonly Vector2 ChainWindStretch = new Vector2(1.25f, 1f);

        #endregion

        #region 引力电球（吐出一颗长时间牵引玩家的雷球）

        public const float GravitationDustScaleMin = 1f;
        public const float GravitationDustScaleMax = 1.5f;
        public const float GravitationRiseDamp = 0.9f;

        #endregion

        #region 闪电突袭 / 电伏击穿共用：蓄力后撤、大冲、折返

        /// <summary>蓄力后撤段长度与收翅步进（帧图从 7 倒着走回 0 = 把翅膀收起来蓄力）。沿用旧值 AI.LightningRaidNormal.cs:93,114</summary>
        public const int RaidReadyFrames = 6 * 9;
        /// <summary>每轮之间的休息（难度越高越短）；还有下一轮时只歇 5 帧。沿用旧值 AI.LightningRaidNormal.cs:206,209</summary>
        public static int RaidRestFrames() => Helper.ScaleValueForDiffMode(60, 40, 30, 15);

        #endregion


        #region 闪电突袭（紫伏形态：更短更快，大冲带 Z 字折返）

        /// <summary>大冲时长 / 速度 / 残影弹幕 ai2 / 追踪角速度。沿用旧值 AI.LightningRaidVolt.cs:22,24,141,176</summary>
        public const int RaidVoltBigDashFrames = 26;

        #endregion

        #region 电伏击穿（紫伏连段件：绕到侧面 → 横穿全场 + 沿途落雷）

        /// <summary>横冲时长 / 速度 / 残影弹幕 ai2。沿用旧值 AI.VoltBreak.cs:15-16,109</summary>
        public const int BreakDashFrames = 26;

        #endregion

        #region 电球 / Z 电球共用：嘴前汇聚尘、贴近追踪、距离带巡航

        public const float BallChaseDeadZoneY = 70f;
        public const float BallChaseDamp = 0.95f;
        public const int BallSwingFrameY = 4;
        public const float BallFlyAccel = 0.65f;
        public const int BallSkySeadeFrames = 25;
        public const int BallSkyExchange = 8;

        #endregion

        #region 电球（普通形态单招：贴近 → 连射小球 → 两轮组合弹幕）

        /// <summary>连射球伤害。沿用旧值 AI.ElectricBall.cs:100</summary>
        public static int ElectricBallShootDamage() => Helper.GetProjDamage(60, 80, 120);

        #endregion


        #region 落雷（连段收尾件：隐身升空 → 悬顶跟踪 → 砸下来）

        /// <summary>悬顶高度与砸落时长（700 px / 12 帧 ≈ 58 px/f）。沿用旧值 AI.FallingThunder.cs:17-18</summary>
        public const int FallingUpLength = 700;
        public const int FallingSmashFrames = 12;
        /// <summary>悬顶段总长与"停止跟踪"的时点（最后 45 帧锁死落点，这就是逃生窗）。沿用旧值 AI.FallingThunder.cs:104-105</summary>
        public const int FallingAimFrames = 200;

        #endregion

        #region 冲刺放电（远距离单招：贴上去 → 原地充电 → 五向放电）

        /// <summary>放电持续时长。沿用旧值 AI.DashDischarging.cs:16</summary>
        public const int DischargeBurstFrames = 60;
        /// <summary>放电的路数（五向等分）与出膛几何：臂根 300 px、射线再向外 600 px。沿用旧值 AI.DashDischarging.cs:188-193</summary>
        public const int DischargeArmCount = 5;

        #endregion

        #region 电流吐息共用：侧翼就位飞行、嘴部预警尘

        /// <summary>就位点在玩家左 / 右 400 px（<see cref="ZacurrentDragonContext.Recorder2"/> 决定哪一侧）。沿用旧值 AI.ElectricBreathSmall.cs:119</summary>
        public const float BreathSideOffset = 400f;

        #endregion

        #region 电流吐息（小：两轮左右交替的短吐息）

        public const float BreathSparkSpread = 0.4f;

        #endregion


        #region 电磁炮（连段件：绕半圈就位 → 锁定 → 一道 2.5 秒的定向长射线）

        /// <summary>射线持续时长。沿用旧值 AI.ElectromagneticCannon.cs:13</summary>
        public const int CannonBurstFrames = 150;
        public const float CannonDustJitter = 0.3f;
        public const float CannonDustSpeedMax = 6f;

        #endregion


    }
}
