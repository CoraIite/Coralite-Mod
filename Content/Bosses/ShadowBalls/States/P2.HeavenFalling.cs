using Coralite.Content.Bosses.ShadowBalls.Core;
using Coralite.Helpers;
using InnoVault.StateMachines;
using System;
using Terraria;

namespace Coralite.Content.Bosses.ShadowBalls.States
{
    [VaultState((int)ShadowBallStates.HeavenFalling, typeof(ShadowBallContext))]
    public class HeavenFalling : ShadowBallStateBase
    {
        public override ShadowBallStates StateIndex => ShadowBallStates.HeavenFalling;

        private enum Beat
        {
            Ready,
            SpawnCrown,
            SpawnStarCircle,
            Over,
        }

        public static int WarnTime
            => Helper.ScaleValueForDiffMode(40, 40, 50, 60);

        protected override void SharedUpdate(VaultStateMachine<ShadowBallContext> machine, ShadowBallContext ctx)
        {
            switch ((Beat)BeatIndex)
            {
                case Beat.Ready://准备
                    {
                        ctx.SetVelocitySlowDown(0.95f);

                        if (Timer > 5)
                        {
                            if (ctx.Recorder2.GetProjectileOwner<MercuryBurst>(out Projectile burst))
                            {
                                Vector2 dir = (burst.rotation + MathHelper.Pi).ToRotationVector2();
                                ctx.Npc.velocity = dir * ctx.Recorder3_P2Only;
                            }
                            SwitchBeat(ctx, (int)Beat.SpawnCrown);
                        }
                    }
                    break;
                case Beat.SpawnCrown:
                    ctx.CoreOffsetRadius = Helper.Lerp(ctx.CoreOffsetRadius, 5, 0.1f);
                    ctx.Npc.rotation += Timer / 15f * 0.05f;
                    ctx.CoreOffset_AngledTo_P2(0.25f);

                    if (Timer > 15)
                    {
                        SwitchBeat(ctx, (int)Beat.SpawnStarCircle);
                    }
                    break;
                case Beat.SpawnStarCircle:
                    {
                        ctx.CoreOffsetRadius = Helper.Lerp(ctx.CoreOffsetRadius, 2.5f + 2.5f * MathF.Cos(Timer * 0.08f), 0.2f);
                        ctx.Npc.rotation += 0.05f;
                        ctx.CoreOffset_AngledTo_P2(0.25f);

                        if (Timer % 20 == 0)
                        {
                            ShadowBall.StarlineSound(ctx.Npc.Center);
                        }

                        if (Timer > 20 * 3)
                        {
                            SwitchBeat(ctx, (int)Beat.Over);
                        }
                    }
                    break;
                case Beat.Over:
                    break;
                default:
                    break;
            }
        }

        protected override IVaultState<ShadowBallContext> AuthorityUpdate(VaultStateMachine<ShadowBallContext> machine, ShadowBallContext ctx)
        {
            switch ((Beat)BeatIndex)
            {
                case Beat.Ready://准备
                    break;
                case Beat.SpawnCrown:
                    if (Timer == 1)
                    {
                        ctx.Npc.NewProjectileDirectInAI_Server<StarCrownP2>(ctx.Npc.Center, Vector2.Zero, 0, 0, ai0: ctx.Npc.whoAmI, ai1: 30 + 5 * 10 + 80);
                    }
                    break;
                case Beat.SpawnStarCircle:
                    if (Timer % 20 == 0)
                    {
                        ctx.Npc.SimpleStrikeNPC((int)(ctx.Npc.lifeMax * 0.004f), 0, damageType: DamageClass.Generic);

                        int round = (int)(Timer / 20);

                        //生成很多束星光

                        Vector2 basePos = ctx.Npc.Center + new Vector2(0, -300 - round * 100);
                        Vector2 dir = (MathHelper.PiOver2 - MathF.Sign(ctx.Target.Center.X - ctx.Npc.Center.X) * (0.35f + 0.3f * round)).ToRotationVector2();

                        SpawnStarGuider(ctx, basePos, dir, 16 * (60 + round * 26), WarnTime);
                    }
                    break;
                case Beat.Over:
                    return EndAttack(ctx);//  ShadowBallHubState.CommitTest(ctx, ShadowBallStates.P2Test);
                default:
                    break;
            }

            return null;
        }


        /// <summary>
        /// 生成星辰指路人
        /// </summary>
        /// <param name="ctx"></param>
        /// <param name="center"></param>
        /// <param name="length"></param>
        public void SpawnStarGuider(ShadowBallContext ctx, Vector2 center, Vector2 dir, float length, int warnTime)
        {
            Projectile p = ctx.Npc.NewProjectileDirectInAI_Server<StarsGuider>(center, dir, 0, 0, ai0: 3, ai1: length, ai2: warnTime);

            ctx.Recorder2 = p.whoAmI;
        }
    }
}
