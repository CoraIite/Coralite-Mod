using Coralite.Content.Bosses.BabyIceDragon.Core;
using Coralite.Content.Particles;
using Coralite.Core;
using Coralite.Core.Systems.BossStateSystem;
using InnoVault.PRT;
using InnoVault.StateMachines;
using System;
using Terraria;
using Terraria.Audio;
using Terraria.ID;

namespace Coralite.Content.Bosses.BabyIceDragon.States
{
    /// <summary>
    /// 龙车变种（二阶段）：前半段和龙车一样横冲（越过判定收紧到 180 px），刹停后按目标方位二选一接后手——<br/>
    /// 目标落在水平 ±30° 内就再来一次短程锁向冲撞，否则改成强化吐息（吐息更密并每 15 帧掺一枚冰锥）。<br/>
    /// 接哪一手只取决于两端都能算的角度，所以换拍两端各自做；锁向角与冲程随自用热槽 A / B 过线，客户端不靠自己重算（C3）。旧 AI.DoubleDash.cs
    /// </summary>
    [VaultState((int)BabyIceDragonStateId.doubleDash, typeof(BabyIceDragonContext))]
    internal sealed class BabyIceDragonDoubleDashState : BabyIceDragonStateBase
    {
        public override BabyIceDragonStateId StateIndex => BabyIceDragonStateId.doubleDash;

        private enum Beat
        {
            /// <summary>对齐水平线。</summary>
            Approach,
            /// <summary>第一段横冲。</summary>
            Dash,
            /// <summary>硬刹并选后手。</summary>
            Brake,
            /// <summary>后手甲：强化吐息。</summary>
            Breath,
            /// <summary>后手乙：短程锁向冲撞。</summary>
            Charge,
        }

        /// <summary>锁定的冲撞方向（弧度），随热槽 A 过线。</summary>
        private float chargeAngle;
        /// <summary>锁定的冲程（px），随热槽 B 过线。</summary>
        private float chargeLength;

        /// <summary>刹车段帧数：旧代码 76~85 共 10 帧。</summary>
        private static int BrakeFrames => 85 - 75;

        public override void WriteHot(BabyIceDragonContext ctx)
        {
            base.WriteHot(ctx);
            ctx.Hot[BossSlots.A] = chargeAngle;
            ctx.Hot[BossSlots.B] = chargeLength;
        }

        public override void ReadHot(BabyIceDragonContext ctx)
        {
            base.ReadHot(ctx);
            chargeAngle = ctx.Hot[BossSlots.A];
            chargeLength = ctx.Hot[BossSlots.B];
        }

        protected override void SharedUpdate(VaultStateMachine<BabyIceDragonContext> machine, BabyIceDragonContext ctx)
        {
            switch ((Beat)BeatIndex)
            {
                case Beat.Dash:
                    BabyIceDragonHorizontalDashState.UpdateDashBody(ctx, Timer, false);
                    if (BabyIceDragonHorizontalDashState.DashShouldBrake(ctx, Timer, 180f))
                    {
                        ChangeBeat(ctx, (int)Beat.Brake);
                    }

                    break;
                case Beat.Brake:
                    UpdateBrake(ctx);
                    break;
                case Beat.Breath:
                    UpdateBreath(ctx);
                    break;
                case Beat.Charge:
                    UpdateCharge(ctx);
                    break;
                default:
                    if (BabyIceDragonHorizontalDashState.DashApproach(ctx))
                    {
                        ChangeBeat(ctx, (int)Beat.Dash);
                    }

                    break;
            }
        }

        protected override IVaultState<BabyIceDragonContext> AuthorityUpdate(VaultStateMachine<BabyIceDragonContext> machine, BabyIceDragonContext ctx)
        {
            switch ((Beat)BeatIndex)
            {
                case Beat.Breath:
                    if (Timer >= 61)
                    {
                        return EnterRest(ctx, BabyIceDragonDirector.RestFramesAfterBreath());
                    }

                    if (Timer >= BabyIceDragonDirector.BreathFireStart)
                    {
                        Fire(ctx);
                    }

                    break;
                case Beat.Charge:
                    if (Timer > 55)
                    {
                        return EndAttack(ctx);
                    }

                    break;
                case Beat.Dash:
                case Beat.Brake:
                    break;
                default:
                    if (Timer > 400)
                    {
                        return EndAttack(ctx);
                    }

                    break;
            }

            return null;
        }

        /// <summary>刹车并在 10 帧后按目标方位选后手。旧 AI.DoubleDash.cs:87-105</summary>
        private void UpdateBrake(BabyIceDragonContext ctx)
        {
            ctx.DeclareDamp(0.93f);
            ctx.DeclareFlyingFrame(1);

            if (Timer <= BrakeFrames)
            {
                return;
            }

            NPC npc = ctx.Npc;
            npc.velocity = Vector2.Zero;
            ctx.DeclareDirect();
            ctx.FaceTarget();

            float angle = (ctx.Target.Center - npc.Center).ToRotation();
            float abs = Math.Abs(angle);
            bool charge = abs < (MathHelper.Pi / 6f) || abs > MathHelper.Pi - (MathHelper.Pi / 6f);
            ChangeBeat(ctx, (int)(charge ? Beat.Charge : Beat.Breath));
        }

