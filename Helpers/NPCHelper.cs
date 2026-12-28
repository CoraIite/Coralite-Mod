using Coralite.Content.ModPlayers;
using Microsoft.Xna.Framework.Graphics;
using System;
using System.Collections.Generic;
using System.Diagnostics;
using Terraria;
using Terraria.DataStructures;
using Terraria.GameContent;
using Terraria.GameContent.Bestiary;
using Terraria.GameContent.Creative;
using Terraria.ID;

namespace Coralite.Helpers
{
    public static partial class Helper
    {
        public static void Kill(this NPC NPC)
        {
            bool ModNPCDontDie = NPC.ModNPC?.CheckDead() == false;
            if (ModNPCDontDie)
                return;
            NPC.life = 0;
            NPC.checkDead();
            NPC.HitEffect();
            NPC.active = false;
        }

        public static void InstanceKill(this NPC NPC)
        {
            NPC.life = 0;
            NPC.active = false;
        }

        public static ATex GetTexture(this NPC npc)
        {
            return TextureAssets.Npc[npc.type];
        }

        public static Texture2D GetTextureValue(this NPC npc)
        {
            return TextureAssets.Npc[npc.type].Value;
        }

        public static Rectangle GetFrameBox(this NPC npc, int xFrame)
        {
            Texture2D tex = npc.GetTextureValue();
            return tex.Frame(xFrame, Main.npcFrameCount[npc.type], npc.frame.X, npc.frame.Y);
        }

        /// <summary>
        /// 获取NPC的图鉴描述信息
        /// </summary>
        /// <param name="npc"></param>
        /// <returns></returns>
        public static FlavorTextBestiaryInfoElement GetBestiaryDescription(this ModNPC npc)
            => new FlavorTextBestiaryInfoElement(npc.GetLocalizationKey("BestiaryDescription"));

        /// <summary>
        /// 在图鉴里隐藏该NPC
        /// </summary>
        /// <param name="npc"></param>
        public static void SetHideInBestiary(this NPC npc)
        {
            NPCID.Sets.NPCBestiaryDrawOffset.Add(npc.type, new NPCID.Sets.NPCBestiaryDrawModifiers()
            {
                Hide = true
            });
        }

        /// <summary>
        /// 注册NPC的图鉴描述信息
        /// </summary>
        /// <param name="npc"></param>
        /// <returns></returns>
        public static void RegisterBestiaryDescription(this ModNPC npc)
        {
            if (Main.dedServ)
                return;
            npc.GetLocalization("BestiaryDescription");
        }

        public static void QuickDraw(this NPC npc, SpriteBatch spriteBatch, Vector2 screenPos, Color lightColor, Rectangle? frameBox = null, SpriteEffects effect = SpriteEffects.None, float exRot = 0)
        {
            Texture2D tex = npc.GetTextureValue();
            spriteBatch.Draw(tex, npc.Center - screenPos, frameBox, lightColor
                , npc.rotation + exRot, frameBox == null ? tex.Size() / 2 : frameBox.Value.Size() / 2, npc.scale, effect, 0);
        }

        /// <summary>
        /// 简易NPC运动，控制单个方向上的运动，做匀加速和匀减速运动
        /// </summary>
        /// <param name="velocity">输入的单个方向的速度</param>
        /// <param name="direction">方向</param>
        /// <param name="velocityLimit">速度限制</param>
        /// <param name="accel">加速度</param>
        /// <param name="turnAccel">转向加速度</param>
        /// <param name="slowDownPercent">减速系数</param>
        public static void Movement_SimpleOneLine(ref float velocity, int direction, float velocityLimit, float accel, float turnAccel, float slowDownPercent)
        {
            if (Math.Abs(velocity) > velocityLimit)
                velocity *= slowDownPercent;
            else
            {
                velocity += direction * (Math.Sign(velocity) == direction ? accel : turnAccel);
                if (Math.Abs(velocity) > velocityLimit)
                    velocity = direction * velocityLimit;
            }
        }

