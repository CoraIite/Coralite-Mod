using Coralite.Content.Bosses.ShadowBalls.Core;
using Coralite.Content.Items.Shadow;
using Coralite.Core;
using Coralite.Core.Loaders;
using Coralite.Core.SmoothFunctions;
using Coralite.Core.Systems.BossStateSystem;
using Coralite.Core.Systems.BossSystems;
using Coralite.Helpers;
using InnoVault.StateMachines;
using Microsoft.Xna.Framework.Graphics;
using System;
using System.Collections.Generic;
using System.IO;
using Terraria;
using Terraria.GameContent.ItemDropRules;
using Terraria.Graphics.Effects;
using Terraria.ID;

namespace Coralite.Content.Bosses.ShadowBalls
{
    /// <summary>
    ///                                               马赛克
    ///           ○○○○○○○○○○ ○                        l   l  
    ///       ○○○○○○○○○○○○○○○○○ ○                     l   l
    ///     ○○○○○○○○○○○○○○○○○○○○○ ○              _ _  l   l_  
    ///    ○○○○○{影}○○○○○○○○○○○{球}○ ○          !  !  l   l l ˉl
    ///   ○○○○○{影影影}○○子○○○{球球球}○ ○        l               l
    /// ○○○○○○○○{影}○○○○○○○○○○○{球}○○○ ○        l               l
    /// ○○○○○○○○○○○○○○○○○○○○○○○○○○○○○ ○          l             l
    ///  ○○○○○○==○○○○○○○○○○○○○○○○○○○ ○           l            l
    ///    ○○○○○○==○○○○○○○○○○○○○○○○ ○            l           l
    ///     ○○○○○○○=========○○○○○ ○              l           l
    ///       ○○○○○○○○○○○○○○○○○ ○
    ///           ○○○○○○○○○○ ○
    /// 
    ///             就贼搁赤玉灵嗷，别让我在影之城看见你嗷，
    ///                 抓到你，指定没你好果汁吃
    ///                     你记住我说的话嗷！
    /// 
    /// </summary>
    [VaultLoaden(AssetDirectory.ShadowBalls)]
    [AutoloadBossHead()]
    public partial class ShadowBall : ModNPC, IDrawNonPremultiplied
    {
        public override string Texture => AssetDirectory.ShadowBalls + Name;

        public static int phase2HeadSlot = -1;

        /// <summary> 锁环的旋转状态 </summary>
        public LockStates LockState = LockStates.OnSpawn;
        /// <summary> 锁环的半径倍率，越大半径越高 </summary>
        public float LockDistancePercent = 1;

        [VaultLoaden("{@classPath}" + "ShadowLock")]
        public static ATex ShadowLockTex { get; private set; }
        [VaultLoaden("{@classPath}" + "ShadowLockP2")]
        public static ATex ShadowLockP2Tex { get; private set; }
        public static ATex ShadowBallP1LinesBack { get; private set; }

        internal ShadowBallContext AiContext;
        internal CoraliteBossStateMachine<ShadowBallContext> StateMachine;

        public ShadowLock[] shadowLocks;
        public List<ShadowLock> DrawShadowLocks;

        public const int MaxFrameX = 3;
        public const int MaxShellFrameY = 45;
        public const int MaxFrameY = 56;

        /// <summary>
        /// 一阶段的球壳的帧
        /// </summary>
        public int ShellFrame = MaxShellFrameY - 1;

        internal AIPhases Phase => GetPhaseByState((ShadowBallStates)(StateMachine?.CurrentState?.StateId ?? (int)ShadowBallStates.OnSpawnAnim));

        internal int CurrentStateId => StateMachine?.CurrentState?.StateId ?? (int)ShadowBallStates.OnSpawnAnim;

        public Player Target => Main.player[NPC.target];

        public List<SmallShadowBall> drawSmallBalls = new();
        public List<NPC> smallBalls = new();

        /// <summary> 核心发光强度，0~1 </summary>
        public float LightStrength;

        /// <summary> 核心的透明度，0~1 </summary>
        public float CoreAlpha;
        /// <summary> 核心的缩放，0~1 </summary>
        public float CoreScale;

        /// <summary> 其他球层的透明度 </summary>
        public float LayerAlpha;

        /// <summary> 核心的绘制偏移 </summary>
        public Vector2 CoreOffset;
        /// <summary> 锁环的渐进插值，用于锁的切换状态 </summary>
        public float LockLerpPercent;
        /// <summary> 因为timer会不断重置所以锁环单独用一个计时器 </summary>
        public float LockTimer;

        /// <summary>
        /// 是否进入二阶段的绘制
        /// </summary>
        public bool P2Draw = false;

        /// <summary>
        /// NPC的透明度
        /// </summary>
        public float alpha;

        private bool spawn;
        private bool aiBootstrapped;

        public bool UseBreath = false;
        public byte BreathFrameCounter;
        public byte BreathFrameCounterMax = 3;
        public bool BreathOver = false;
        public ShellBreathStates ShellBreathState = ShellBreathStates.Middle;

        public enum ShellBreathStates
        {
            Up,
            Middle,
            Down
        }

        #region tmlHooks

        public override void Load()
        {
            if (Main.dedServ)
                return;

            for (int i = 0; i < 5; i++)
                GoreLoader.AddGoreFromTexture<SimpleModGore>(Mod, AssetDirectory.ShadowBalls + "ShadowLockGore_" + i);

            for (int i = 0; i < 6; i++)
                GoreLoader.AddGoreFromTexture<SimpleModGore>(Mod, AssetDirectory.ShadowBalls + "ShadowLockGoreP2_" + i);

            for (int i = 0; i < 4; i++)
                GoreLoader.AddGoreFromTexture<SimpleModGore>(Mod, AssetDirectory.ShadowBalls + "BallGore_" + i);

            phase2HeadSlot = Mod.AddBossHeadTexture(AssetDirectory.ShadowBalls + "Phase2Head", -1);
        }

        public override void BossHeadSlot(ref int index)
        {
            //index = phase2HeadSlot;

            if (P2Draw)
            {
                index = phase2HeadSlot;
            }
        }

        public override void SetStaticDefaults()
        {
            NPCID.Sets.MPAllowedEnemies[Type] = true;
            NPCID.Sets.MustAlwaysDraw[Type] = true;
            Main.npcFrameCount[Type] = MaxFrameY;
        }

        public override void SetDefaults()
        {
            NPC.width = 110;
            NPC.height = 110;
            NPC.damage = 50;
            NPC.defense = 6;
            NPC.lifeMax = 4500;
            NPC.knockBackResist = 0f;
            NPC.aiStyle = -1;
            NPC.npcSlots = 10f;
            NPC.value = Item.buyPrice(0, 10, 0, 0);

            NPC.noGravity = true;
            NPC.noTileCollide = true;
            NPC.boss = true;

            NPC.BossBar = ModContent.GetInstance<ShadowBallBossBar>();

            //BGM：
            if (!Main.dedServ)
                Music = MusicID.OtherworldlyBoss2;
            //    Music = MusicLoader.GetMusicSlot(Mod, "Sounds/Music/IcyColdStream");
        }