        /// <summary>强化吐息：与冰吐息同一套跟随与蓄力，只是吐得更密并掺冰锥。旧 AI.DoubleDash.cs:108-178</summary>
        private void UpdateBreath(BabyIceDragonContext ctx)
        {
            ctx.DeclareFlyingFrame(1);

            if (Vector2.Distance(ctx.Npc.Center, ctx.Target.Center) > 200f)
            {
                ctx.FaceTarget();
                ctx.DeclareHoverY(BabyIceDragonDirector.BreathHoverY, BabyIceDragonDirector.BreathHoverY, 50f,
                    BabyIceDragonDirector.BreathFollowSpeed, BabyIceDragonDirector.BreathFollowAccel, BabyIceDragonDirector.BreathFollowTurn,
                    BabyIceDragonDirector.BreathApproachDamp);
                ctx.DeclareApproachX(160f, BabyIceDragonDirector.BreathFollowSpeed,
                    BabyIceDragonDirector.BreathFollowAccel, BabyIceDragonDirector.BreathFollowTurn,
                    BabyIceDragonDirector.BreathApproachDamp, 0.98f);
            }
            else
            {
                ctx.DeclareKeep();
            }

            if (CueDue(10))
            {
                ChargeCue(ctx);
            }

            if (Timer >= BabyIceDragonDirector.BreathFireStart && Timer < 61
                && Timer % 10 == 0 && !Main.dedServ)
            {
                SoundEngine.PlaySound(SoundID.DD2_BetsyFlameBreath, ctx.Npc.Center);
            }
        }

        /// <summary>每 10 帧两发吐息、每 15 帧一枚冰锥，都瞄向目标 ±30 px 的散布点。旧 AI.DoubleDash.cs:149-172</summary>
        private void Fire(BabyIceDragonContext ctx)
        {
            bool breath = Timer % 10 == 0;
            bool icicle = Timer % 15 == 0;
            if (!breath && !icicle)
            {
                return;
            }

            NPC npc = ctx.Npc;
            Vector2 mouth = ctx.MouthCenter();
            Vector2 targetDir = (ctx.Target.Center + Main.rand.NextVector2CircularEdge(BabyIceDragonDirector.BreathAimSpread, BabyIceDragonDirector.BreathAimSpread) - npc.Center)
                .SafeNormalize(Vector2.Zero);
            int damage = BabyIceDragonDirector.BreathDamage();

            if (breath)
            {
                for (int i = -1; i < 1; i++)
                {
                    ctx.SpawnHostile<IceBreath>(npc.GetSource_FromAI(), mouth,
                        targetDir.RotatedBy(i * 0.02f) * 10f,
                        damage, 5f);
                }
            }

            if (icicle)
            {
                ctx.SpawnHostile<IcicleProj_Hostile>(npc.GetSource_FromAI(), mouth,
                    targetDir.RotatedBy(Main.rand.NextFloat(-0.2f, 0.2f))
                        * 12f,
                    damage, 8f);
            }

            ctx.NetUpdate();
        }

        /// <summary>短程锁向冲撞：首帧锁角度与冲程（冲程 = 距离 + 100，钳 120~400）→ 15 帧起冲 → 35 帧后刹车 → 55 帧收招。旧 AI.DoubleDash.cs:181-239</summary>
        private void UpdateCharge(BabyIceDragonContext ctx)
        {
            NPC npc = ctx.Npc;
            ctx.DeclareKeep();

            if (Timer < 2)
            {
                ctx.FaceTarget();
                chargeAngle = (ctx.Target.Center - npc.Center).ToRotation();
                chargeLength = Math.Clamp(npc.Distance(ctx.Target.Center) + 100f,
                    120f, 400f);
                ctx.NetUpdate();
                ChargeCue(ctx);
            }

            if (Timer < 15)
            {
                ctx.DeclareFlyingFrame();
                return;
            }

            if (Timer == 15)
            {
                npc.velocity = chargeAngle.ToRotationVector2() * chargeLength / 20f;
                ctx.DeclareDirect();
                ctx.DrawShadows = true;
                return;
            }

            if (Timer < 35)
            {
                ctx.DrawShadows = true;
                ctx.DeclareFlyingFrame(1);
                SpeedLines(ctx);
                return;
            }

            if (Timer > 35)
            {
                ctx.DeclareFlyingFrame();
                ctx.DeclareDamp(0.97f);
            }
        }

        /// <summary>冲撞速度线（纯本地）。旧 AI.DoubleDash.cs:218-220</summary>
        private void SpeedLines(BabyIceDragonContext ctx)
        {
            if (Main.dedServ || Timer % 2 != 0)
            {
                return;
            }

            NPC npc = ctx.Npc;
            PRTLoader.NewParticle(npc.Center + Main.rand.NextVector2Circular(32f, 32f),
                -npc.velocity * Main.rand.NextFloat(0.2f, 0.5f),
                CoraliteContent.ParticleType<SpeedLine>(), Coralite.IcicleCyan,
                Main.rand.NextFloat(0.1f, 0.4f));
        }
    }
}