        /// <summary>
        /// 简易NPC运动，控制单个方向上的运动，做匀加速和匀减速运动
        /// </summary>
        /// <param name="velocity">输入的单个方向的速度</param>
        /// <param name="currentDistance">当前的距离</param>
        /// <param name="direction">方向</param>
        /// <param name="velocityLimit">速度限制</param>
        /// <param name="distanceLimit">距离限制</param>
        /// <param name="accel">加速度</param>
        /// <param name="turnAccel">转向加速度</param>
        /// <param name="slowDownPercent">减速系数</param>
        public static void Movement_SimpleOneLine_Limit(ref float velocity, float currentDistance, int direction, float velocityLimit
            , float distanceLimit, float accel, float turnAccel, float slowDownPercent)
        {
            if (currentDistance > distanceLimit)
                Movement_SimpleOneLine(ref velocity, direction, velocityLimit, accel, turnAccel, slowDownPercent);
            else
                velocity *= slowDownPercent;
        }

        /// <summary>
        /// 原版函数TargetClosest的重写/变体，增加了一个参数可以让NPC忽略某些玩家<br></br>
        /// </summary>
        /// <param name="npc"></param>
        /// <param name="faceTarget"></param>
        /// <param name="indexes"></param>
        public static void TargetCloestIgnoreIndex(NPC npc, bool faceTarget = false, params List<int> indexes)
        {
            float minDist = float.MaxValue;
            int targetPlayer = -1;
            int tankProjectile = -1;
            Vector2 npcCenter = npc.Center;

            void UpdateDirection(Vector2 targetCenter)
            {
                npc.direction = targetCenter.X < npcCenter.X ? -1 : 1;
                npc.directionY = targetCenter.Y < npcCenter.Y ? -1 : 1;
            }

            foreach (Player player in Main.ActivePlayers)
            {
                if (player.dead || player.ghost || indexes.Contains(player.whoAmI))
                    continue;

                Vector2 playerCenter = player.Center;
                float distToPlr = Math.Abs(playerCenter.X - npcCenter.X) + Math.Abs(playerCenter.Y - npcCenter.Y);
                float dist = distToPlr - player.aggro;

                if (player.npcTypeNoAggro[npc.type] && npc.direction != 0)
                    dist += 1000f;

                //更新目标
                if (dist < minDist)
                {
                    minDist = dist;
                    targetPlayer = player.whoAmI;
                    npc.target = targetPlayer;
                    tankProjectile = -1;
                }

                //检查tankPet
                if (player.tankPet >= 0 && !player.npcTypeNoAggro[npc.type])
                {
                    Projectile tankProj = Main.projectile[player.tankPet];
                    Vector2 tankCenter = tankProj.Center;
                    float tankDistance = Math.Abs(tankCenter.X - npcCenter.X) + Math.Abs(tankCenter.Y - npcCenter.Y);
                    float tankPriority = tankDistance - 200f;

                    if (tankPriority < minDist && tankPriority < 200f && Collision.CanHit(npcCenter, 1, 1, tankCenter, 1, 1))
                        tankProjectile = player.tankPet;
                }
            }

            //处理tankPet目标
            if (tankProjectile >= 0)
            {
                Projectile tankProj = Main.projectile[tankProjectile];
                npc.targetRect = new Rectangle((int)tankProj.position.X, (int)tankProj.position.Y, tankProj.width, tankProj.height);
                UpdateDirection(tankProj.Center);
            }
            //处理玩家目标
            else
            {
                if (targetPlayer < 0 || targetPlayer >= 255)
                    targetPlayer = 0;

                npc.target = targetPlayer;
                Player target = Main.player[targetPlayer];
                npc.targetRect = new Rectangle((int)target.position.X, (int)target.position.Y, target.width, target.height);

                // 检查是否需要面向目标
                bool shouldFaceTarget = faceTarget;
                if (target.dead || (target.npcTypeNoAggro[npc.type] && npc.direction != 0))
                    shouldFaceTarget = false;

                if (shouldFaceTarget)
                {
                    bool oldTargetValid = npc.oldTarget is >= 0 and <= 254;
                    bool lowAggroNoAnim = target.itemAnimation == 0 && target.aggro < 0;
                    bool notBoss = !npc.boss;

                    if (!(lowAggroNoAnim && oldTargetValid && notBoss))
                        UpdateDirection(target.Center);
                }
            }

            if (npc.confused)
                npc.direction *= -1;

            if ((npc.direction != npc.oldDirection || npc.directionY != npc.oldDirectionY || npc.target != npc.oldTarget) && !npc.collideX && !npc.collideY)
                npc.netUpdate = true;
        }

