using Coralite.Content.Bosses.ShadowBalls.Core;
using Coralite.Core.Systems.BossStateSystem;
using Coralite.Helpers;
using InnoVault.StateMachines;
using System;
using Terraria;

namespace Coralite.Content.Bosses.ShadowBalls.States
{
    [VaultState((int)SmallShadowBallStates.LunarEclipse, typeof(SmallShadowBallContext))]
    public sealed class SmallShadowBallLunarEclipse : SmallShadowBallStateBase
    {
        private enum Beat
        {
            /// <summary>被吸到本体身前蓄力</summary>
            WaitAndMove,
            /// <summary>射出去，沿途留月相。/summary>
            ShootEclipse,
            /// <summary>减速</summary>
            SlowDown,
            /// <summary>结束</summary>
            Over,
        }

        public override SmallShadowBallStates StateIndex => SmallShadowBallStates.LunarEclipse;

        protected override void SharedUpdate(VaultStateMachine<SmallShadowBallContext> machine, SmallShadowBallContext ctx, ShadowBall owner)
        {
            const float minShootSpeed = 25f * 2 / 3 + 4;
            const float maxShootSpeed = 60f * 2 / 3 + 4;

            switch ((Beat)BeatIndex)
            {
                default:
                case Beat.WaitAndMove:
                    {
                        const float moveTime = 20;
                        const int waitTime = 40;

                        //移动到发射位置
                        float lerpAmount = MathHelper.Min(Timer / moveTime, 1f);
                        Vector2 targetCenter = owner.NPC.Center
                            + (owner.NPC.rotation.ToRotationVector2() * 90f);
                        ctx.Npc.Center = Vector2.Lerp(ctx.Npc.Center, targetCenter, lerpAmount);
                        ctx.Ball.lockRotation = ctx.Ball.lockRotation.AngleLerp((ctx.Npc.Center-owner.NPC.Center).ToRotation(),0.1f);
                        ctx.LockDistanceLerpTo(20, 0.2f);

                        ctx.Ball.zDepth = Helper.Lerp(ctx.Ball.zDepth, 1, 0.1f);

                        if (Timer >= waitTime)
                        {
                            ctx.Recorder1 = owner.NPC.rotation;
                            ctx.Npc.velocity = ctx.Recorder1.ToRotationVector2() * minShootSpeed;
                            SwitchBeat(ctx, (int)Beat.ShootEclipse);
                            ShadowBall.LunarShootSound(ctx.Npc.Center);
                        }
                    }
                    break;
                case Beat.ShootEclipse:
                    const int SpawnTime = 3;
                    const int SpawnCount = 9;
                    const int ShootTime = SpawnCount * SpawnTime;

                    float p = MathHelper.Clamp(Timer / (float)ShootTime, 0, 1);
                    float speed = MathHelper.Lerp(minShootSpeed, maxShootSpeed,
                        MathHelper.Clamp(MathF.Sin(p * MathHelper.Pi), 0, 1));

                    //速度渐变
                    ctx.Npc.velocity = ctx.Recorder1.ToRotationVector2() * speed;

                    if (Timer > 0
                        && Timer <= SpawnCount * SpawnTime
                        && Timer % SpawnTime == 0)
                    {
                        // 第3~27帧依次生成月相0~8
                        int eclipseType = (Timer / SpawnTime) - 1;
                        ctx.Npc.NewProjectileDirectInAI_Server<EclipseMoon>(ctx.Npc.Center, ctx.Npc.velocity,
                            Helper.GetProjDamage(50, 60, 80), 0, owner.NPC.target, ai0: eclipseType, ai2: (speed-4) * 3 / 2);
                    }

                    ctx.Ball.LockDistance = 20 + 40 * Helper.SinEase(Timer / (float)(SpawnCount * SpawnTime));


                    if (Timer >= SpawnCount * SpawnTime)
                    {
                        SwitchBeat(ctx, (int)Beat.SlowDown);
                    }

                    break;
                case Beat.SlowDown:
                    ctx.Ball.lockRotation += 0.4f*Helper.SinEase(Timer / 40f);
                    ctx.CommonLockDistance(Timer);
                    ctx.Npc.velocity *= 0.9f;
                    if (Timer >= 40)
                    {
                        SwitchBeat(ctx, (int)Beat.Over);
                    }

                    break;
                case Beat.Over:
                    break;
            }
        }

        protected override IVaultState<SmallShadowBallContext> AuthorityUpdate(VaultStateMachine<SmallShadowBallContext> machine, SmallShadowBallContext ctx, ShadowBall owner)
        {
            if ((Beat)BeatIndex == Beat.Over)
                return EndAttack();
            return null;
        }
    }
}
