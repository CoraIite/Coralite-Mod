using Coralite.Content.Bosses.ShadowBalls.Core;
using Coralite.Content.Bosses.ShadowBalls.States;
using Coralite.Content.Particles;
using Coralite.Core;
using Coralite.Helpers;
using InnoVault.PRT;
using InnoVault.StateMachines;
using Microsoft.Xna.Framework.Graphics;
using System.IO;
using Terraria;

namespace Coralite.Content.Bosses.ShadowBalls
{
    /// <summary>
    /// 小影子球。<br></br>
    /// ai0: 主人 Index<br></br>
    /// ai1: 顶层 FSM 状态 ID<br></br>
    /// </summary>
    public partial class SmallShadowBall : ModNPC
    {
        public override string Texture => AssetDirectory.ShadowBalls + Name;

        internal ref float OwnerIndex => ref NPC.ai[0];

        internal SmallShadowBallContext AiContext;
        internal SmallShadowBallStateMachine StateMachine;
        private bool aiBootstrapped;

        public Player Target => Main.player[NPC.target];

        public float lockRotation;
        public float LockDistance;
        public float MaskAlpha;
        public bool Ready { get; private set; }

        /// <summary>
        /// 自身是第几个小球，影响环绕和AI等行为，通过大球每帧设置
        /// </summary>
        public int selfIndex;
        public int totalBalls;

        /// <summary>
        /// 深度，用于控制自身绘制的层级（与其他小球和影子球的层级）<br></br>
        /// 同时略微控制缩放<br></br>
        /// 可以为负
        /// </summary>
        public float zDepth;
        public float BackLayerAlpha;

        /// <summary>
        /// 是否绘制最顶层的球层
        /// </summary>
        public bool DrawTopLayer;
        /// <summary>
        /// 光圈特效的帧图
        /// </summary>
        public int EffectFrame;
        public int EffectFrameCounter;
        public float effectAlpha;

        public const int MaxFrameY = 34;
        public const int MaxEffectFrameY = 12;//0~12

        public const float AimLineLength = 16 * 40;


        public int CurrentStateId => StateMachine?.CurrentState?.StateId ?? (int)NPC.ai[SmallShadowBallContext.StateAiSlot];

        public bool NotAnimationState => CurrentStateId is not ((int)SmallShadowBallStates.OnSpawnAnim or (int)SmallShadowBallStates.OnKillAnmi);

        public override void SetDefaults()
        {
            NPC.width = 60;
            NPC.height = 60;
            NPC.damage = 50;
            NPC.defense = 6;
            NPC.lifeMax = 1000;
            NPC.knockBackResist = 0f;
            NPC.npcSlots = 2f;
            NPC.value = Item.buyPrice(0, 0, 0, 0);

            NPC.noGravity = true;
            NPC.noTileCollide = true;
        }

        public override void ApplyDifficultyAndPlayerScaling(int numPlayers, float balance, float bossAdjustment)
        {
            NPC.InitLifeMax(numPlayers, 700, 150, 850, 200, 1050, 250);
            NPC.InitDamage(40, 40, 40);
            NPC.InitDefence(6, 9, 12);

            if (Main.zenithWorld)
            {
                NPC.scale = 0.8f;
            }
        }

        public override bool CanHitPlayer(Player target, ref int cooldownSlot) => false;

        public override bool CheckActive()
            => OwnerIndex.GetNPCOwner<ShadowBall>(out _);

        public override void HitEffect(NPC.HitInfo hit)
        {
            ShadowBall.ShadowHitSound(NPC.Center);
        }