        /// <summary>
        /// 返回NPC的索引，如果没找到则返回-1
        /// </summary>
        /// <param name="npcType"></param>
        /// <returns></returns>
        [DebuggerHidden]
        public static int GetNPCByType(int npcType)
        {
            int index = -1;
            for (int i = 0; i < Main.maxNPCs; i++)
            {
                NPC npc = Main.npc[i];
                if (npc.active && npc.type == npcType)
                {
                    index = i;
                    break;
                }
            }

            return index;
        }

        public static bool GetJourneyModeStrangth(out float journeyScale, out NPCStrengthHelper nPCStrengthHelper)
        {
            if (!Main.GameModeInfo.IsJourneyMode) //从源码里抄过来的，只能说旅途模式写的什么B玩意
            {
                journeyScale = 1f;
                nPCStrengthHelper = default;
                return false;
            }

            journeyScale = 1f;
            CreativePowers.DifficultySliderPower power = CreativePowerManager.Instance.GetPower<CreativePowers.DifficultySliderPower>();
            if (power != null && power.GetIsUnlocked())
                journeyScale = power.StrengthMultiplierToGiveNPCs;

            nPCStrengthHelper = new NPCStrengthHelper(Main.GameModeInfo, journeyScale, Main.getGoodWorld);
            return true;
        }

        /// <summary>
        /// 设置不同难度下NPC的伤害
        /// </summary>
        /// <param name="npc"></param>
        /// <param name="expert"></param>
        /// <param name="master"></param>
        /// <param name="ftw"></param>
        /// <param name="zenith"></param>
        public static void InitDamage(this NPC npc, int expert, int master, int ftw, int zenith = -1)
        {
            npc.damage = expert;
            if (Main.masterMode)
                npc.damage = master;

            if (Main.getGoodWorld)
                npc.damage = ftw;

            if (Main.zenithWorld)
                npc.damage = zenith == -1 ? ftw : zenith;
        }

        /// <summary>
        /// 设置不同难度下NPC的伤害
        /// </summary>
        /// <param name="npc"></param>
        /// <param name="expert"></param>
        /// <param name="master"></param>
        /// <param name="ftw"></param>
        /// <param name="zenith"></param>
        public static void InitDefence(this NPC npc, int expert, int master, int ftw, int zenith = -1)
        {
            npc.defense = expert;
            if (Main.masterMode)
                npc.defense = master;

            if (Main.getGoodWorld)
                npc.defense = ftw;

            if (Main.zenithWorld)
                npc.defense = zenith == -1 ? ftw : zenith;
        }

        /// <summary>
        /// 设置不同难度下NPC的血量
        /// </summary>
        /// <param name="npc"></param>
        /// <param name="expert"></param>
        /// <param name="master"></param>
        /// <param name="ftw"></param>
        /// <param name="zenith"></param>
        public static void InitLifeMax(this NPC npc, int numPlayers, int expertBase, int expertAdd, int masterBase, int masterAdd, int ftwBase, int ftwAdd, int zenithBase = -1, int zenithAdd = -1)
        {
            npc.lifeMax = expertBase + numPlayers * expertAdd;
            if (Main.masterMode)
                npc.lifeMax = masterBase + numPlayers * masterAdd;

            if (Main.getGoodWorld)
                npc.lifeMax = ftwBase + numPlayers * ftwAdd;

            if (Main.zenithWorld)
            {
                if (zenithBase == -1)
                    zenithBase = ftwBase;
                if (zenithAdd == -1)
                    zenithAdd = ftwAdd;

                npc.lifeMax = zenithBase + numPlayers * zenithAdd;
            }
        }

        /// <summary>
        /// 找到同类型并且相同target的NPC，输出一共多少个和自身位置<br></br>
        /// </summary>
        /// <typeparam name="T"></typeparam>
        /// <param name="index"></param>
        /// <param name="totalIndexesInGroup"></param>
        [DebuggerHidden]
        public static void GetMyNpcIndexWithModNPC<T>(NPC n, out int index, out int totalIndexesInGroup) where T : ModNPC
        {
            index = 0;
            totalIndexesInGroup = 0;
            for (int i = 0; i < Main.maxNPCs; i++)
            {
                NPC npc = Main.npc[i];
                if (npc.active && npc.target == n.target && npc.ModNPC is T)
                {
                    if (n.whoAmI > i)
                        index++;

                    totalIndexesInGroup++;
                }
            }
        }