        public override void ApplyDifficultyAndPlayerScaling(int numPlayers, float balance, float bossAdjustment)
        {
            NPC.InitLifeMax(numPlayers, 3420, 1650, 4320, 1900, 4920, 2050);
            NPC.InitDamage(45, 60, 80);
            NPC.InitDefence(12, 15, 15);

            if (Main.zenithWorld)
            {
                NPC.scale = 0.6f;
            }
        }

        public override bool CheckDead()
        {
            if (StateMachine == null || CurrentStateId == (int)ShadowBallStates.OnKillAnmi)
                return true;

            NPC.dontTakeDamage = true;
            NPC.life = 1;

            if (!VaultUtils.isClient)
            {
                StateMachine.ChangeState((int)ShadowBallStates.OnKillAnmi);
                AiContext.NetUpdate();

                NPC.netUpdate = true;
            }

            return false;
        }

        public override bool SpecialOnKill()
        {
            if (Helper.NotServer)
            {
                for (int i = 0; i < 4; i++)
                    Gore.NewGoreDirect(NPC.GetSource_FromAI(), NPC.Center, Helper.NextVec2Dir(6, 14), Mod.Find<ModGore>($"BallGore_{i}").Type);
            }

            return base.SpecialOnKill();
        }

        public override void OnKill()
        {
            DownedBossSystem.DownShadowBall();
        }

        public override void HitEffect(NPC.HitInfo hit)
        {
            //一阶段的受击效果
            //if (Phase == AIPhases.P1_WithSmallBalls)
            //{
            //}

        }

        public override void OnHitByItem(Player player, Item item, NPC.HitInfo hit, int damageDone)
        {
            MercuryHitSound(NPC.Center);
        }

        public override void OnHitByProjectile(Projectile projectile, NPC.HitInfo hit, int damageDone)
        {
            MercuryHitSound(NPC.Center);
        }

        public override bool? CanFallThroughPlatforms() => true;

        public override void ModifyIncomingHit(ref NPC.HitModifiers modifiers)
        {
            if (Phase == AIPhases.P1_WithSmallBalls)
            {
                //限制最多只能打到半血
                if (NPC.life <= NPC.lifeMax / 2)
                {
                    modifiers.ModifyHitInfo += P1DamageLimit;
                }
            }
        }

        private void P1DamageLimit(ref NPC.HitInfo info)
        {
            info.Damage = 1;
            info.Crit = false;
        }

        public override void ModifyNPCLoot(NPCLoot npcLoot)
        {
            npcLoot.Add(ItemDropRule.MasterModeCommonDrop(ModContent.ItemType<ShadowBallRelic>()));
            npcLoot.Add(ItemDropRule.BossBag(ModContent.ItemType<ShadowBallBossBag>()));
            npcLoot.Add(ItemDropRule.Common(ModContent.ItemType<ShadowBallTrophy>(), 10));
            npcLoot.Add(ItemDropRule.Common(ModContent.ItemType<ShadowBallMask>(), 7));

            LeadingConditionRule notExpertRule = new LeadingConditionRule(new Conditions.NotExpert());
            notExpertRule.OnSuccess(ItemDropRule.Common(ModContent.ItemType<MercuryHardware>(), 1, 3, 5));
            notExpertRule.OnSuccess(ItemDropRule.Common(ModContent.ItemType<ShadowLiquid>(), 1, 12, 20));
            npcLoot.Add(notExpertRule);
        }

        public override void BossLoot(ref int potionType)
        {
            potionType = ItemID.HealingPotion;
        }

        public override bool? DrawHealthBar(byte hbPosition, ref float scale, ref Vector2 position)
        {
            return false;
        }

        public override bool CanHitPlayer(Player target, ref int cooldownSlot)
        {
            if (Phase == AIPhases.Others)
                return false;
            return base.CanHitPlayer(target, ref cooldownSlot);
        }

        public override void ModifyHoverBoundingBox(ref Rectangle boundingBox)
        {
            boundingBox = NPC.getRect();
        }

        #endregion

        #region AI

        public enum AIPhases
        {
            /// <summary> 一阶段 </summary>
            P1_WithSmallBalls,
            /// <summary> 二阶段 </summary>
            P2_BigBallSmash,
            Others
        }

        public void Initialize()
        {
            NPC.dontTakeDamage = true;
            alpha = 1;

            InitLocks();
        }

        public override void AI()
        {
            EnsureAiMachine();

            if (!spawn)
            {
                Initialize();
                spawn = true;
            }

            if (VaultUtils.isClient)
                AiContext.Net.BeginClientFrame(NPC);

            Lighting.AddLight(NPC.Center, new Vector3(1f, 0.5f, 1.8f));

            bool updateAI = true;

            if (!FindTarget())
            {
                //脱战
                NPC.EncourageDespawn(10);
                NPC.dontTakeDamage = true;
                NPC.velocity.X *= 0.9f;
                if (NPC.velocity.Y > -10)
                    NPC.velocity.Y -= 0.25f;

                if (LockState != LockStates.Normal)
                {
                    SwitchLockState(LockStates.Normal);
                }

                if (VaultUtils.isClient)
                    AiContext.Net.EndClientFrame(NPC);

                updateAI = false;
            }

            GetSmallBalls(false);

            if (updateAI)
            {
                AiContext.BeginFrameDefaults();
                StateMachine.Update();
                AiContext.ConsumePendingHotAdopt();

                SetVelocityAndRotation();
            }

            UpdateSharedVisuals();

            if (VaultUtils.isClient)
                AiContext.Net.EndClientFrame(NPC);
        }

        /// <summary>脱战</summary>
        private bool FindTarget()
        {
            bool nightTime = !Main.dayTime && Phase != AIPhases.Others;

            if (NPC.target < 0 || NPC.target == 255 || Target.dead || !Target.active || nightTime)
            {
                NPC.TargetClosest();

                if (nightTime || (Target.dead || !Target.active))
                    return false;
            }

            return true;
        }

        /// <summary>
        /// 懒构造
        /// </summary>
        private void EnsureAiMachine()
        {
            if (aiBootstrapped)
            {
                return;
            }

            AiContext = new ShadowBallContext(this);
            StateMachine = new CoraliteBossStateMachine<ShadowBallContext>(AiContext);

            IVaultState<ShadowBallContext> initial =
                VaultStateRegistry<ShadowBallContext>.Create((int)NPC.ai[CoraliteBossContext.StateAiSlot])
                ?? VaultStateRegistry<ShadowBallContext>.Create((int)ShadowBallStates.OnSpawnAnim);

            StateMachine.SetInitialState(initial);
            aiBootstrapped = true;
        }