        public override void OnKill()
        {
            for (int i = 0; i < 12; i++)
            {
                float r = Main.rand.NextFloat(MathHelper.TwoPi);

                int type = Main.rand.NextFromList(0, 1, 2, 2);
                type = type switch
                {
                    0 => PRTLoader.GetParticleID<SmallBlackBall>(),
                    1 => PRTLoader.GetParticleID<MiddleBlackBall>(),
                    _ => PRTLoader.GetParticleID<BigBlackBall>(),
                };

                PRTLoader.NewParticle(NPC.Center + r.ToRotationVector2() * Main.rand.NextFloat(0, 10), (r + Main.rand.NextFloat(-0.6f, 0.6f)).ToRotationVector2() * Main.rand.NextFloat(1f, 7f), type, Color.White, Scale: 1);
            }

            if (OwnerIndex.GetNPCOwner<ShadowBall>(out NPC bigBall))
                (bigBall.ModNPC as ShadowBall).CheckP1Dizziness();
        }

        public override bool? CanBeHitByItem(Player player, Item item)
        {
            if (NotAnimationState)
                return null;

            return false;
        }

        public override bool? CanBeHitByProjectile(Projectile projectile)
        {
            if (NotAnimationState)
                return null;

            return false;
        }

        public override void ModifyHoverBoundingBox(ref Rectangle boundingBox)
        {
            boundingBox = NPC.getRect();
        }

        #region AI
        
        public override void AI()
        {
            EnsureStateMachine();

            if (!OwnerIndex.GetNPCOwner<ShadowBall>(out _))
            {
                NPC.Kill();
                return;
            }

            if (VaultUtils.isClient)
                AiContext.Net.BeginClientFrame(NPC);

            Lighting.AddLight(NPC.Center, new Vector3(0.5f, 0.4f, 0.6f));

            StateMachine.Update();
            AiContext.ConsumePendingHotAdopt();

            if (VaultUtils.isClient)
                AiContext.Net.EndClientFrame(NPC);
            else
                AiContext.Net.Heartbeat(NPC);

            if (NotAnimationState)
                UpdateFrames();
        }

        private void EnsureStateMachine()
        {
            if (aiBootstrapped)
                return;

            AiContext = new SmallShadowBallContext(this);
            StateMachine = new SmallShadowBallStateMachine(AiContext);

            IVaultState<SmallShadowBallContext> initial =
                VaultStateRegistry<SmallShadowBallContext>.Create((int)NPC.ai[SmallShadowBallContext.StateAiSlot])
                ?? VaultStateRegistry<SmallShadowBallContext>.Create((int)SmallShadowBallStates.OnSpawnAnim);

            StateMachine.SetInitialState(initial);
            aiBootstrapped = true;
        }

        public override void SendExtraAI(BinaryWriter writer)
        {
            EnsureStateMachine();
            AiContext.WriteNet(writer);
        }

        public override void ReceiveExtraAI(BinaryReader reader)
        {
            EnsureStateMachine();
            AiContext.ReadNet(reader);
        }

        #endregion

        #region States

        public void ServerChangeState(SmallShadowBallStates targetState)
        {
            if (VaultUtils.isClient || CurrentStateId == (int)SmallShadowBallStates.OnKillAnmi)
                return;

            EnsureStateMachine();
            NPC.TargetClosest();
            StateMachine.ChangeState((int)targetState);
            AiContext.NetUpdate();
        }

        /// <summary>
        /// 本体在权威端下令切换引力招式子拍
        /// </summary>
        public void ServerSetGravityBeat(int beat)
        {
            if (VaultUtils.isClient || beat !=1)
                return;

            EnsureStateMachine();
            if (StateMachine.CurrentState is not SmallShadowBallGravityState gravity)
            {
                StateMachine.ChangeState((int)SmallShadowBallStates.Gravity);
                gravity = StateMachine.CurrentState as SmallShadowBallGravityState;
            }

            gravity?.ServerSetBeat(AiContext, beat);
            AiContext.NetUpdate();
        }

        /// <summary>
        /// 影子弹幕追上来了：跳过出生动画的飘飞段直接显形
        /// </summary>
        public void AcceptShadow()
        {
            if (VaultUtils.isClient)
                return;

            EnsureStateMachine();
            if (StateMachine.CurrentState is SmallShadowBallOnSpawnAnimState anim)
                anim.AcceptShadow(AiContext);
        }