        /// <summary>
        /// 根据NPC与目标的位置关系快速设置<br></br>
        /// <see cref="NPC.spriteDirection"/><br></br>
        /// <see cref="NPC.directionY"/><br></br>
        /// <see cref="Entity.direction"/>
        /// </summary>
        /// <param name="npc"></param>
        public static void QuickSetDirection(this NPC npc)
        {
            Player p = Main.player[npc.target];

            npc.direction = npc.spriteDirection = p.Center.X > npc.Center.X ? 1 : -1;
            npc.directionY = p.Center.Y > npc.Center.Y ? 1 : -1;
        }

        public enum NPCTrailingMode
        {
            OnlyPosition = 1,
            RecordAll = 3,
        }

        public static void QuickTrailSets(this NPC npc, NPCTrailingMode trailingMode, int trailCacheLength)
        {
            NPCID.Sets.TrailingMode[npc.type] = (int)trailingMode;
            NPCID.Sets.TrailCacheLength[npc.type] = trailCacheLength;
        }

        public static int GetProjDamage(int normalDamage, int expertDamage, int masterDamage)
        {
            return ScaleValueForDiffMode(normalDamage / 2, expertDamage / 4, masterDamage / 6, masterDamage / 6);
        }

        /// <summary>
        /// 修复 tModLoader 的 <see cref="Projectile.NewProjectile(Terraria.DataStructures.IEntitySource, Vector2, Vector2, int, int, float, int, float, float, float)"/>
        /// 只在 <c>Owner == Main.myPlayer</c> 时才写入 <c>ai[]</c> 的行为：<br/>
        /// 专用服上 <c>Main.myPlayer == 255</c>，当 NPC/Boss 弹幕以具体玩家索引（如 <c>npc.target</c>）为 owner 生成时，
        /// 服务端不会写入 ai，导致依赖 ai（如靠 <c>ai[1]</c> 找 Boss）的弹幕一帧自杀、或参数全为 0。<br/>
        /// 这里无条件补写 ai 并在服务端重同步，从而保留 “owner=目标玩家” 语义（供 <c>Owner.Center</c> 类弹幕使用）的同时让 ai 生效。
        /// </summary>
        private static void ForceApplyAiAndSync(int projIndex, int owner, float ai0, float ai1, float ai2)
        {
            // owner == -1 会被 NewProjectile 转成 Main.myPlayer，此时 ai 已由原版正确写入，无需补写。
            if (owner == -1 || owner == Main.myPlayer)
                return;
            if (projIndex < 0 || projIndex >= Main.maxProjectiles)
                return;

            Projectile proj = Main.projectile[projIndex];
            if (!proj.active)
                return;

            proj.ai[0] = ai0;
            proj.ai[1] = ai1;
            proj.ai[2] = ai2;

            if (Main.netMode == NetmodeID.Server)
                NetMessage.SendData(MessageID.SyncProjectile, -1, -1, null, projIndex);
        }

        [DebuggerHidden]
        public static int NewProjectileInAI(this NPC npc, Vector2 position, Vector2 velocity, int type, int damage, float knockBack, int owner = -1, float ai0 = 0, float ai1 = 0, float ai2 = 0)
        {
            int p = Projectile.NewProjectile(npc.GetSource_FromAI(), position, velocity, type, damage, knockBack, owner, ai0, ai1, ai2);
            ForceApplyAiAndSync(p, owner, ai0, ai1, ai2);
            return p;
        }

        [DebuggerHidden]
        public static int NewProjectileInAI<T>(this NPC npc, Vector2 position, Vector2 velocity, int damage, float knockBack, int owner = -1, float ai0 = 0, float ai1 = 0, float ai2 = 0)
            where T : ModProjectile
        {
            int p = Projectile.NewProjectile(npc.GetSource_FromAI(), position, velocity, ModContent.ProjectileType<T>(), damage, knockBack, owner, ai0, ai1, ai2);
            ForceApplyAiAndSync(p, owner, ai0, ai1, ai2);
            return p;
        }

        /// <summary>
        /// 仅权威端从 NPC AI 生成弹幕；客户端返回 -1，避免多人重复生成。
        /// </summary>
        [DebuggerHidden]
        public static int NewProjectileInAI_Server(this NPC npc, Vector2 position, Vector2 velocity, int type, int damage, float knockBack, int owner = -1, float ai0 = 0, float ai1 = 0, float ai2 = 0)
        {
            if (Helper.IsClient)
            {
                return -1;
            }

            return npc.NewProjectileInAI(position, velocity, type, damage, knockBack, owner, ai0, ai1, ai2);
        }