        private void SetVelocityAndRotation()
        {
            ShadowBallContext ctx = AiContext;

            switch (ctx.MoveMode)
            {
                case ShadowBallMoveMode.SlowDown:
                    NPC.velocity *= ctx.DampFactor;
                    break;
                case ShadowBallMoveMode.Approach:
                    {
                        Vector2 toPoint = ctx.ApproachPoint - NPC.Center;
                        if (toPoint.LengthSquared() > ctx.ApproachDeadZone * ctx.ApproachDeadZone)
                            NPC.velocity = Vector2.Lerp(NPC.velocity,
                                toPoint.SafeNormalize(Vector2.Zero) * ctx.ApproachSpeed, ctx.ApproachLerp);
                        else
                            NPC.velocity *= ctx.DampFactor;
                    }
                    break;
                default:
                    break;
            }

            switch (ctx.RotationMode)
            {
                case ShadowBallRotationMode.Add:
                    NPC.rotation = ctx.RotationTarget;
                    break;
                case ShadowBallRotationMode.LerpTo:
                    NPC.rotation = NPC.rotation.AngleLerp(ctx.RotationTarget, ctx.RotationF);
                    break;
                case ShadowBallRotationMode.Towards:
                    NPC.rotation = NPC.rotation.AngleTowards(ctx.RotationTarget, ctx.RotationF);
                    break;
                default:
                    break;
            }
        }

        private void UpdateSharedVisuals()
        {
            if (Helper.NotServer)
            {
                if (SkyManager.Instance[nameof(StarlinesSky)].IsActive())
                    (SkyManager.Instance[nameof(StarlinesSky)] as StarlinesSky).KeepSky();
                else
                    SkyManager.Instance.Activate(nameof(StarlinesSky));
            }

            if (shadowLocks != null)
                foreach (var shadowLock in shadowLocks)
                    shadowLock.Update(this);

            if (LockLerpPercent < 1)
            {
                LockLerpPercent = (LockLerpPercent + 0.005f) * 1.03f;
                if (LockLerpPercent > 1)
                    LockLerpPercent = 1;
            }

            LockTimer++;
            if (LockTimer > 60 * 60 * 60)
                LockTimer = 0;

            if (P2Draw)
            {

            }
            else
            {
                //再这里更新球层的内啥，帧图呼吸效果
                if (UseBreath)
                    UpdateShellFrames();

                if (++NPC.frameCounter > 3)
                {
                    NPC.frameCounter = 0;
                    if (++NPC.frame.Y > MaxFrameY - 1)
                        NPC.frame.Y = 0;
                }
            }
        }

        public void UpdateShellFrames()
        {
            int target;

            switch (ShellBreathState)
            {
                case ShellBreathStates.Up://过度到最大帧
                    {
                        int activelocks = 0;
                        foreach (var locks in shadowLocks)//可能有点暴力了？
                            if (locks.active && locks.index % 2 != 0)
                                activelocks++;

                        activelocks += smallBalls.Count;

                        target = (int)Helper.Clamp(0 + (1 - (float)activelocks / shadowLocks.Length) * 12, 0, 12);
                    }
                    break;
                default:
                case ShellBreathStates.Middle:
                    target = 17;//超绝硬编码
                    break;
                case ShellBreathStates.Down:
                    {
                        int activelocks = 0;
                        foreach (var locks in shadowLocks)//可能有点暴力了？
                            if (locks.active && locks.index % 2 != 0)
                                activelocks++;

                        activelocks += smallBalls.Count;

                        target = MaxShellFrameY - 12 + (int)Helper.Clamp((1 - (float)activelocks / shadowLocks.Length) * 12, 0, 12);
                    }
                    break;
            }

            if (ShellFrame > target)
            {
                BreathOver = false;

                if (++BreathFrameCounter > BreathFrameCounterMax)
                {
                    BreathFrameCounter = 0;
                    ShellFrame--;
                }
            }
            else if (ShellFrame < target)//为了防止球层出现一些奇怪问题
            {
                BreathOver = false;

                if (++BreathFrameCounter > BreathFrameCounterMax)
                {
                    BreathFrameCounter = 0;
                    ShellFrame++;
                }
            }
            else
                BreathOver = true;
        }

        /// <summary>
        /// 常规球层呼吸效果
        /// </summary>
        /// <param name="breathCounterMax"></param>
        public void CommonShellBreath(byte breathCounterMax)
        {
            if (BreathOver)
            {
                BreathFrameCounterMax = breathCounterMax;
                switch (ShellBreathState)
                {
                    case ShellBreathStates.Middle:
                    case ShellBreathStates.Up:
                        ShellBreathState = ShellBreathStates.Down;
                        break;
                    case ShellBreathStates.Down:
                        ShellBreathState = ShellBreathStates.Up;
                        break;
                    default:
                        break;
                }
            }
        }

        /// <summary>
        /// 帧图向下动，露出核心
        /// </summary>
        /// <param name="breathCounterMax"></param>
        public void ShellBreath_ShowCore(byte breathCounterMax)
        {
            BreathFrameCounterMax = breathCounterMax;
            ShellBreathState = ShellBreathStates.Down;
        }

        /// <summary>
        /// 帧图向上动，藏起来核心
        /// </summary>
        /// <param name="breathCounterMax"></param>
        public void ShellBreath_HideCore(byte breathCounterMax)
        {
            BreathFrameCounterMax = breathCounterMax;
            ShellBreathState = ShellBreathStates.Up;
        }

        #endregion

        #region NetWork

        public override void SendExtraAI(BinaryWriter writer)
        {
            EnsureAiMachine();
            AiContext.WriteNet(writer);
        }

        public override void ReceiveExtraAI(BinaryReader reader)
        {
            EnsureAiMachine();
            AiContext.ReadNet(reader);
        }

        #endregion

        #region States

        public AIPhases GetPhaseByState(int state)
            => GetPhaseByState((ShadowBallStates)state);

        public AIPhases GetPhaseByState(ShadowBallStates state)
        {
            return state switch
            {
                ShadowBallStates.SummonSmallShdowBall or
                //ShadowBallStates.Revolution or
                ShadowBallStates.Starline or
                ShadowBallStates.MeteorShower or
                ShadowBallStates.LunarEclipse or
                ShadowBallStates.ShadowSpike or
                ShadowBallStates.RollingLaser or
                ShadowBallStates.RedShift or
                ShadowBallStates.BlueShift or
                ShadowBallStates.Gravity or
                ShadowBallStates.GammaRayBurst or
                ShadowBallStates.P1Dizziness or
                ShadowBallStates.P1Test => AIPhases.P1_WithSmallBalls,
                ShadowBallStates.P1ToP2Exchange or
                ShadowBallStates.MercuryBurst or
                ShadowBallStates.UnstableEruption or
                ShadowBallStates.MultiEruption or
                ShadowBallStates.CoronaRing or
                ShadowBallStates.MercuryBroken or
                ShadowBallStates.P2Movement or
                ShadowBallStates.StarCircles or
                ShadowBallStates.P2Test => AIPhases.P2_BigBallSmash,
                _ => AIPhases.Others,
            };
        }

