using Coralite.Content.Bosses.VanillaReinforce.SlimeEmperor.Core;
using Coralite.Content.CoraliteNotes.SlimeChapter1;
using Coralite.Core;
using Coralite.Helpers;
using InnoVault.StateMachines;
using Terraria;
using Terraria.ID;
using AIStates = Coralite.Content.Bosses.VanillaReinforce.SlimeEmperor.SlimeEmperor.AIStates;

namespace Coralite.Content.Bosses.VanillaReinforce.SlimeEmperor.States
{
    /// <summary>
    /// 泰山压顶：缩进王冠 → 瞬移到玩家头顶 450 px → 追着头顶飘 → 悬停蓄力 → 变回史莱姆整个砸下来 → 四拍回弹。<br/>
    /// 节拍：Shrink0..3 → Teleport → Chase → Drop → Bounce1..3 → Restore → Done。<br/>
    /// 公平阀分三层：瞬移前 60 帧（挑战 30）蓄力尘读秒；头顶追踪 90 帧里玩家可以跑位甩开锚点；
    /// 真正的出砸前还有 25 帧悬停（速度衰减到近乎静止 + 每帧 4 粒尘），这一段是唯一的“它要砸了”的定身预告。<br/>
    /// 下坠段 <c>noGravity + noTileCollide</c> 每帧重声明，客户端中途收养也能接上；120 帧没砸到地面就算砸空，跳过回弹直接收招。<br/>
    /// 旧 <c>SlimeEmperor.BodySlam</c>（AI.BodySlam.cs:13-264）。
    /// </summary>
    [VaultState((int)AIStates.BodySlam, typeof(SlimeEmperorContext))]
    internal sealed class SlimeEmperorBodySlamState : SlimeEmperorStateBase
    {
        public override AIStates StateIndex => AIStates.BodySlam;

        private enum Beat
        {
            /// <summary>缩进四拍（旧 SonState 0..3）</summary>
            Shrink0 = 0,
            Shrink1 = 1,
            Shrink2 = 2,
            Shrink3 = 3,
            /// <summary>蓄力 → 瞬移到头顶（旧 4）</summary>
            Teleport = 4,
            /// <summary>头顶追踪 + 悬停蓄力（旧 5）</summary>
            Chase = 5,
            /// <summary>下坠砸地（旧 6）</summary>
            Drop = 6,
            /// <summary>回弹一：压扁（旧 7）</summary>
            Bounce1 = 7,
            /// <summary>回弹二：拉长，王冠被顶起（旧 8）</summary>
            Bounce2 = 8,
            /// <summary>回弹三：再压一下（旧 9）</summary>
            Bounce3 = 9,
            /// <summary>复原（旧 10）</summary>
            Restore = 10,
            /// <summary>收招（旧 11，砸空也直接到这）</summary>
            Done = 11,
        }

        /// <summary>瞬移时在旧位置留 1/2/4/6 个弹力球。沿用旧值 AI.BodySlam.cs:108-116</summary>
        private static int BodySlamBallCount() => Helper.ScaleValueForDiffMode(1, 2, 4, 6);

        /// <summary>大师模式回弹时向上喷 1/1/3/4 发弹弹凝胶球（伤害 75/95/115、速度 16、散角 ±0.5）。沿用旧值 AI.BodySlam.cs:234-241</summary>
        private static int BodySlamGelBallCount() => Helper.ScaleValueForDiffMode(1, 1, 3, 4);

        private static int BodySlamGelBallDamage() => Helper.GetProjDamage(75, 95, 115);

        /// <summary>瞬移前的旧位置（弹力球撒在这里），<see cref="AuthorityUpdate"/> 同帧消费。</summary>
        private Vector2 teleportFrom;
        private bool teleportedThisFrame;
        private bool smashedThisFrame;

