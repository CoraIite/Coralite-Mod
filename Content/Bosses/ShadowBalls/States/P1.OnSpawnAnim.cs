using Coralite.Content.Bosses.ShadowBalls.Core;
using Coralite.Content.Bosses.VanillaReinforce.EoC;
using Coralite.Content.Dusts;
using Coralite.Core;
using Coralite.Helpers;
using InnoVault.StateMachines;
using Terraria;
using Terraria.Graphics.CameraModifiers;

namespace Coralite.Content.Bosses.ShadowBalls.States
{
    [VaultState((int)ShadowBallStates.OnSpawnAnim, typeof(ShadowBallContext))]
    public sealed class ShadowBallOnSpawnAnimState : ShadowBallStateBase
    {
        private enum Beat
        {
            /// <summary>核心出现</summary>
            CoreAppear,
            /// <summary>球层出现</summary>
            RaiseShell,
            /// <summary>锁扣出现</summary>
            LockAppear,
            /// <summary>吼叫</summary>
            Roar,
            /// <summary>结束生成动画</summary>
            Over,
        }

        public override ShadowBallStates StateIndex => ShadowBallStates.OnSpawnAnim;

        protected override void SharedUpdate(VaultStateMachine<ShadowBallContext> machine, ShadowBallContext ctx)
        {
            ShadowBall boss = ctx.Boss;

            boss.LockDistancePercent = 1f;
            ctx.SetVelocitySlowDown(0.95f);

            switch ((Beat)BeatIndex)
            {
                default:
                case Beat.CoreAppear:

                    if (Timer == 2)//初始化随机的内啥，核心效果
                    {
                        ctx.CoreOffsetAngle = Main.rand.NextFloat(MathHelper.TwoPi);
                        ctx.CoreOffsetRadius = 40;
                    }

                    if (Timer < SpawnProj.SplitExpandTime)
                        break;
                    else if (Timer < SpawnProj.SplitExpandTime + SpawnProj.ShadowBallAppearTime)
                    {
                        float f = (float)(Timer - SpawnProj.SplitExpandTime) / SpawnProj.ShadowBallAppearTime;
                        f = Helper.HeavyEase(f);
                        boss.CoreScale = boss.CoreAlpha = boss.LightStrength = f;
                        ctx.CoreOffset_AngledTo(1);

                        //if (boss.CoreOffset.X is float.NaN)
                        //{
                        //    int a = 1;
                        //}
                        ctx.CoreOffsetAngle += 0.4f * (1 - Helper.X2Ease( f));
                        ctx.CoreOffsetRadius = Helper.Lerp(40, 0, f);
                        ctx.SetRotationLetItGo();
                        ctx.Npc.rotation += 0.4f * (1 - Helper.X2Ease(f));
                    }
                    else
                    {
                        ctx.CoreOffset_BackToCenter(1);

                        SwitchBeat(ctx, (int)Beat.RaiseShell);
                    }
                    break;
                case Beat.RaiseShell://球层逐渐出现
                    if (Timer < SpawnProj.ShadowProjSpawnTime)
                    {
                        boss.LayerAlpha = Timer / (float)SpawnProj.ShadowProjSpawnTime;

                        if (Timer > 60 && Timer % 2 == 0 && boss.ShellFrame > 0)
                            boss.ShellFrame--;//球层从啥也没有向满层渐变移动

                        ctx.SetRotationAdd(0.02f);
                    }
                    else
                    {
                        boss.LockDistancePercent = 2;
                        ctx.CoreOffsetAngle = Main.rand.NextFloat(MathHelper.TwoPi);
                        ctx.CoreOffsetRadius = Main.rand.Next(10, 40);

                        SwitchBeat(ctx, (int)Beat.LockAppear);
                    }

                    break;
                case Beat.LockAppear://锁环逐渐出现
                    if (Timer % 2 == 0 && boss.ShellFrame < 30)//暴露核心
                        boss.ShellFrame++;

                    //核心随机移动
                    if (Timer % 30 == 0)
                    {
                        ctx.CoreOffsetAngle += MathHelper.Pi + Main.rand.NextFloat(-0.9f, 0.9f);
                        ctx.CoreOffsetRadius = Main.rand.Next(10, 40);

                        float f = (Timer % 30) / 30f;
                        ctx.SetRotationAdd(0.3f * f);//随机动的时候增加旋转
                    }
                    ctx.CoreOffset_AngledTo(0.15f);


                    if (Timer < SpawnProj.LockAppearTime)  //锁头出现
                    {
                        int t = Timer - 2;
                        boss.LockLerpPercent = 1;
                        boss.LockDistancePercent = 3 - 2 * Helper.X2Ease((float)Timer / SpawnProj.LockAppearTime);
                        //Main.NewText(boss.LockDistancePercent);
                        if (boss.shadowLocks.IndexInRange(t))
                        {
                            boss.shadowLocks[t].Skip = false;

                            if (Timer % 4 == 0)
                            {
                                Helper.PlayPitched(CoraliteSoundID.DigStone_Tink, ctx.Npc.Center, volume: 0.2f, pitch: 0.1f);
                            }

                        }

                    }
                    else
                    {
                        SwitchBeat(ctx, (int)Beat.Roar);
                        boss.SwitchLockState(ShadowBall.LockStates.Normal,false);
                    }
                    break;
                case Beat.Roar:

                    if (Timer % 10 == 0)//核心移动更加剧烈
                    {
                        ctx.CoreOffsetAngle += MathHelper.Pi + Main.rand.NextFloat(-0.9f, 0.9f);
                        ctx.CoreOffsetRadius = Main.rand.Next(10, 40);

                        float f = (Timer % 12) / 12f;
                        ctx.SetRotationAdd(0.3f * f);//随机动的时候增加旋转
                    }
                    ctx.CoreOffset_AngledTo(0.25f);


                    if (Timer < (int)(SpawnProj.RoarTime * 0.25f))
                    {
                        boss.LockDistancePercent = 1 - 0.6f * Helper.X2Ease(Timer / (SpawnProj.RoarTime * 0.25f));
                    }
                    else if (Timer == (int)(SpawnProj.RoarTime * 0.25f))
                    {
                        ShadowBall.RoarSound(ctx.Npc.Center);

                        Main.instance.CameraModifiers.Add(new PunchCameraModifier(boss.NPC.Center, Main.rand.NextVector2Unit(), 5f, 10f, 60));
                    }
                    else
                    {
                        if (Timer < SpawnProj.RoarTime * 0.5f)//锁环先一下子扩大然后逐渐回到正常位置
                        {
                            boss.LockDistancePercent = 0.5f + 2f * Helper.SqrtEase((Timer - (SpawnProj.RoarTime * 0.25f)) / (SpawnProj.RoarTime * (0.5f - 0.25f)));
                        }
                        else
                        {
                            boss.LockDistancePercent = 2.5f - 1.5f * Helper.X2Ease((Timer - (SpawnProj.RoarTime * 0.5f)) /( SpawnProj.RoarTime * (1 - 0.5f)));
                        }
                        if (Timer < SpawnProj.RoarTime * 0.8f)
                        {
                            for (int i = 0; i < 3; i++)
                            {
                                Vector2 Vel = Vector2.One.RotateRandom(MathHelper.Pi) * Main.rand.NextFloat(60f);
                                if (Main.rand.NextBool(4))
                                    Vel *= 1.5f;
                                else if (Main.rand.NextBool(8))
                                    Vel *= 2f;
                                int dust = Dust.NewDust(boss.NPC.Center, 0, 0, ModContent.DustType<GlowDust_Line>(), 0, 0, 100, Coralite.ShadowPurple * 0.7f, 1.5f);
                                Main.dust[dust].position = boss.NPC.Center;
                                Main.dust[dust].velocity = Vel;
                                Main.dust[dust].noGravity = true;
                                Main.dust[dust].scale *= 1f;
                            }
                        }

                        if (Timer > SpawnProj.RoarTime)
                        {
                            boss.LockDistancePercent = 1f;
                            ctx.CoreOffset_BackToCenter(0.2f);

                            SwitchBeat(ctx, (int)Beat.Over);
                        }
                    }
                    break;
                case Beat.Over:
                    ctx.CoreOffset_BackToCenter(0.2f);

                    boss.UseBreath = true;
                    break;
            }
        }