        #endregion

        #region Locks

        public enum LockStates
        {
            /// <summary>
            /// 普通的行星环旋转
            /// </summary>
            OnSpawn,
            /// <summary>
            /// 普通的行星环旋转
            /// </summary>
            Normal,
            /// <summary>
            /// 同心圆，3个环叠在一起
            /// </summary>
            ConcentricCircles,
            /// <summary>
            /// 带角度的同心圆
            /// </summary>
            ConcentricCirclesAngled,
            /// <summary>
            /// 带角度的旋转，3个环错开
            /// </summary>
            AngledRotate,
            /// <summary>
            /// 眩晕，三个环落下
            /// </summary>
            Dizziness,
        }

        /// <summary>
        /// 环绕在身边的东西，仅在一阶段有
        /// </summary>
        public class ShadowLock
        {
            public Vector2 center;
            public Vector2 offset;
            public float zDepth = -100;
            public float rotation;
            public float alpha;
            /// <summary>
            /// 自身在这一圈层的索引比例
            /// </summary>
            public float indexPercent;

            private SecondOrderDynamics_Vec2 smoother;

            public bool Skip = true;
            public bool active = true;
            /// <summary>
            /// 小球的索引
            /// </summary>
            //public int smallBallIndex;
            public byte LockCoreFrame;

            /// <summary>
            /// 在哪一层，一共3圈
            /// </summary>
            public sbyte layer;
            public byte onSpawnTime, index;
            public float baseRot, zyRot, xyRot;

            public ShadowLock(ShadowBall owner, float indexPercent, int layer, int index)
            {
                smoother = new SecondOrderDynamics_Vec2(5f - layer, 0.8f, 1, owner.NPC.Center);
                this.indexPercent = indexPercent;
                this.layer = (sbyte)layer;
                this.index = (byte)index;
            }

            public void Update(ShadowBall owner)
            {
                //if (!active)
                //    return;
                //active = Main.rand.NextBool( 3);
                //Dead();
                //if (active)
                //{
                //    LockCoreFrame = 0;
                //}
                if (Skip)
                {
                    return;
                }
                float centerDistance = Vector2.DistanceSquared(center, owner.NPC.Center);

                if (centerDistance > 200 * 200)
                    smoother.Reset(owner.NPC.Center);

                center = smoother.Update(1 / 60f, owner.NPC.Center);
                baseRot = Helper.Lerp(baseRot, (layer == 1 ? -1 : 1) * owner.LockTimer * 0.01f * (layer + 1), owner.LockLerpPercent);

                switch (owner.LockState)
                {
                    case LockStates.OnSpawn:
                        if (onSpawnTime < 24)
                        {
                            onSpawnTime++;
                        }
                        zyRot = zyRot.AngleLerp((1.57f + MathF.Sin(owner.LockTimer * (0.01f + layer * 0.005f)) * (0.4f + layer * 0.1f)) % MathHelper.TwoPi, owner.LockLerpPercent);
                        xyRot = xyRot.AngleLerp((MathHelper.TwoPi / 3 * layer + owner.LockTimer * 0.01f) % MathHelper.TwoPi, owner.LockLerpPercent);

                        rotation = Helper.Lerp(rotation, 0, owner.LockLerpPercent);
                        _3DRotate_OnSpawn((80 + 25 * layer) * owner.LockDistancePercent, baseRot, zyRot, xyRot);

                        return;
                    case LockStates.Normal:
                        zyRot = zyRot.AngleLerp((1.57f + MathF.Sin(owner.LockTimer * (0.01f + layer * 0.005f)) * (0.4f + layer * 0.1f)) % MathHelper.TwoPi, owner.LockLerpPercent);
                        xyRot = xyRot.AngleLerp((MathHelper.TwoPi / 3 * layer + owner.LockTimer * 0.01f) % MathHelper.TwoPi, owner.LockLerpPercent);

                        rotation = Helper.Lerp(rotation, 0, owner.LockLerpPercent);

                        break;
                    case LockStates.ConcentricCircles:
                        zyRot = zyRot.AngleLerp(0, owner.LockLerpPercent);
                        xyRot = xyRot.AngleLerp(0, owner.LockLerpPercent);

                        rotation = rotation.AngleLerp(offset.ToRotation() + MathHelper.PiOver2, owner.LockLerpPercent);

                        break;
                    case LockStates.ConcentricCirclesAngled:
                        zyRot = zyRot.AngleLerp(1f, owner.LockLerpPercent);
                        xyRot = xyRot.AngleLerp(owner.NPC.rotation + MathHelper.PiOver2, owner.LockLerpPercent);

                        rotation = rotation.AngleLerp(offset.ToRotation() + MathHelper.PiOver2, owner.LockLerpPercent);

                        break;
                    case LockStates.AngledRotate:
                        zyRot = zyRot.AngleLerp((owner.LockTimer * (0.01f + layer * 0.005f)) * (layer == 1 ? -1 : 1) % MathHelper.TwoPi, owner.LockLerpPercent);
                        xyRot = xyRot.AngleLerp(owner.NPC.rotation + MathHelper.PiOver2, owner.LockLerpPercent);

                        rotation = rotation.AngleLerp(owner.NPC.rotation, owner.LockLerpPercent);
                        break;
                    case LockStates.Dizziness:
                        zyRot = zyRot.AngleLerp(1.2f, owner.LockLerpPercent);
                        xyRot = xyRot.AngleLerp(0, owner.LockLerpPercent);

                        rotation = rotation.AngleLerp(offset.ToRotation() + MathHelper.PiOver2, owner.LockLerpPercent);
                        _3DRotate((80 + 25 * layer) * owner.LockDistancePercent, baseRot, zyRot, xyRot, owner);

                        offset = Vector2.Lerp(offset, offset + new Vector2(0, 40 + (2 - layer) * 30), owner.LockLerpPercent);
                        return;
                    default:
                        break;
                }

                _3DRotate((80 + 25 * layer) * owner.LockDistancePercent, baseRot, zyRot, xyRot, owner);
            }

            /// <summary>
            /// 锁飞出去，之后不再绘制锁扣
            /// </summary>
            public void LockOut(NPC smallBall)
            {
                active = false;
                //smallBallIndex = smallBall.whoAmI;
            }

            public void Dead()
            {
                active = false;
                LockCoreFrame = (byte)Main.rand.Next(1, 5);
            }

            public void SpawnGore(ShadowBall ball)
            {
                int style = index % 2 == 0 ? Main.rand.Next(1, 5) : 0;

                Gore.NewGoreDirect(ball.NPC.GetSource_FromAI(), center + offset, offset.SafeNormalize(Vector2.Zero) * Main.rand.NextFloat(2, 8), ball.Mod.Find<ModGore>("ShadowLockGore_" + style).Type);
            }

