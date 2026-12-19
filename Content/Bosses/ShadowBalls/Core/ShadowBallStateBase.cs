using Coralite.Content.Bosses.ShadowBalls.States;
using Coralite.Core.Systems.BossStateSystem;
using Coralite.Helpers;
using InnoVault.StateMachines;
using System;
using Terraria;

namespace Coralite.Content.Bosses.ShadowBalls.Core
{
    /// <summary>
    /// 影子球本体的顶层状态索引，写入 <c>npc.ai[0]</c> 同步<br/><br/>
    /// </summary>
    public enum ShadowBallStates
    {
        OnSpawnAnim = 0,
        OnKillAnmi,
        /// <summary>"你给陆大有~"</summary>
        EscapeAnmi,
        /// <summary>切换阶段动画</summary>
        P1ToP2Exchange,
        /// <summary>连接段</summary>
        Hub,

        //--------------- 一阶段 ---------------

        /// <summary> 一阶段招式：召唤小影子球 </summary>
        SummonSmallShdowBall,
        ///// <summary> 一阶段招式：影之公转 </summary>
        //Revolution,
        /// <summary> 一阶段招式：星轨 </summary>
        Starline,
        /// <summary> 一阶段招式：流星雨（其实是星轨的变种招式） </summary>
        MeteorShower,
        /// <summary> 一阶段招式：月食 </summary>
        LunarEclipse,
        /// <summary> 一阶段招式：影刺 </summary>
        ShadowSpike,
        ///// <summary> 一阶段特殊招式：黑暗窥视 </summary>
        //DarkSeek,
        /// <summary> 一阶段招式：三层小球环绕后旋转激光 </summary>
        RollingLaser,
        /// <summary> 一阶段招式：红移 </summary>
        RedShift,
        /// <summary> 一阶段招式：蓝移 </summary>
        BlueShift,
        /// <summary>一阶段招式：引力</summary>
        Gravity,
        /// <summary>一阶段招式：伽玛射线暴</summary>
        GammaRayBurst,
        /// <summary>一阶段眩晕</summary>
        P1Dizziness,
        /// <summary>一阶段调试</summary>
        P1Test,

        //--------------- 二阶段 ---------------

        /// <summary>二阶段招式：水银爆发</summary>
        MercuryBurst,
        /// <summary>二阶段招式：不稳定喷发</summary>
        UnstableEruption,
        /// <summary>二阶段招式：多方向喷发</summary>
        MultiEruption,
        /// <summary>二阶段招式：日冕喷发</summary>
        CoronaRing,
        /// <summary>二阶段招式：星环</summary>
        StarCircles,
        /// <summary>二阶段招式：天堂陨落</summary>
        HeavenFalling,
        /// <summary>二阶段招式：水银破碎</summary>
        MercuryBroken,
        /// <summary>二阶段招式：移动</summary>
        P2Movement,
        /// <summary>二阶段调试</summary>
        P2Test
    }

    /// <summary>
    /// 影子球本体状态基类。<br/>
    /// <c>SharedUpdate</c>：两端同跑——写运动 / 朝向 / 表现声明，推进确定性子拍。<br/>
    /// <see cref="AuthorityUpdate"/>：仅权威端——弹幕与小球生成、掷骰、编排子球换态，返回下一状态；本类把超时兜底垫在它前面。<br/>
    /// 收招一律 <see cref="EndAttack"/>，出招一律经 <see cref="ShadowBallHubState.Commit"/><br/>
    /// </summary>
    public abstract class ShadowBallStateBase : CoraliteBossState<ShadowBallContext>
    {
        public abstract ShadowBallStates StateIndex { get; }

        public override int StateId => (int)StateIndex;

        /// <summary>
        /// 招式最大时间
        /// </summary>
        protected virtual int TimeoutFrames => 60*30;

        protected sealed override IVaultState<ShadowBallContext> ServerUpdate(VaultStateMachine<ShadowBallContext> machine, ShadowBallContext ctx)
        {
            if (Counter++ > TimeoutFrames)
            {
                ctx.Npc.velocity *= 0.6f;
                return EndAttack(ctx);
            }

            return AuthorityUpdate(machine, ctx);
        }

        /// <summary>仅权威端：弹幕 / 小球生成、掷骰、编排子球；返回下一状态或 null</summary>
        protected abstract IVaultState<ShadowBallContext> AuthorityUpdate(VaultStateMachine<ShadowBallContext> machine, ShadowBallContext ctx);

        #region 公共小件

        /// <summary>按 id 建状态；未注册返回 null</summary>
        protected static IVaultState<ShadowBallContext> Create(ShadowBallStates id)
            => VaultStateRegistry<ShadowBallContext>.Create((int)id);

        /// <summary>收招</summary>
        protected static IVaultState<ShadowBallContext> EndAttack(ShadowBallContext ctx)
            => ShadowBallHubState.EndAttack(ctx);

        #endregion
    }
}