        [DebuggerHidden]
        public static int NewProjectileInAI_Server<T>(this NPC npc, Vector2 position, Vector2 velocity, int damage, float knockBack, int owner = -1, float ai0 = 0, float ai1 = 0, float ai2 = 0)
            where T : ModProjectile
        {
            if (Helper.IsClient)
            {
                return -1;
            }

            return npc.NewProjectileInAI<T>(position, velocity, damage, knockBack, owner, ai0, ai1, ai2);
        }

        [DebuggerHidden]
        public static Projectile NewProjectileDirectInAI(this NPC npc, Vector2 position, Vector2 velocity, int type, int damage, float knockBack, int owner = -1, float ai0 = 0, float ai1 = 0, float ai2 = 0)
        {
            Projectile p = Projectile.NewProjectileDirect(npc.GetSource_FromAI(), position, velocity, type, damage, knockBack, owner, ai0, ai1, ai2);
            ForceApplyAiAndSync(p?.whoAmI ?? -1, owner, ai0, ai1, ai2);
            return p;
        }

        [DebuggerHidden]
        public static Projectile NewProjectileDirectInAI<T>(this NPC npc, Vector2 position, Vector2 velocity, int damage, float knockBack, int owner = -1, float ai0 = 0, float ai1 = 0, float ai2 = 0)
            where T : ModProjectile
        {
            Projectile p = Projectile.NewProjectileDirect(npc.GetSource_FromAI(), position, velocity, ModContent.ProjectileType<T>(), damage, knockBack, owner, ai0, ai1, ai2);
            ForceApplyAiAndSync(p?.whoAmI ?? -1, owner, ai0, ai1, ai2);
            return p;
        }

        /// <summary>
        /// 仅权威端从 NPC AI 直接生成弹幕；客户端返回 null，避免多人重复生成。
        /// </summary>
        [DebuggerHidden]
        public static Projectile NewProjectileDirectInAI_Server(this NPC npc, Vector2 position, Vector2 velocity, int type, int damage, float knockBack, int owner = -1, float ai0 = 0, float ai1 = 0, float ai2 = 0)
        {
            if (Helper.IsClient)
            {
                return null;
            }

            return npc.NewProjectileDirectInAI(position, velocity, type, damage, knockBack, owner, ai0, ai1, ai2);
        }

        [DebuggerHidden]
        public static Projectile NewProjectileDirectInAI_Server<T>(this NPC npc, Vector2 position, Vector2 velocity, int damage, float knockBack, int owner = -1, float ai0 = 0, float ai1 = 0, float ai2 = 0)
            where T : ModProjectile
        {
            if (Helper.IsClient)
            {
                return null;
            }

            return npc.NewProjectileDirectInAI<T>(position, velocity, damage, knockBack, owner, ai0, ai1, ai2);
        }

        /// <summary>
        /// 仅权威端从 NPC AI 生成 NPC；客户端返回 -1，避免多人重复生成。
        /// </summary>
        [DebuggerHidden]
        public static int NewNpcInAI_Server(this NPC npc, Vector2 center, int type, int start = 0, float ai0 = 0, float ai1 = 0, float ai2 = 0, float ai3 = 0, int target = 255)
        {
            if (Helper.IsClient)
            {
                return -1;
            }

            return NPC.NewNPC(npc.GetSource_FromAI(), (int)center.X, (int)center.Y, type, start, ai0, ai1, ai2, ai3, target);
        }

        [DebuggerHidden]
        public static int NewNpcInAI_Server<T>(this NPC npc, Vector2 center, int start = 0, float ai0 = 0, float ai1 = 0, float ai2 = 0, float ai3 = 0, int target = 255)
            where T : ModNPC
        {
            return npc.NewNpcInAI_Server(center, ModContent.NPCType<T>(), start, ai0, ai1, ai2, ai3, target);
        }

        public static void InitOldPosCache(this NPC npc, int trailCount, bool useCenter = true)
        {
            if (npc.oldPos.Length != trailCount)
                npc.oldPos = new Vector2[trailCount];

            Vector2 pos = npc.position;
            if (useCenter)
                pos = npc.Center;
            for (int i = 0; i < trailCount; i++)
            {
                npc.oldPos[i] = pos;
            }
        }

