using Coralite.Content.Bosses.ShadowBalls.Core;
using Coralite.Core.Systems.BossSystem;
using Coralite.Helpers;
using InnoVault.StateMachines;
using Terraria;

namespace Coralite.Content.Bosses.ShadowBalls.States
{
    [VaultState((int)SmallShadowBallStates.RollingLaser, typeof(SmallShadowBallContext))]
    public sealed class SmallShadowBallRollingLaserState : SmallShadowBallStateBase
    {
        private enum Beat
        {
            /// <summary>激光发射中</summary>
            Firing,
            /// <summary>激光发射中</summary>
            Firing2,
            Over,
        }

        public const int LaserTime = 35;

        public override SmallShadowBallStates StateIndex => SmallShadowBallStates.RollingLaser;

        /// <summary>一轮射击的时长</summary>
        public static int PerShotTime
            => LaserTime + ShadowBallDirector.RollingLaserChannelTime();

        /*
         * 使用E记录额外旋转速度
         */

        protected override void SharedUpdate(VaultStateMachine<SmallShadowBallContext> machine, SmallShadowBallContext ctx, ShadowBall owner)
        {
            ShellMove(ctx, this, owner, (Beat)BeatIndex == Beat.Firing2);

            switch ((Beat)BeatIndex)
            {
                case Beat.Firing:
                case Beat.Firing2:
                    int readyTime = PerShotTime * ctx.OrbitLayer;
                    if (readyTime == 0)
                        readyTime = 1;


                    int channelTime = ShadowBallDirector.RollingLaserChannelTime();

                    if (Timer <= readyTime)
                    {
                        LockRotTo(ctx, owner.NPC);
                        ctx.CommonLockDistance(Timer);
                        ctx.Hot[BossSlots.E] = Helper.Lerp(0, 600, Timer / (float)readyTime);
                        if (Timer == readyTime)
                            SpawnChannelLine(ctx);
                        break;
                    }
                    else if (Timer <= readyTime + channelTime / 2)
                    {
                        LockRotToNormal(ctx, owner.NPC);
                        ctx.Ball.LockDistance = Helper.Lerp(ctx.Ball.LockDistance, 20, 0.15f);

                        ctx.Hot[BossSlots.E] = Helper.Lerp(600, 0, (Timer - readyTime) / (float)(ShadowBallDirector.RollingLaserChannelTime() / 2));
                    }
                    else if (Timer < readyTime + channelTime)
                    {
                        LockRotToNormal(ctx, owner.NPC);
                        ctx.Ball.LockDistance = Helper.Lerp(ctx.Ball.LockDistance, 60, 0.2f);
                    }
                    else if (Timer < readyTime + PerShotTime)
                    {
                        LockRotToNormal(ctx, owner.NPC);
                        ctx.Ball.LockDistance = Helper.Lerp(60, 40, (Timer - readyTime - channelTime) / (float)LaserTime);
                    }
                    else if (Timer > readyTime + PerShotTime + (ShadowBallRollingLaserState.HowmanyLayers(owner) - 1 - ctx.OrbitLayer) * PerShotTime)
                    {
                        ctx.Hot[BossSlots.E] = 0;
                        SwitchBeat(ctx, ((Beat)BeatIndex == Beat.Firing) ? (int)Beat.Firing2 : (int)Beat.Over);
                    }
                    else
                        LockRotTo(ctx, owner.NPC);

                    break;
                default:
                case Beat.Over:
                    break;
            }
        }

        /// <summary>
        /// 锁扣转向大球法线方向
        /// </summary>
        /// <param name="ctx"></param>
        public void LockRotToNormal(SmallShadowBallContext ctx,NPC bigBallNpc)
            => ctx.Ball.lockRotation = ctx.Ball.lockRotation.AngleLerp((ctx.Npc.Center - bigBallNpc.Center).ToRotation() + MathHelper.PiOver2, 0.15f);

        public void LockRotTo(SmallShadowBallContext ctx, NPC bigBallNpc)
            => ctx.Ball.lockRotation = ctx.Ball.lockRotation.AngleLerp((ctx.Npc.Center - bigBallNpc.Center).ToRotation(), 0.1f);

        protected override IVaultState<SmallShadowBallContext> AuthorityUpdate(VaultStateMachine<SmallShadowBallContext> machine, SmallShadowBallContext ctx, ShadowBall owner)
        {
            switch ((Beat)BeatIndex)
            {
                case Beat.Firing:
                case Beat.Firing2:
                    int readyTime = PerShotTime * ctx.OrbitLayer;

                    if (Timer == 0)
                        return null;

                    if (Timer == readyTime + ShadowBallDirector.RollingLaserChannelTime())
                    {
                        Player target = Main.player[Main.npc[(int)ctx.OwnerIndex].target];

                        ctx.Npc.NewProjectileDirectInAI_Server<SmallLaser>(ctx.Npc.Center, Vector2.Zero, SmallLaserDamage(), 0, ai0: ctx.Npc.whoAmI, ai1: LaserTime,ai2: (target.Center - ctx.Npc.Center).Length());
                        ctx.NetUpdate();
                    }
                    return null;
                default:
                case Beat.Over:
                    ctx.Ball.SetReady();
                    return EndAttack();
            }
        }

        /// <summary>
        /// 层内环绕
        /// </summary>
        private static void ShellMove(SmallShadowBallContext ctx, SmallShadowBallStateBase state, ShadowBall owner,bool isSecondShoot)
        {
            int layer = ctx.OrbitLayer;
            int index = (int)ctx.OrbitIndex;
            int perLayer = ctx.OrbitLayerCount;

            if (perLayer < 1)
                return;

            //每层旋转速度
            float baseRot = (owner.LockTimer + ctx.Hot[BossSlots.E]) * (0.004f +  (layer * 0.001f)) * (layer % 2 == 0 ? 1 : -1);

            Vector2 targetPos = owner.NPC.Center + ctx.Ball.Rotate3D(index / (float)perLayer, 110 + (layer * 20), baseRot, 0f, 0f, owner.LockLerpPercent);

            float f = isSecondShoot ? 0.8f : (0.1f + 0.7f * Helper.Clamp(state.Timer / 120f, 0, 1));

            ctx.Npc.Center = Vector2.SmoothStep(ctx.Npc.Center, targetPos, f);
            ctx.Npc.rotation = ctx.Npc.rotation.AngleLerp((ctx.Npc.Center - owner.NPC.Center).ToRotation(), f);
        }

        /// <summary>蓄力预警线</summary>
        private static void SpawnChannelLine(SmallShadowBallContext ctx)
        {
            int time = ShadowBallDirector.RollingLaserChannelTime();
            ctx.Ball.SpawnAimLine(SmallShadowBallDirector.AimLineLength, time * 2 / 3, time / 3);
        }
    }
}