            public void SpawnGoreP2(ShadowBall ball)
            {
                Gore.NewGoreDirect(ball.NPC.GetSource_FromAI(), center + offset, offset.SafeNormalize(Vector2.Zero) * Main.rand.NextFloat(2, 8), ball.Mod.Find<ModGore>($"ShadowLockGoreP2_{index % 6}").Type);
            }

            /// <summary>
            /// 
            /// </summary>
            /// <param name="Radius"></param>
            /// <param name="baseRot">自身旋转</param>
            /// <param name="zyRot"></param>
            /// <param name="xyRot"></param>
            public void _3DRotate(float Radius, float baseRot, float zyRot, float xyRot, ShadowBall owner)
            {
                float rot = baseRot + indexPercent * MathHelper.TwoPi;

                Vector2 vector2D = rot.ToRotationVector2();
                Vector3 vector3D = Vector3.Transform(vector2D.Vec3(), Matrix.CreateRotationX(zyRot));
                //将二维的向量转为3维的并绕着X轴旋转一下
                vector3D = Vector3.Transform(vector3D, Matrix.CreateRotationZ(xyRot));//以Z为轴旋转，用来配合影子球自身的旋转

                //将3维向量投影到二维
                float k1 = -1000 / (vector3D.Z - 1000);

                Vector2 targetDir = k1 * new Vector2(vector3D.X, vector3D.Y);
                Vector2 targetCenter = (targetDir * Radius);
                offset = Vector2.SmoothStep(offset, targetCenter, owner.LockLerpPercent);// smoother.Update(1 / 60f, targetCenter);

                //vector3D = Vector3.Transform(vector3D, Matrix.CreateRotationX(-MathHelper.PiOver2));///以Z为轴旋转，用来配合影子球自身的旋转

                zDepth = vector3D.Z * Radius;
            }

            public void _3DRotate_OnSpawn(float Radius, float baseRot, float zyRot, float xyRot)
            {
                float rot = baseRot + indexPercent * MathHelper.TwoPi;

                Vector2 vector2D = rot.ToRotationVector2();
                Vector3 vector3D = Vector3.Transform(vector2D.Vec3(), Matrix.CreateRotationX(zyRot));
                ///将二维的向量转为3维的并绕着X轴旋转一下
                vector3D = Vector3.Transform(vector3D, Matrix.CreateRotationZ(xyRot));///以Z为轴旋转，用来配合影子球自身的旋转

                //将3维向量投影到二维
                float k1 = -1000 / (vector3D.Z - 1000);

                Vector2 targetDir = k1 * new Vector2(vector3D.X, vector3D.Y);
                Vector2 targetCenter = (targetDir * Radius);

                float f = onSpawnTime / 24f;
                offset = Vector2.SmoothStep(Vector2.Zero, targetCenter, f);
                zDepth = Helper.Lerp(-100, vector3D.Z * Radius, f);
            }

            public void Draw(Texture2D tex, SpriteBatch spriteBatch)
            {
                if (Skip)
                    return;

                var frameBox = tex.Frame(5, 2, LockCoreFrame, 1);

                Vector2 pos = offset + center - Main.screenPosition;
                Color lightColor = Color.Lerp(Lighting.GetColor((center + offset).ToTileCoordinates()), Color.White, 0.4f);
                float scale = 1 + Utils.Remap(zDepth / 140, -1, 1, -0.25f, 0.5f);
                float coreRot = offset.ToRotation() + MathHelper.PiOver2;
                bool notDecoration = index % 2 == 0;

                if (notDecoration)
                    spriteBatch.Draw(tex, pos, frameBox, Color.White, coreRot, frameBox.Size() / 2, scale, 0, 0);

                if (!active)//不活跃了就表示这个锁已经出去了，之绘制锁扣
                    return;

                frameBox = tex.Frame(5, 2, notDecoration ? 0 : 4/*(index%4==1?3: 4)*/, 0);

                spriteBatch.Draw(tex, pos, frameBox, lightColor, rotation, frameBox.Size() / 2, scale, 0, 0);
            }

            public void DrawP2(Texture2D tex, SpriteBatch spriteBatch)
            {
                if (Skip)
                    return;

                var frameBox = tex.Frame(6, 1, index % 6, 0);
                Vector2 pos = offset + center - Main.screenPosition;
                Color lightColor = Color.Lerp(Lighting.GetColor((center + offset).ToTileCoordinates()), Color.White, 0.4f);
                float scale = 1 + Utils.Remap(zDepth / 140, -1, 1, -0.25f, 0.5f);

                spriteBatch.Draw(tex, pos, frameBox, lightColor, 0, frameBox.Size() / 2, scale, 0, 0);
            }
        }

        public void InitLocks()
        {
            int lockMax = GetMaxSmallBall();

            shadowLocks = new ShadowLock[lockMax];

            lockMax /= 3;
            for (int i = 0; i < 3; i++)
                for (int j = 0; j < lockMax; j++)
                {
                    int index = i * lockMax + j;
                    shadowLocks[index] = new ShadowLock(this, j / (float)lockMax, i, index);
                }
        }

        public void InitP2Locks()
        {
            int lockMax = 6 * 2;

            shadowLocks = new ShadowLock[lockMax];
            for (int j = 0; j < lockMax; j++)
            {
                shadowLocks[j] = new ShadowLock(this, j / (float)lockMax, -2, j);
            }
        }

        /// <summary>
        /// 切换锁环的环绕状态
        /// </summary>
        /// <param name="newState"></param>
        public void SwitchLockState(LockStates newState, bool resetLerpPercent = true)
        {
            LockState = newState;
            if (resetLerpPercent)
                LockLerpPercent = 0;
        }

        #endregion

        #region 音效合集

        public static void SmallLaserSound(Vector2 pos)
        {
            Helper.PlayPitched(AssetDirectory.Sounds.ShadowBall + "ShadowLaser", 0.3f, -0.1f, pos, maxInstances: 10);
        }

        public static void GammaLaserSound(Vector2 pos)
        {
            Helper.PlayPitched(AssetDirectory.Sounds.ShadowBall + "ShadowLaser", 0.35f, -0.1f, pos, maxInstances: 3);
            Helper.PlayPitched(CoraliteSoundID.PhantasmalDeathray_Zombie104, volume: 0.15f);
        }

        public static void ShadowHitSound(Vector2 pos)
        {
            Helper.PlayPitched(AssetDirectory.Sounds.ShadowBall + "ShadowHit", 0.3f, 0, pos, maxInstances: 3);
        }

        public static void RoarSound(Vector2 pos)
        {
            Helper.PlayPitched(AssetDirectory.Sounds.ShadowBall + "Roar", 0.25f, -0.3f, pos, maxInstances: 1);
            Helper.PlayPitched(AssetDirectory.Sounds.ShadowBall + "Split2", 0.4f, -2f, pos, maxInstances: 1);
        }