        protected override void SharedUpdate(VaultStateMachine<SlimeEmperorContext> machine, SlimeEmperorContext ctx)
        {
            teleportedThisFrame = false;
            smashedThisFrame = false;

            //砸地后的残影一直留到收招（旧 CanDrawShadow 只在换招时才复位），这里由拍号 + Timer 确定性推出，不用额外过线
            if (BeatIndex > (int)Beat.Drop || (BeatIndex == (int)Beat.Drop && Timer >= 12))
            {
                ctx.DrawShadow = true;
            }

            switch ((Beat)BeatIndex)
            {
                case Beat.Shrink0:
                case Beat.Shrink1:
                case Beat.Shrink2:
                case Beat.Shrink3:
                    UpdateCrownShrinkBeats(ctx);
                    break;

                case Beat.Teleport:
                    UpdateTeleport(ctx);
                    break;

                case Beat.Chase:
                    UpdateChase(ctx);
                    break;

                case Beat.Drop:
                    UpdateDrop(ctx);
                    break;

                case Beat.Bounce1:
                    ScaleBeat(ctx, 1.3f, 0.7f, 0.2f,
                        ctx.Scale.Y < 0.75f, (int)Beat.Bounce2);
                    break;

                case Beat.Bounce2:
                    if (ScaleBeat(ctx, 0.7f, 1.3f, 0.15f,
                        ctx.Scale.X < 0.75f, (int)Beat.Bounce3))
                    {
                        ctx.Boss.CrownJumpUp(10f, 3f);
                    }

                    break;

                case Beat.Bounce3:
                    ScaleBeat(ctx, 1.2f, 0.85f, 0.15f,
                        ctx.Scale.Y < 0.9f, (int)Beat.Restore);
                    break;

                case Beat.Restore:
                    if (ScaleBeat(ctx, 1f, 1f, 0.1f, ctx.ScaleRestored(true), (int)Beat.Done))
                    {
                        ctx.Scale = Vector2.One;
                    }

                    break;
            }
        }

        /// <summary>蓄力后瞬移到玩家正上方 450 px。</summary>
        private void UpdateTeleport(SlimeEmperorContext ctx)
        {
            int readyFrames = ctx.Dangerous(Slime1Knowledge.Dangerous.SpeedBonus2_1)
                ? 30
                : SlimeEmperorDirector.TeleportReadyFrames;

            if (Timer < readyFrames)
            {
                SpawnTeleportChargeDust(ctx, Timer / (float)readyFrames);
                return;
            }

            if (Timer > readyFrames)
            {
                EnterBeat(ctx, (int)Beat.Chase);
                ctx.Npc.TargetClosest();
                return;
            }

            NPC npc = ctx.Npc;
            npc.TargetClosest();
            teleportFrom = npc.Center;
            npc.Center = ctx.Target.Center + new Vector2(0, -450f);

            PlaySound(CoraliteSoundID.SlimeMount_Item81, ctx);
            SpawnTeleportDust(ctx, teleportFrom);
            ctx.DeclareDirect();
            ctx.NetUpdate();
            teleportedThisFrame = true;
        }

        /// <summary>追着玩家头顶的锚点飘，然后悬停蓄力；蓄满就换形态出砸。</summary>
        private void UpdateChase(SlimeEmperorContext ctx)
        {
            NPC npc = ctx.Npc;
            int chaseFrames = ctx.Dangerous(Slime1Knowledge.Dangerous.SpeedBonus2_1)
                ? 60
                : 90;

            if (Timer < chaseFrames)
            {
                Vector2 anchor = ctx.Target.Center + new Vector2(0, -450f);
                KeepDistance(ctx, anchor, 30f,
                    0.75f, 9f);
                return;
            }

            //悬停蓄力：这是出砸前唯一的定身预告窗
            if (Timer < chaseFrames + 25)
            {
                ctx.DeclareDamp(0.95f);
                SpawnHoverDust(ctx);
                return;
            }

            EnterBeat(ctx, (int)Beat.Drop);
            ctx.EnterSlimeForm();
            ctx.Scale = new Vector2(0.8f, 1.25f);
            npc.noGravity = true;
            npc.noTileCollide = true;
            npc.velocity.X *= 0.5f;
            npc.velocity.Y = 8f;
            npc.frame.Y = 0;
            npc.TargetClosest();
            ctx.DeclareDirect();
            PlaySound(CoraliteSoundID.SlimeMount_Item81, ctx);
        }

        /// <summary>下坠：加速到 24，脚下有可站立物块就砸；120 帧还没砸到就算砸空。</summary>
        private void UpdateDrop(SlimeEmperorContext ctx)
        {
            NPC npc = ctx.Npc;

            //形态标志每帧重声明：客户端被 NetSync 切进这一拍时同样要处在穿墙下坠状态
            npc.noGravity = true;
            npc.noTileCollide = true;

            npc.velocity.Y += 1.4f;
            if (npc.velocity.Y > 24f)
            {
                npc.velocity.Y = 24f;
            }

            ctx.DeclareDirect();

            if (Timer < 120)
            {
                //只在不高于玩家 100 px 时才检测地面，否则会砸在玩家所在平台的上一层
                if (npc.Center.Y > ctx.Target.Center.Y - 100f && TouchingGround(npc))
                {
                    Smash(ctx);
                }

                return;
            }

            //砸空：收住速度直接收招，不演回弹
            npc.rotation = 0;
            npc.velocity *= 0;
            npc.noTileCollide = false;
            npc.noGravity = false;
            EnterBeat(ctx, (int)Beat.Done);
        }