        /// <summary>
        /// 旋转激光的分层派活参数。只在服务端调用
        /// </summary>
        public void ServerSetRollingLayer(int indexInLayer, int layer, int perLayer)
        {
            if (VaultUtils.isClient)
                return;

            EnsureStateMachine();
            AiContext.OrbitIndex = indexInLayer;
            AiContext.OrbitLayer = layer;
            AiContext.OrbitLayerCount = perLayer;
            AiContext.NetUpdate();
        }

        /// <summary>切换状态</summary>
        public void SwitchState(SmallShadowBallStates targetState)
        {
            ServerChangeState(targetState);

            if (OwnerIndex.GetNPCOwner<ShadowBall>(out NPC owner))
                totalBalls = (owner.ModNPC as ShadowBall).smallBalls.Count;

            if (targetState == SmallShadowBallStates.Idle)
            {
                SetReady();
            }
        }

        /// <summary>
        /// 开始攻击，将<see cref="Ready"/>设为<see cref="false"/>，这样就可以在招式中判断这个值，确定小球是否都完成了攻击招式
        /// </summary>
        public void StartAttack()
        {
            Ready = false;
        }

        public void SetReady()
            => Ready = true;

        #endregion

        #region HelperMethods

        /// <summary>
        /// 三维环绕：二维单位向量先绕 X 轴倾斜、再绕 Z 轴随本体旋转，最后透视投影回二维；
        /// 顺带把自身绘制深度朝目标深度插值（差得越远收得越快）。待机与旋转激光共用。<br/>
        /// </summary>
        public Vector2 Rotate3D(float percent, float radius, float baseRot, float zyRot, float xyRot,float lerpPercent)
        {
            float rot = baseRot + (percent * MathHelper.TwoPi);

            Vector2 vector2D = rot.ToRotationVector2();
            //将二维的向量转为3维的并绕着X轴旋转一下
            Vector3 vector3D = Vector3.Transform(vector2D.Vec3(), Matrix.CreateRotationX(zyRot));
            //以Z为轴旋转，用来配合影子球自身的旋转
            vector3D = Vector3.Transform(vector3D, Matrix.CreateRotationZ(xyRot));

            //将3维向量投影到二维
            float k1 = -1000f / (vector3D.Z - 1000f);
            Vector2 targetCenter = k1 * new Vector2(vector3D.X, vector3D.Y) * radius;

            float targetZ = vector3D.Z * radius;
            //float lerpValue = Helper.Clamp(MathF.Abs(zDepth - targetZ) / 100, 0.1f, 1);
            zDepth = Helper.Lerp(zDepth, targetZ, lerpPercent);

            return targetCenter;
        }

        /// <summary>预警线粒子</summary>
        public void SpawnAimLine(float targetLength, int spawnTime, int contiunedTime)
        {
            if (VaultUtils.isServer)
                return;

            var p = PRTLoader.NewParticle<BeamShotParticle>(NPC.Center, Vector2.Zero, Coralite.ShadowPurple);

            p.bottomWidth = NPC.width / 3;
            p.StartTopWidth = NPC.width *2;
            p.targetLength = targetLength;
            p.followNPCIndex = NPC.whoAmI;
            p.followEntityRot = true;
            p.spawnTime = spawnTime;
            p.contiundTime = contiunedTime;
            p.Rotation = NPC.rotation;
        }

        public void UpdateFrames()
        {
            float percent = 1 - NPC.life / (float)NPC.lifeMax;

            int frame = (int)(MaxFrameY * percent);

            if (NPC.frame.Y < frame)
            {
                if (++NPC.frameCounter > 3)
                {
                    NPC.frameCounter = 0;
                    NPC.frame.Y++;
                }
            }
            else if (NPC.frame.Y > frame)
            {
                if (++NPC.frameCounter > 3)
                {
                    NPC.frameCounter = 0;
                    NPC.frame.Y--;
                }
            }
        }

        #endregion

        #region Draw