        public static void LunarShootSound(Vector2 pos)
        {
            Helper.PlayPitched(AssetDirectory.Sounds.ShadowBall + "LunarShoot", 0.4f, 0f, pos, maxInstances: 1);
        }

        public static void MercuryHitSound(Vector2 pos)
        {
            Helper.PlayPitched(AssetDirectory.Sounds.ShadowBall + "MercuryHit1", 0.25f, -0.1f, pos, maxInstances: 4);
            Helper.PlayPitched(AssetDirectory.Sounds.ShadowBall + "MercuryHit2", 0.25f, -0.2f, pos, maxInstances: 1);
        }

        public static void SplitSound(Vector2 pos)
        {
            Helper.PlayPitched(AssetDirectory.Sounds.ShadowBall + "Split", 0.4f, 0.5f, pos, maxInstances: 1);
            Helper.PlayPitched(AssetDirectory.Sounds.ShadowBall + "Split2", 0.25f, -2f, pos, maxInstances: 1);
        }

        public static void MurcuryLaserSound(Vector2 pos)
        {
            Helper.PlayPitched(AssetDirectory.Sounds.ShadowBall + "ShadowLaser", 0.1f, -0.1f, pos, maxInstances: 10);

            Helper.PlayPitched(AssetDirectory.Sounds.ShadowBall + "MercuryLaser", 0.4f, 0.2f, pos, maxInstances: 6);
            Helper.PlayPitched(AssetDirectory.Sounds.ShadowBall + "MercuryLaser2", 0.4f, 0.2f, pos, maxInstances: 6);
        }

        public static void StarlineSound(Vector2 pos)
        {
            Helper.PlayPitchedVariants(AssetDirectory.Sounds.Stars + "PiscesSwing", 0.3f, 0, 1, 5, pos);
        }



        #endregion

        #region HelperMethods

        public static int RollingLaserChannelTime()
            => Helper.ScaleValueForDiffMode(90, 90, 80, 70);

        public void CheckP1Dizziness()
        {
            if (CurrentStateId == (int)ShadowBallStates.P1Dizziness)
            {
                return;
            }

            int count = GetSmallBalls(false);
            if (count <= 1)
            {
                EnsureAiMachine();
                NPC.TargetClosest();
                StateMachine.ChangeState((int)ShadowBallStates.P1Dizziness);
                AiContext.NetUpdate();
            }
        }

        /// <summary>
        /// 小球总量上限
        /// </summary>
        /// <returns></returns>
        public static int GetMaxSmallBall()
        {
            int maxSmallBall = Helper.ScaleValueForDiffMode(6, 8, 10, 12) * 2 * 3;

            if (Main.getGoodWorld)//天顶超级加倍
                maxSmallBall = 15 * 2 * 3;

            return maxSmallBall;
        }

        /// <summary>
        /// 一次召唤多少小球
        /// </summary>
        /// <returns></returns>
        public int HowmanyPerSummon()
        {
            return shadowLocks.Length / 2 / 2;
        }

        /// <summary>
        /// 获取所有小球，同时会设置小球索引
        /// </summary>
        /// <returns></returns>
        public int GetSmallBalls(bool resetIndex = true)
        {
            smallBalls.Clear();
            int index = 0;

            foreach (var npc in Main.ActiveNPCs)
                if (npc.type == ModContent.NPCType<SmallShadowBall>() &&
                    npc.ai[0] == NPC.whoAmI /*&&*/
                    /*npc.ai[1] != (int)SmallShadowBallStates.OnKillAnmi*/)
                {
                    smallBalls.Add(npc);
                    if (resetIndex)
                        (npc.ModNPC as SmallShadowBall).selfIndex = index;
                    index++;
                }

            return smallBalls.Count;
        }

        #region 控制小球

        /// <summary>
        /// 建议在调用<see cref="GetSmallBalls"/>之后调用
        /// </summary>
        public void SmallBallStartAttack()
        {
            foreach (var ball in smallBalls)
            {
                (ball.ModNPC as SmallShadowBall).StartAttack();
            }
        }

        /// <summary>
        /// 切换多少个小球到目标状态
        /// </summary>
        public void CommandSmallBalls(SmallShadowBallStates state, int howMany, bool readyRest = false)
        {
            if (VaultUtils.isClient)
                return;

            for (int i = 0; i < smallBalls.Count; i++)
            {
                if (smallBalls[i].ModNPC is not SmallShadowBall smallBall)
                    continue;

                if (i < howMany)
                    smallBall.SwitchState(state);
                else if (readyRest)
                    smallBall.SetReady();
            }
        }

        /// <summary>从当前待机的小球里随机挑一个切到指定招式；没有待机的就什么也不做</summary>
        public void CommandOneIdleSmallBall(SmallShadowBallStates state)
        {
            if (VaultUtils.isClient)
                return;

            List<NPC> idleSmallBalls = [];
            foreach (NPC ball in smallBalls)
                if (ball.active && ball.ModNPC is SmallShadowBall smallBall
                    && smallBall.CurrentStateId == (int)SmallShadowBallStates.Idle)
                    idleSmallBalls.Add(ball);

            if (idleSmallBalls.Count < 1)
                return;

            (Main.rand.Next(idleSmallBalls).ModNPC as SmallShadowBall).SwitchState(state);
        }

        #endregion

        public bool CheckSmallBallReady()
        {
            foreach (var ball in smallBalls)
            {
                if (!(ball.ModNPC as SmallShadowBall).Ready)
                    return false;
            }

            return true;
        }

        #endregion

        #region Draw

        public override bool PreDraw(SpriteBatch spriteBatch, Vector2 screenPos, Color drawColor) => false;