        /// <summary>砸地那一帧：刹停、落回物块碰撞、烟尘与音效（两端），震地弹幕交给权威端。</summary>
        private void Smash(SlimeEmperorContext ctx)
        {
            NPC npc = ctx.Npc;
            npc.rotation = 0;
            npc.velocity *= 0;
            npc.noGravity = false;
            npc.noTileCollide = false;

            PlaySound(CoraliteSoundID.QueneSlimeFalling_Item167, ctx);
            SpawnSmashSmoke(npc);
            smashedThisFrame = true;
            EnterBeat(ctx, (int)Beat.Bounce1);
        }

        /// <summary>脚下 width/16 列 × 第 1~2 行内有可站立物块。沿用旧值 AI.BodySlam.cs:187-191</summary>
        private static bool TouchingGround(NPC npc)
        {
            Point position = npc.BottomLeft.ToTileCoordinates();
            int width = npc.width / 16;
            for (int i = 0; i < width; i++)
            {
                for (int j = 1; j < 3; j++)
                {
                    if (WorldGen.ActiveAndWalkableTile(position.X + i, position.Y + j))
                    {
                        return true;
                    }
                }
            }

            return false;
        }

        protected override IVaultState<SlimeEmperorContext> AuthorityUpdate(VaultStateMachine<SlimeEmperorContext> machine, SlimeEmperorContext ctx)
        {
            if (teleportedThisFrame)
            {
                teleportedThisFrame = false;
                SpawnElasticBalls(ctx, teleportFrom, BodySlamBallCount(),
                    () => Helper.NextVec2Dir(SlimeEmperorDirector.BallScatterSpeedMin, SlimeEmperorDirector.BallScatterSpeedMax));
            }

            if (smashedThisFrame)
            {
                smashedThisFrame = false;
                ctx.SpawnHostile(ctx.Npc.GetSource_FromAI(), ctx.Npc.Bottom, Vector2.Zero,
                    ProjectileID.QueenSlimeSmash, 40, 0f, Main.myPlayer);
            }

            //大师模式回弹二：顺势向上喷一束弹弹凝胶球
            if (EnteredBeat == (int)Beat.Bounce3 && Main.masterMode)
            {
                ShootUpward<GelBall>(ctx, BodySlamGelBallCount(), BodySlamGelBallDamage(),
                    16f, 0.5f, 4f);
            }

            return ReadyToFinish((int)Beat.Done) ? EndAttack(ctx) : null;
        }

        #region 表现（纯本地）

        /// <summary>悬停蓄力尘。</summary>
        private static void SpawnHoverDust(SlimeEmperorContext ctx)
        {
            if (Main.dedServ)
            {
                return;
            }

            NPC npc = ctx.Npc;
            for (int i = 0; i < 4; i++)
            {
                Dust dust = Dust.NewDustPerfect(
                    npc.Center + Main.rand.NextVector2Circular(80f, 80f),
                    DustID.TintableDust,
                    -npc.velocity * Main.rand.NextFloat(0.2f, 0.4f),
                    SlimeEmperorDirector.GelDustAlpha, SlimeEmperorDirector.GelDustColor, 2f);
                dust.noGravity = true;
            }
        }

        /// <summary>砸地烟尘。宽度用的是<b>格数</b>（旧代码如此，不是像素），照搬。沿用旧值 AI.BodySlam.cs:202-209</summary>
        private static void SpawnSmashSmoke(NPC npc)
        {
            if (Main.dedServ)
            {
                return;
            }

            int width = npc.width / 16;
            for (int i = 0; i < 20; i++)
            {
                int index = Dust.NewDust(npc.Bottom - new Vector2(width / 2, 30f),
                    width, (int)30f, DustID.Smoke,
                    npc.velocity.X, npc.velocity.Y, 40, SlimeEmperorDirector.GelDustColor);
                Main.dust[index].noGravity = true;
                Main.dust[index].velocity.Y = -5f + (Main.rand.NextFloat() * -3f);
                Main.dust[index].velocity.X *= 7f;
            }
        }

        #endregion
    }
}