        public static void InitOldRotCache(this NPC npc, int trailCount)
        {
            if (npc.oldRot.Length != trailCount)
                npc.oldRot = new float[trailCount];

            for (int i = 0; i < trailCount; i++)
            {
                npc.oldRot[i] = npc.rotation;
            }
        }

        public static void UpdateOldPosCache(this NPC npc, bool useCenter = true, bool addVelocity = true)
        {
            for (int i = 0; i < npc.oldPos.Length - 1; i++)
                npc.oldPos[i] = npc.oldPos[i + 1];
            npc.oldPos[^1] = (useCenter ? npc.Center : npc.position) + (addVelocity ? npc.velocity : Vector2.Zero);
        }

        public static void UpdateOldRotCache(this NPC npc)
        {
            for (int i = 0; i < npc.oldRot.Length - 1; i++)
                npc.oldRot[i] = npc.oldRot[i + 1];
            npc.oldRot[^1] = npc.rotation;
        }

        public static void LoadGore(this ModNPC modnpc, int count)
        {
            for (int i = 0; i < count; i++)
                GoreLoader.AddGoreFromTexture<SimpleModGore>(modnpc.Mod, modnpc.Texture + "_Gore" + i);
        }

        public static void SpawnGore(this ModNPC modnpc, int count, float speed = 1)
        {
            for (int i = 0; i < count; i++)
                Gore.NewGoreDirect(modnpc.NPC.GetSource_Death()
                    , Main.rand.NextVector2FromRectangle(modnpc.NPC.Hitbox)
                    , Main.rand.NextVector2Circular(speed, speed), modnpc.Mod.Find<ModGore>(modnpc.Name + "_Gore" + i).Type);
        }

        public static void StartHitLimitChallenge(int hitLimit, Action onFail)
        {
            foreach (var p in Main.ActivePlayers)
            {
                if (p.TryGetModPlayer(out CoralitePlayer cp))
                    cp.StartChallenge(hitLimit, onFail);
            }
        }

        /// <summary>
        /// 返回<see cref="true"/>表示有超过限制的东西。
        /// </summary>
        /// <param name="weaponDamage"></param>
        /// <param name="Rarity"></param>
        /// <returns></returns>
        public static bool WeaponLimitChallenge(int weaponDamage, int Rarity)
        {
            foreach (var p in Main.ActivePlayers)
            {
                for (int i = 0; i < 59; i++)
                {
                    if (i >= 50 && i <= 53)
                        continue;
                    Item item = p.inventory[i];
                    if (CheckItemLimit(p, item, weaponDamage, Rarity, -1))
                        return true;
                }
            }

            return false;

        }

        public static bool ArmorLimitChallenge(int defence, int Rarity)
        {
            foreach (var p in Main.ActivePlayers)
            {
                for (int i = 0; i < 10; i++)
                {
                    Item item = p.armor[i];
                    if (CheckItemLimit(p, item, -1, Rarity, defence))
                        return true;
                }
            }

            return false;
        }

        public static bool CheckItemLimit(Player p, Item i, int weaponDamage, int weaponRarity, int defenct)
        {
            if (i.IsAir)
                return false;

            if (weaponDamage > 0 && i.damage > 0)
            {
                if (p.GetWeaponDamage(i) > weaponDamage)
                    return true;
                if (i.rare == ItemRarityID.Expert || i.rare > weaponRarity)
                    return true;
            }

            if (defenct > 0)
            {
                if (i.rare == ItemRarityID.Expert || i.rare > weaponRarity)
                    return true;
                if (i.defense > defenct)
                    return true;
            }

            return false;
        }

        /// <summary>
        /// 渐进追踪
        /// </summary>
        /// <param name="npc"></param>
        /// <param name="aimPos"></param>
        /// <param name="chaseSpeed"></param>
        /// <param name="numerator"></param>
        /// <param name="denominator"></param>
        public static void ChaseGradually(this NPC npc, Vector2 aimPos, float chaseSpeed, float numerator, float denominator)
        {
            Vector2 center = npc.Center;
            Vector2 dir = aimPos - center;
            float length = dir.Length();
            if (length == 0)
            {
                length = 0.001f;
            }
            //if (length < 100f)
            //    chaseSpeed = 35f;

            length = chaseSpeed / length;
            dir *= length;
            npc.velocity = ((npc.velocity * numerator) + dir) / denominator;
        }
    }
}