        public void DrawNonPremultiplied(SpriteBatch spriteBatch)
        {
            Texture2D tex = NPC.GetTexture();
            Vector2 pos = NPC.Center - Main.screenPosition;
            Color lightColor = Lighting.GetColor(NPC.Center.ToTileCoordinates(), Color.White);
            PrepareShadowLockLists();

            if (P2Draw)
            {
                DrawP2Background();

                DrawP2Locks(true, spriteBatch);
                DrawP2Core(spriteBatch, tex, pos);
                DrawP2Locks(false, spriteBatch);
            }
            else
            {
                PrepareSmallBallLists();

                DrawSmallBalls(true, spriteBatch);
                DrawP1Locks(true, spriteBatch);
                spriteBatch.End();
                spriteBatch.Begin(SpriteSortMode.Deferred, BlendState.AlphaBlend, SamplerState.PointWrap, DepthStencilState.None, RasterizerState.CullNone, null, Main.GameViewMatrix.TransformationMatrix);

                foreach (var proj in Main.ActiveProjectiles)
                    if (proj.ModProjectile is IDrawOnShadowBall spD && proj.ai[0] == NPC.whoAmI)
                        spD.Draw();

                spriteBatch.End();
                spriteBatch.Begin(SpriteSortMode.Deferred, BlendState.NonPremultiplied, SamplerState.PointWrap, DepthStencilState.None, RasterizerState.CullNone, null, Main.GameViewMatrix.TransformationMatrix);

                DrawShadowShellLayerBack(spriteBatch, tex, pos, lightColor);
                DrawP1Core(spriteBatch, tex, pos);
                DrawShadowShellLayerFront(spriteBatch, tex, pos, lightColor);

                DrawP1Locks(false, spriteBatch);
                DrawSmallBalls(false, spriteBatch);
            }

            void PrepareShadowLockLists()
            {
                DrawShadowLocks ??= new List<ShadowLock>(36);

                DrawShadowLocks.Clear();
                if (shadowLocks != null)
                    foreach (var shadowLock in shadowLocks)
                        DrawShadowLocks.Add(shadowLock);

                DrawShadowLocks.Sort((a, b) => a.zDepth.CompareTo(b.zDepth));
            }

            void PrepareSmallBallLists()
            {
                drawSmallBalls ??= new List<SmallShadowBall>();

                drawSmallBalls.Clear();
                foreach (var npc in Main.ActiveNPCs)
                    if (npc.type == ModContent.NPCType<SmallShadowBall>() && npc.ai[0] == NPC.whoAmI)
                        drawSmallBalls.Add((npc.ModNPC as SmallShadowBall));

                drawSmallBalls.Sort((a, b) => a.zDepth.CompareTo(b.zDepth));
            }
        }

        #region 绘制球体

        /// <summary>
        /// 绘制核心
        /// </summary>
        /// <param name="spriteBatch"></param>
        /// <param name="tex"></param>
        /// <param name="center"></param>
        /// <param name="drawColor"></param>
        public void DrawP1Core(SpriteBatch spriteBatch, Texture2D tex, Vector2 center)
        {
            Color lightColor = Color.White;
            //NON所以这样控制透明度
            lightColor.A = (byte)(lightColor.A * LightStrength);
            center += CoreOffset;

            //绘制核心发光层
            var frameBox = tex.Frame(MaxFrameX, MaxFrameY, 2, 0);

            spriteBatch.Draw(tex, center, frameBox, lightColor, Main.GlobalTimeWrappedHourly * 1.5f, frameBox.Size() / 2, NPC.scale, 0, 0);

            //绘制核心
            frameBox = tex.Frame(MaxFrameX, MaxFrameY, 1, NPC.frame.Y);

            spriteBatch.Draw(tex, center, frameBox, new Color(1, 1, 1, CoreAlpha), NPC.rotation, frameBox.Size() / 2, NPC.scale * CoreScale, 0, 0);
        }

        public void DrawP2Core(SpriteBatch spriteBatch, Texture2D tex, Vector2 center)
        {
            Color lightColor = Color.White;

            //绘制核心发光层
            var frameBox = tex.Frame(MaxFrameX, MaxFrameY, 2, 0);

            spriteBatch.Draw(tex, center, frameBox, lightColor with { A = (byte)(150 * CoreAlpha) }, Main.GlobalTimeWrappedHourly * 1.5f, frameBox.Size() / 2, NPC.scale, 0, 0);

            //绘制碎裂的核心
            lightColor = new Color(1, 1, 1, CoreAlpha);
            float scale = NPC.scale * CoreScale;

            //最底层
            frameBox = tex.Frame(MaxFrameX, MaxFrameY, 2, 6);
            spriteBatch.Draw(tex, center + CoreOffset / 3, frameBox, lightColor, NPC.rotation, frameBox.Size() / 2, scale, 0, 0);

            //层3，左边的一半
            frameBox = tex.Frame(MaxFrameX, MaxFrameY, 2, 5);
            spriteBatch.Draw(tex, center + CoreOffset.RotatedBy(MathHelper.Pi - 0.3f) * 0.7f, frameBox, lightColor, NPC.rotation, frameBox.Size() / 2, scale, 0, 0);

            //层2，右上角
            frameBox = tex.Frame(MaxFrameX, MaxFrameY, 2, 4);
            spriteBatch.Draw(tex, center + CoreOffset.RotatedBy(-0.6f) * 1.1f, frameBox, lightColor, NPC.rotation, frameBox.Size() / 2, scale, 0, 0);

            //层1,右下角
            frameBox = tex.Frame(MaxFrameX, MaxFrameY, 2, 3);
            spriteBatch.Draw(tex, center + CoreOffset.RotatedBy(1f) * 0.95f, frameBox, lightColor, NPC.rotation, frameBox.Size() / 2, scale, 0, 0);
        }

        /// <summary>
        /// 绘制影子球层背后的部分
        /// </summary>
        /// <param name="spriteBatch"></param>
        /// <param name="center"></param>
        /// <param name="drawColor"></param>
        public void DrawShadowShellLayerBack(SpriteBatch spriteBatch, Texture2D tex, Vector2 center, Color drawColor)
        {
            drawColor.A = (byte)(255 * LayerAlpha);
            //var frameBox = tex.Frame(MaxFrameX, MaxFrameY, 2, 7);

            DrawP1Lines(center);

            //绘制最底部花纹
            var frameBox = tex.Frame(MaxFrameX, MaxFrameY, 2, 2);

            spriteBatch.Draw(tex, center, frameBox, drawColor, 0, frameBox.Size() / 2, NPC.scale, 0, 0);

            //绘制遮罩
            //frameBox = tex.Frame(MaxFrameX, MaxFrameY, 5, 0);

            //spriteBatch.Draw(tex, center, frameBox, new Color(255, 255, 255, (byte)(255 * MaskAlpha)), 0, frameBox.Size() / 2, NPC.scale, 0, 0);

            //绘制旋转能量层
            frameBox = tex.Frame(MaxFrameX, MaxFrameY, 2, 1);

            spriteBatch.Draw(tex, center, frameBox, drawColor, -Main.GlobalTimeWrappedHourly * 2f, frameBox.Size() / 2, NPC.scale, 0, 0);
        }

        internal static Effect GetP1LinesEffect(Color color, float opacity)
        {
            Effect effect = ShaderLoader.GetShader("RandomContour");

            Color c1 = new Color(250, 124, 142);
            Color c2 = new Color(109, 30, 148);

            Color edgeC = Color.Lerp(c1, c2, Main.GlobalTimeWrappedHourly % 1.0f);
            Color centerC = Color.Lerp(c2, c1, Main.GlobalTimeWrappedHourly % 1.0f);

            effect.Parameters["uTime"].SetValue(Main.GlobalTimeWrappedHourly);
            effect.Parameters["uExpandSpeed"].SetValue(0.4f);
            effect.Parameters["uWarpStrength"].SetValue(0.4f);
            effect.Parameters["uDistortStrength"].SetValue(0.3f);
            effect.Parameters["uDistortSpeed"].SetValue(0.30f);
            effect.Parameters["uContourColorCenter"].SetValue(centerC.ToVector3() * color.ToVector3());
            effect.Parameters["uContourColorEdge"].SetValue(edgeC.ToVector3() * color.ToVector3());
            effect.Parameters["uContourOpacity"].SetValue(opacity);
            effect.Parameters["uNoiseScale"].SetValue(0.60f);
            effect.Parameters["uContourLevels"].SetValue(5f);
            effect.Parameters["uLineWidth"].SetValue(1.8f);
            return effect;
        }

