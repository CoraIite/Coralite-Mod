using Coralite.Content.Bosses.ShadowBalls.Core;
using Coralite.Helpers;
using InnoVault.StateMachines;
using System;
using Terraria;

namespace Coralite.Content.Bosses.ShadowBalls.States
{
    /// <summary>
    /// 引力（小球侧）：始终绕本体排成圆环缓慢旋转，点名后前摇并向外发射一次激光，打完留在环上
    /// </summary>
    [VaultState((int)SmallShadowBallStates.Gravity, typeof(SmallShadowBallContext))]
    public sealed class SmallShadowBallGravityState : SmallShadowBallStateBase
    {
        private enum Beat
        {
            /// <summary>等待本体点名</summary>
            Wait = 0,
            /// <summary>前摇，然后持续发射激光</summary>
            Attack = 1,
            /// <summary>已经发射过，只环绕，不再参与点名</summary>
            Over = 2,
        }

        private const float OrbitSpeed = 0.005f;

        public override SmallShadowBallStates StateIndex => SmallShadowBallStates.Gravity;
         
        /// <summary>本体只能在服务器端把尚未发射的小球从等待拍点名到攻击拍。</summary>
        public void ServerSetBeat(SmallShadowBallContext ctx, int beat)
        {
            if (VaultUtils.isClient || BeatIndex != (int)Beat.Wait || beat != (int)Beat.Attack)
                return;

            SwitchBeat(ctx, beat);
        }

        protected override void SharedUpdate(VaultStateMachine<SmallShadowBallContext> machine, SmallShadowBallContext ctx, ShadowBall owner)
        {
            int count = Math.Max(1, ctx.Ball.totalBalls);

            float radius = 180;
            if ((Beat)BeatIndex == Beat.Attack)
            {
                radius = 180 - 50 * Helper.X2Ease(Timer / (ctx.LaserChannelTime() + 30));
                ctx.Ball.LockDistance = Helper.Lerp(ctx.Ball.LockDistance, 50, 0.2f);
            }
            else if ((Beat)BeatIndex == Beat.Over)
            {
                radius = 180 - 50;
                ctx.Ball.LockDistance = Helper.Lerp(ctx.Ball.LockDistance, 20, 0.2f);
            }

            Vector2 targetPos = owner.NPC.Center + ctx.Ball.Rotate3D(ctx.Ball.selfIndex / (float)count,
                radius, owner.LockTimer * OrbitSpeed, 0f, 0f, owner.LockLerpPercent);

            ctx.Npc.velocity = Vector2.Zero;
            ctx.Npc.Center = Vector2.SmoothStep(ctx.Npc.Center, targetPos, 0.2f);
            ctx.Npc.rotation = ctx.Npc.rotation.AngleLerp((ctx.Npc.Center - owner.NPC.Center).ToRotation(), 0.2f);

            ctx.Ball.lockRotation = ctx.Ball.lockRotation.AngleLerp(ctx.Npc.rotation + MathHelper.PiOver2, 0.1f);

            ctx.Ball.zDepth = Helper.Lerp(ctx.Ball.zDepth, 0,0.1f);


            if ((Beat)BeatIndex != Beat.Attack || Main.dedServ)
                return;

            int channelFrames = ctx.LaserChannelTime();
            if (ctx.Recorder1==0 && Timer <= channelFrames)
            {
                ctx.Recorder1 = 1;
                int remainingFrames = channelFrames - Timer + 1;
                int spawnFrames = Math.Min(channelFrames / 3, remainingFrames);
                ctx.Ball.SpawnAimLine(SmallShadowBallDirector.AimLineLength,
                    spawnFrames, remainingFrames - spawnFrames);
            }
        }

        protected override IVaultState<SmallShadowBallContext> AuthorityUpdate( VaultStateMachine<SmallShadowBallContext> machine, SmallShadowBallContext ctx, ShadowBall owner)
        {
            if ((Beat)BeatIndex != Beat.Attack)
            {
                return null;
            }

            int channelFrames = ctx.LaserChannelTime();
            if (ctx.Recorder2 == 0 && Timer > channelFrames)
            {
                ctx.Recorder2 = 1;
                Player target = Main.player[Main.npc[(int)ctx.OwnerIndex]. target];

                ctx.Npc.NewProjectileDirectInAI_Server<SmallLaser>(ctx.Npc.Center, Vector2.Zero, SmallLaserDamage(), 0,ai0: ctx.Npc.whoAmI, ai1: 30,ai2:(target.Center-ctx.Npc.Center).Length());
                ctx.NetUpdate();
            }

            if (Timer > channelFrames + 30)
            {
                SwitchBeat(ctx, (int)Beat.Over);
            }

            return null;
        }
    }
}