        protected override IVaultState<ShadowBallContext> AuthorityUpdate(VaultStateMachine<ShadowBallContext> machine, ShadowBallContext ctx)
        {
            switch ((Beat)BeatIndex)
            {
                case Beat.CoreAppear:
                    if (Timer == 2)
                        ctx.Boss.NPC.NewProjectileDirectInAI<ShadowBall_NameLine>(ctx.Boss.NPC.Center, Vector2.Zero, 0, 0);

                    break;
                case Beat.RaiseShell:
                    break;
                case Beat.LockAppear:
                    break;
                case Beat.Roar:
                    if (Timer == (int)(SpawnProj.RoarTime * 0.25f)
                        || Timer == (int)(SpawnProj.RoarTime * 0.45f)
                        || Timer == (int)(SpawnProj.RoarTime * 0.65f))
                    {
                        ctx.Boss.NPC.NewProjectileDirectInAI<FightingRoar>(ctx.Boss.NPC.Center, Vector2.Zero, 0, 0,
                            ai0: Color.Gray.R, ai1: Color.Gray.G, ai2: Color.Gray.B);
                    }
                    break;
                case Beat.Over:
                    if (Timer > 1)
                        return ShadowBallHubState.CommitTest(ctx, ShadowBallStates.SummonSmallShdowBall);

                    break;
                default:
                    break;
            }

            return null;
        }
    }
}
