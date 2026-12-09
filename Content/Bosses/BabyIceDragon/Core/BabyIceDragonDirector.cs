using Coralite.Helpers;
using Terraria;

namespace Coralite.Content.Bosses.BabyIceDragon.Core
{
    /// <summary>
    /// 冰龙宝宝战斗调参中心：集中管理复用的常量与阶段档位。<br/>
    /// 本轮是结构迁移，战斗设计不变：每条常量注明来源，查不到设计理由的一律写“沿用旧值 &lt;文件&gt;:行号”（迁移前的行号）。
    /// 招式集合、循环与阶段阈值的设计口径见同目录 <c>BabyIceDragon_AI_Description.md</c>。<br/>
    /// 计时口径：旧招式体在体末 <c>Timer++</c>，换拍后新拍首帧读 1，与基座“OnUpdate 开头自增”一致，拍点数字原样搬运；
    /// 只有出场动画从旧 0 起算，状态里用 <c>Timer - 1</c> 对齐。
    /// </summary>
    internal static class BabyIceDragonDirector
    {
        //==================== 出生 / 脱战 / 目标 ====================

        /// <summary>出生帧图 Y = 3（合翅）。沿用旧值 BabyIceDragon.cs:296</summary>
        public const int SpawnFrameY = 3;

        /// <summary>
        /// hub 停留帧数。旧代码收招当帧即 <c>ResetStates</c> 切下一招、零间隔（招式间的喘息由 rest / dizzy 两个显式状态承担），
        /// 为不改节奏取 0：<see cref="States.BabyIceDragonHubState.EndAttack"/> 在 0 时直接经 Commit 返回下一招，不多占一帧。<br/>
        /// 用 <c>static readonly</c> 而非 <c>const</c>：为 0 的 const 会把 <c>EndAttack</c> 的喘息分支折成编译期死代码（CS0162），
        /// 把这个调参口焊死；这里保住它，改一个数就能让 hub 真正驻留。
        /// </summary>
        public static readonly int HubFrames = 0;

        /// <summary>
        /// 一阶段招池：4 冰吐息 / 2 龙车 / 4 下砸，用过即移除。沿用旧值 BabyIceDragon.cs:960-967
        /// </summary>
        public static readonly BabyIceDragonStateId[] Phase1Pool =
        {
            BabyIceDragonStateId.iceBreath, BabyIceDragonStateId.iceBreath, BabyIceDragonStateId.iceBreath, BabyIceDragonStateId.iceBreath,
            BabyIceDragonStateId.horizontalDash, BabyIceDragonStateId.horizontalDash,
            BabyIceDragonStateId.smashDown, BabyIceDragonStateId.smashDown, BabyIceDragonStateId.smashDown, BabyIceDragonStateId.smashDown,
        };

        /// <summary>二阶段大师招池：普通三招各 1，冰刺陷阱 2，龙车变种 2，冰雹 1，加两个大师专属招各 1。沿用旧值 BabyIceDragon.cs:969-981</summary>
        public static readonly BabyIceDragonStateId[] Phase2MasterPool =
        {
            BabyIceDragonStateId.iceBreath, BabyIceDragonStateId.horizontalDash, BabyIceDragonStateId.smashDown, BabyIceDragonStateId.blizzardRush,
            BabyIceDragonStateId.iceThornsTrap, BabyIceDragonStateId.iceThornsTrap,
            BabyIceDragonStateId.doubleDash, BabyIceDragonStateId.doubleDash,
            BabyIceDragonStateId.iceCloud, BabyIceDragonStateId.iciclesFall, BabyIceDragonStateId.iceTornado,
        };

        /// <summary>二阶段普通招池：2 冰吐息 / 1 龙车 / 2 下砸 / 2 冰刺陷阱 / 2 龙车变种 / 1 冰雹。沿用旧值 BabyIceDragon.cs:984-993</summary>
        public static readonly BabyIceDragonStateId[] Phase2NormalPool =
        {
            BabyIceDragonStateId.iceBreath, BabyIceDragonStateId.iceBreath,
            BabyIceDragonStateId.horizontalDash,
            BabyIceDragonStateId.smashDown, BabyIceDragonStateId.smashDown,
            BabyIceDragonStateId.iceThornsTrap, BabyIceDragonStateId.iceThornsTrap,
            BabyIceDragonStateId.doubleDash, BabyIceDragonStateId.doubleDash,
            BabyIceDragonStateId.iceCloud,
        };

        //==================== 运动 / 朝向 / 帧图（宿主 ApplyDeclaredMovement 消费）====================

        /// <summary>残影颜色 (43, 255, 198) × 0.5，逐层 × 0.75、缩放 × 0.98。沿用旧值 BabyIceDragon.cs:1058-1064</summary>
        public static readonly Color ShadowColor = new(43, 255, 198, 255);

        //==================== 死亡动画 onKillAnim ====================

        /// <summary>60 帧内以 1 px/f 上浮、辉光线性亮到满，撒风暴尘（散布 100）；之后爆散并真正死亡。沿用旧值 BabyIceDragon.cs:356-388</summary>
        public const int KillAnimRiseFrames = 60;

        //==================== 眩晕 dizzy / 休息 rest ====================

        /// <summary>眩晕 300 帧（俯冲撞墙、冰球被击破两处都是）。沿用旧值 AI.Dive.cs:77, NPC.IceCube.cs:156</summary>
        public const int DizzyFrames = 300;

        /// <summary>招式后摇：普通 30 帧、大师 10 帧。沿用旧值 AI.IceBreath.cs:107, AI.DoubleDash.cs:176</summary>
        public const int RestFrames = 30;
        public static int RestFramesAfterBreath() => Main.masterMode ? 10 : RestFrames;

        //==================== 冰吐息 iceBreath ====================

        public const float BreathHoverY = 200f;
        public const float BreathApproachDamp = 0.96f;
        public const float BreathFollowSpeed = 3f;
        public const float BreathFollowAccel = 0.14f;
        public const float BreathFollowTurn = 0.1f;
        public const int BreathFireStart = 30;
        public const float BreathAimSpread = 30f;
        public static int BreathDamage() => Helper.GetProjDamage(40, 65, 90);

        //==================== 冰晶龙卷风 iceTornado（大师专属）====================

        /// <summary>龙卷粒子三档配色，等概率取一档。沿用旧值 AI.IceTornado.cs:128-132</summary>
        public static readonly Color[] TornadoColors =
        {
            new(217, 248, 255, 200),
            new(120, 211, 231, 200),
            new(252, 255, 255, 200),
        };

    }
}