        public override bool PreDraw(SpriteBatch spriteBatch, Vector2 screenPos, Color drawColor) => false;

        /// <summary>
        /// 绘制自身，由影子球本体调用绘制
        /// </summary>
        /// <param name="spriteBatch"></param>
        public void DrawSelf(SpriteBatch spriteBatch)
        {
            float depthScale = 1 + Utils.Remap(zDepth / 140, -1, 1, -0.25f, 0.5f);

            if (NPC.scale > 0.001f)
                DrawBall(spriteBatch, NPC.Center, depthScale);
            DrawLock(spriteBatch, NPC.Center, depthScale);
        }

        /// <summary>
        /// 绘制锁
        /// </summary>
        public void DrawLock(SpriteBatch spriteBatch, Vector2 pos, float scale)
        {
            Texture2D lockTex = ShadowBall.ShadowLockTex.Value;

            Rectangle frameBox = lockTex.Frame(5, 2, 1, 0);

            Vector2 offset = lockRotation.ToRotationVector2() * LockDistance;

            //绘制上面的
            spriteBatch.Draw(lockTex, pos + offset - Main.screenPosition, frameBox, Lighting.GetColor((pos + offset).ToTileCoordinates()), lockRotation + MathHelper.PiOver2, frameBox.Size() / 2, scale, 0, 0);

            frameBox = lockTex.Frame(5, 2, 2, 0);
            //绘制下面的
            spriteBatch.Draw(lockTex, pos - offset - Main.screenPosition, frameBox, Lighting.GetColor((pos - offset).ToTileCoordinates()), lockRotation + MathHelper.PiOver2, frameBox.Size() / 2, scale, 0, 0);
        }

        /// <summary>
        /// 绘制球体
        /// </summary>
        public void DrawBall(SpriteBatch spriteBatch, Vector2 pos, float scale)
        {
            Texture2D ballTex = NPC.GetTexture();
            Color bottomC = Color.White;
            bottomC.A = (byte)(255 * BackLayerAlpha);

            Color lightC = Lighting.GetColor(pos.ToTileCoordinates());
            lightC.A = (byte)(255 * BackLayerAlpha);

            pos -= Main.screenPosition;
            scale *= NPC.scale;

            const int maxFrameX = 3;

            Rectangle frameBox = ballTex.Frame(maxFrameX, MaxFrameY, 2, 2);

            //绘制最底层
            spriteBatch.Draw(ballTex, pos, frameBox, bottomC, 0, frameBox.Size() / 2, scale, 0, 0);

            //绘制遮罩层
            frameBox = ballTex.Frame(maxFrameX, MaxFrameY, 2, 1);

            spriteBatch.Draw(ballTex, pos, frameBox, new Color(255, 255, 255, (byte)(255 * MaskAlpha)), 0, frameBox.Size() / 2, scale, 0, 0);

            //绘制旋转能量层
            frameBox = ballTex.Frame(maxFrameX, MaxFrameY, 2, 0);

            spriteBatch.Draw(ballTex, pos, frameBox, lightC, Main.GlobalTimeWrappedHourly * 2f + NPC.whoAmI * MathHelper.TwoPi / 6, frameBox.Size() / 2, scale, 0, 0);

            //绘制特效能量圈
            if (effectAlpha>0)
            {
                frameBox = ballTex.Frame(maxFrameX, MaxFrameY, 1, EffectFrame);

                spriteBatch.Draw(ballTex, pos, frameBox, Color.White with { A=(byte)(255*effectAlpha)}, Main.GlobalTimeWrappedHourly * 2f + NPC.whoAmI * MathHelper.TwoPi / 6, frameBox.Size() / 2, scale, 0, 0);
            }

            if (DrawTopLayer)
            {
                //绘制顶层
                frameBox = ballTex.Frame(maxFrameX, MaxFrameY, 0, NPC.frame.Y);

                spriteBatch.Draw(ballTex, pos, frameBox, Color.White, 0, frameBox.Size() / 2, scale, 0, 0);
            }
        }

        #endregion
    }
}