        public void DrawP1Lines(Vector2 center)
        {
            Texture2D tex = ShadowBallP1LinesBack.Value;
            Effect effect = GetP1LinesEffect(Color.White, LayerAlpha);
            SpriteBatch spriteBatch = Main.spriteBatch;
            spriteBatch.End();
            spriteBatch.Begin(SpriteSortMode.Immediate, BlendState.AlphaBlend,
                SamplerState.LinearClamp, DepthStencilState.None, RasterizerState.CullNone,
                effect, Main.GameViewMatrix.TransformationMatrix);

            // 压低原图亮度与透明度，等高线仍使用纹理自身的 alpha。
            spriteBatch.Draw(tex, center, null,
                Color.Transparent, 0, tex.Size() / 2f,
                NPC.scale, SpriteEffects.None, 0f);

            spriteBatch.End();
            spriteBatch.Begin(SpriteSortMode.Deferred, BlendState.NonPremultiplied,
                Main.DefaultSamplerState, DepthStencilState.None, RasterizerState.CullNone,
                null, Main.GameViewMatrix.TransformationMatrix);
        }


        /// <summary>
        /// 绘制影子球层前面的部分
        /// </summary>
        /// <param name="spriteBatch"></param>
        /// <param name="tex"></param>
        /// <param name="center"></param>
        /// <param name="drawColor"></param>
        public void DrawShadowShellLayerFront(SpriteBatch spriteBatch, Texture2D tex, Vector2 center, Color drawColor)
        {
            //绘制遮罩
            //var frameBox = tex.Frame(MaxFrameX, MaxFrameY, 1, 0);

            //spriteBatch.Draw(tex, center, frameBox, new Color(255, 255, 255, (byte)(255 * MaskAlpha)), 0, frameBox.Size() / 2, NPC.scale, 0, 0);

            //绘制最顶部球层
            var frameBox = tex.Frame(MaxFrameX, MaxFrameY, 0, ShellFrame);
            drawColor.A = (byte)(255 * LayerAlpha);

            spriteBatch.Draw(tex, center, frameBox, drawColor, MathF.Sin(Main.GlobalTimeWrappedHourly) * 0.3f, frameBox.Size() / 2, NPC.scale, 0, 0);
        }
        #endregion

        public void DrawSmallBalls(bool back, SpriteBatch spriteBatch)
        {
            if (back)
                for (int i = 0; i < drawSmallBalls.Count; i++)
                {
                    if (drawSmallBalls[i].zDepth >= 0)
                        return;
                    drawSmallBalls[i].DrawSelf(spriteBatch);
                }
            else
                for (int i = 0; i < drawSmallBalls.Count; i++)
                {
                    if (drawSmallBalls[i].zDepth >= 0)
                        drawSmallBalls[i].DrawSelf(spriteBatch);
                }
        }

        public void DrawP1Locks(bool back, SpriteBatch spriteBatch)
        {
            Texture2D tex = ShadowLockTex.Value;

            if (back)
                for (int i = 0; i < DrawShadowLocks.Count; i++)
                {
                    if (DrawShadowLocks[i].zDepth >= 0)
                        return;
                    DrawShadowLocks[i].Draw(tex, spriteBatch);
                }
            else
                for (int i = 0; i < DrawShadowLocks.Count; i++)
                {
                    if (DrawShadowLocks[i].zDepth >= 0)
                        DrawShadowLocks[i].Draw(tex, spriteBatch);
                }
        }

        public void DrawP2Locks(bool back, SpriteBatch spriteBatch)
        {
            Texture2D tex = ShadowLockP2Tex.Value;

            if (back)
                for (int i = 0; i < DrawShadowLocks.Count; i++)
                {
                    if (DrawShadowLocks[i].zDepth >= 0)
                        return;
                    DrawShadowLocks[i].DrawP2(tex, spriteBatch);
                }
            else
                for (int i = 0; i < DrawShadowLocks.Count; i++)
                {
                    if (DrawShadowLocks[i].zDepth >= 0)
                        DrawShadowLocks[i].DrawP2(tex, spriteBatch);
                }
        }

        public void DrawP2Background()
        {
            Texture2D texture = CoraliteAssets.LightBall.BallAlpha.Value;
            Effect effect = ShaderLoader.GetShader("RandomContour");

            effect.Parameters["uTime"].SetValue(Main.GlobalTimeWrappedHourly);
            effect.Parameters["uExpandSpeed"].SetValue(0.4f);
            effect.Parameters["uWarpStrength"].SetValue(0.4f);
            effect.Parameters["uDistortStrength"].SetValue(0.2f);
            effect.Parameters["uDistortSpeed"].SetValue(0.30f);
            effect.Parameters["uContourColorCenter"].SetValue(new Vector3(1.7f));
            effect.Parameters["uContourColorEdge"].SetValue(new Color(110, 180, 140).ToVector3());
            effect.Parameters["uContourOpacity"].SetValue(LayerAlpha);
            effect.Parameters["uNoiseScale"].SetValue(0.60f);
            effect.Parameters["uContourLevels"].SetValue(4f);
            effect.Parameters["uLineWidth"].SetValue(2f);

            SpriteBatch spriteBatch = Main.spriteBatch;
            spriteBatch.End();
            spriteBatch.Begin(SpriteSortMode.Immediate, BlendState.AlphaBlend,
                SamplerState.LinearClamp, DepthStencilState.None, RasterizerState.CullNone,
                effect, Main.GameViewMatrix.TransformationMatrix);

            // 压低原图亮度与透明度，等高线仍使用纹理自身的 alpha。
            spriteBatch.Draw(texture, NPC.Center - Main.screenPosition, null,
                Color.Silver * 0.35f * LayerAlpha, 0, texture.Size() / 2f,
                NPC.scale * 0.72f + Helper.Clamp(CoreOffset.Length() / 60, 0, 1), SpriteEffects.None, 0f);

            spriteBatch.End();
            spriteBatch.Begin(SpriteSortMode.Deferred, BlendState.NonPremultiplied,
                Main.DefaultSamplerState, DepthStencilState.None, RasterizerState.CullNone,
                null, Main.GameViewMatrix.TransformationMatrix);
        }

        #endregion
    }
}
