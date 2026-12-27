using Coralite.Core.Systems.BossStateSystem;
using Coralite.Helpers;
using InnoVault.StateMachines;
using System;
using Terraria;

namespace Coralite.Content.Bosses.ShadowBalls.Core
{
    /// <summary>
    /// 小球状态
    /// </summary>
    public enum SmallShadowBallStates
    {
        OnSpawnAnim,
        /// <summary>死亡演出</summary>
        OnKillAnmi,
        /// <summary>待机环绕，同时是所有招式的收招出口。</summary>
        Idle,

        ///// <summary> 一阶段招式：影之公转 </summary>
        //Revolution,
        /// <summary> 群星王冠 </summary>
        StarsCrown,
        /// <summary> 一阶段招式：月食 </summary>
        LunarEclipse,
        /// <summary> 一阶段招式：影刺 </summary>
        ShadowSpike,
        /// <summary> 一阶段招式：旋转激光 </summary>
        RollingLaser,
        /// <summary>一阶段招式：引力</summary>
        Gravity,
        /// <summary>一阶段招式：伽玛射线暴</summary>
        GammaRayBurst,
    }

    public abstract class SmallShadowBallStateBase : VaultState<SmallShadowBallContext>
    {
        /// <summary>一次性演出拍的追帧宽限，口径与基座 <c>CoraliteBossState.CueCatchUpGrace</c> 一致。</summary>
        protected const int CueCatchUpGrace = 20;

        public abstract SmallShadowBallStates StateIndex { get; }

        public override int StateId => (int)StateIndex;

        /// <summary>招式内子拍号（随热槽 Beat 过线）。</summary>
        public int BeatIndex { get; set; }

        /// <summary>超时兜底帧数。</summary>
        protected virtual int TimeoutFrames => 60 * 15;

        public int SmallLaserDamage()
            => Helper.GetProjDamage(90, 100, 120);

        /// <summary>本状态跑起来需要主人；拿不到主人时本类直接空转（本体消失时 <c>CheckActive</c> 会收走这颗球）。</summary>
        public sealed override IVaultState<SmallShadowBallContext> OnUpdate(
            VaultStateMachine<SmallShadowBallContext> machine, SmallShadowBallContext ctx)
        {
            Timer++;

            if (!ctx.OwnerIndex.GetNPCOwner<ShadowBall>(out NPC ownerNpc) || ownerNpc.ModNPC is not ShadowBall owner)
            {
                return null;
            }

            SharedUpdate(machine, ctx, owner);

            if (VaultUtils.isClient)
            {
                return null;
            }

            // 超时兜底：小球永远不许死在一个招式里；收招回待机（D2）。
            if (Counter++ > TimeoutFrames)
            {
                return EndAttack();
            }

            return AuthorityUpdate(machine, ctx, owner);
        }

        /// <summary>双端执行：写位置 / 朝向 / 表现，推进确定性子拍。</summary>
        protected virtual void SharedUpdate(VaultStateMachine<SmallShadowBallContext> machine, SmallShadowBallContext ctx, ShadowBall owner) { }

        /// <summary>仅权威端：弹幕生成与转移；返回下一状态或 null。</summary>
        protected virtual IVaultState<SmallShadowBallContext> AuthorityUpdate(VaultStateMachine<SmallShadowBallContext> machine, SmallShadowBallContext ctx, ShadowBall owner)
            => null;

        public override void OnEnter(VaultStateMachine<SmallShadowBallContext> machine, SmallShadowBallContext ctx)
        {
            ctx.Recorder1 = 0;
            ctx.Recorder2 = 0;
            ctx.Recorder3 = 0;

            base.OnEnter(machine, ctx);
            BeatIndex = 0;

            // 客户端被 NetSync 被动换态时只清本地量：Timer / Counter / Beat 随后由收养路径从热槽恢复。
            if (VaultUtils.isClient)
            {
                return;
            }

            ctx.NetUpdate();
        }

        /// <summary>换拍：写拍号、Timer 清零、权威端标决策点。</summary>
        protected void SwitchBeat(SmallShadowBallContext ctx, int beat)
        {
            BeatIndex = beat;
            Timer = 0;
            ctx.NetUpdate();
        }

        /// <summary>权威端每包前把热字段写进热槽；子类先调 base 再写自用槽 A..H。</summary>
        public virtual void WriteHot(SmallShadowBallContext ctx)
        {
            ctx.Hot[BossSlots.Timer] = Timer;
            ctx.Hot[BossSlots.Counter] = Counter;
            ctx.Hot[BossSlots.Beat] = BeatIndex;
        }

        /// <summary>客户端收包 / 换态后收养热字段；子类先调 base 再读自用槽。</summary>
        public virtual void ReadHot(SmallShadowBallContext ctx)
        {
            Timer = AdoptTimer(Timer, ctx.Hot[BossSlots.Timer]);
            Counter = (int)ctx.Hot[BossSlots.Counter];
            BeatIndex = (int)ctx.Hot[BossSlots.Beat];
        }

        /// <summary>计时器收养带容差</summary>
        protected static int AdoptTimer(int local, float synced, int tolerance = CoraliteBossContext.TimerAdoptTolerance)
        {
            int server = (int)synced;
            return Math.Abs(server - local) > tolerance ? server : local;
        }

        protected static IVaultState<SmallShadowBallContext> Create(SmallShadowBallStates id)
            => VaultStateRegistry<SmallShadowBallContext>.Create((int)id);

        protected static IVaultState<SmallShadowBallContext> EndAttack()
            => Create(SmallShadowBallStates.Idle);
    }
}
