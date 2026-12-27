using Coralite.Content.GlobalNPCs;
using Coralite.Content.GlobalProjectiles;
using Coralite.Content.Items.LandOfTheLustrousSeries;
using Coralite.Core.Loaders;
using Microsoft.Xna.Framework.Graphics;
using System;
using System.Collections.Generic;
using System.Diagnostics;
using Terraria;
using Terraria.GameContent;
using Terraria.ID;

namespace Coralite.Helpers
{
    public static partial class Helper
    {
        /// <summary>
        /// 弹幕的微光反弹，如果向下就反转Y方向速度
        /// </summary>
        /// <param name="projectile"></param>
        public static void ShimmerReflect(this Projectile projectile)
        {
            if (projectile.shimmerWet && projectile.velocity.Y > 0)
                projectile.velocity.Y *= -1;
        }

        /// <summary>
        /// 缓慢微光反弹
        /// </summary>
        /// <param name="projectile"></param>
        /// <param name="maxY">一般填负的</param>
        /// <param name="addY">一般填负的</param>
        public static void ShimmerGoesUp(this Projectile projectile, float maxY, float addY)
        {
            if (projectile.shimmerWet && projectile.velocity.Y > maxY)
            {
                projectile.velocity.Y += addY;
            }
        }

        /// <summary>
        /// 弹幕撞墙反弹，一般在<see cref="ModProjectile.OnTileCollide(Vector2)"/>中调用<br></br>
        /// 自带设置<see cref="Projectile.netUpdate"/>
        /// </summary>
        /// <param name="projectile"></param>
        /// <param name="oldVelocity"></param>
        /// <param name="xMul">反弹后x方向的速度倍率</param>
        /// <param name="yMul">反弹后y方向的速度倍率</param>
        public static void TileReflect(this Projectile projectile, Vector2 oldVelocity, float xMul, float yMul)
        {
            projectile.netUpdate = true;
            //简易撞墙反弹
            float newVelX = Math.Abs(projectile.velocity.X);
            float newVelY = Math.Abs(projectile.velocity.Y);
            float oldVelX = Math.Abs(oldVelocity.X);
            float oldVelY = Math.Abs(oldVelocity.Y);

            bool x = oldVelX > newVelX;
            bool y = oldVelY > newVelY;

            if (x)
                projectile.velocity.X = -MathF.Sign(oldVelocity.X) * oldVelX * xMul;
            if (y)
                projectile.velocity.Y = -MathF.Sign(oldVelocity.Y) * oldVelY * yMul;

            //projectile.position += projectile.velocity;
        }

        /// <summary>
        /// 弹幕撞墙反弹，一般在<see cref="ModProjectile.OnTileCollide(Vector2)"/>中调用<br></br>
        /// 自带设置<see cref="Projectile.netUpdate"/>
        /// </summary>
        /// <param name="projectile"></param>
        /// <param name="oldVelocity"></param>
        /// <param name="mul">反弹后两个方向方向的速度倍率</param>
        /// <param name="yMul">反弹后y方向的速度倍率</param>
        public static void TileReflect(this Projectile projectile, Vector2 oldVelocity, float mul)
           => TileReflect(projectile, oldVelocity, mul, mul);

        /// <summary>
        /// 自动追踪最近敌人的弹幕
        /// </summary>
        /// <param name="projectile">弹幕</param>
        /// <param name="offset">追踪力度</param>
        /// <param name="chasingSpeed">追踪速度</param>
        /// <param name="distanceMax">最大追踪距离</param>
        [DebuggerHidden]
        public static bool AutomaticTracking(Projectile projectile, float offset, float chasingSpeed = 0, float distanceMax = 1000f)
        {
            NPC target = FindClosestEnemy(projectile.Center, distanceMax, (n) =>
            {
                return n.CanBeChasedBy() &&
                !n.dontTakeDamage && Collision.CanHitLine(projectile.Center, 1, 1, n.Center, 1, 1);
            });

            //原本的弹幕速度加上一个弹幕位置指向NPC位置的向量
            if (target != null)
            {
                Vector2 plrToTheNearestNPC = Vector2.Normalize(target.Center - projectile.Center);
                float originSpeed = projectile.velocity.Length();
                projectile.velocity += plrToTheNearestNPC * offset;
                projectile.velocity = Vector2.Normalize(projectile.velocity) * (chasingSpeed == 0 ? originSpeed : chasingSpeed);
                return true;
            }
            return false;
        }

        /// <summary>
        /// 发射朝向最近敌人的弹幕
        /// 建议只触发一次，不然会变成超强效果的追踪
        /// </summary>
        /// <param name="projectile">弹幕</param>
        /// <param name="speed">速度</param>
        /// <param name="distanceMax">最大瞄准距离</param>
        [DebuggerHidden]
        public static void AimingTheNearestNPC(Projectile projectile, float speed, float distanceMax = 1000f)
        {
            NPC target = FindClosestEnemy(projectile.Center, distanceMax, (n) =>
            {
                return n.CanBeChasedBy() &&
                !n.dontTakeDamage && Collision.CanHitLine(projectile.Center, 1, 1, n.Center, 1, 1);
            });
            if (target != null)
                projectile.velocity = Vector2.Normalize(target.Center - projectile.Center) * speed;
        }

        /// <summary>
        /// 找到距离弹幕最近的敌人
        /// </summary>
        /// <param name="position"></param>
        /// <param name="maxDistance"></param>
        /// <param name="predicate"></param>
        /// <returns></returns>
        [DebuggerHidden]
        public static NPC FindClosestEnemy(Vector2 position, float maxDistance, Func<NPC, bool> predicate)
        {
            float maxDis = maxDistance;
            NPC target = null;

            foreach (var npc in Main.ActiveNPCs)
            {
                if (npc.friendly)
                    continue;

                float dis = Vector2.Distance(position, npc.Center);
                if (dis < maxDis && predicate(npc))
                {
                    maxDis = dis;
                    target = npc;
                }
            }
            return target;
        }

        [DebuggerHidden]
        public static bool TryFindClosestEnemy(Vector2 position, float maxDistance, Func<NPC, bool> predicate, out NPC target)
        {
            float maxDis = maxDistance;
            target = null;

            foreach (var npc in Main.ActiveNPCs)
            {
                if (!npc.friendly)
                {
                    float dis = Vector2.Distance(position, npc.Center);
                    if (dis < maxDis && predicate(npc))
                    {
                        maxDis = dis;
                        target = npc;
                    }

                }
            }

            if (target == null)
                return false;

            return true;
        }

        /// <summary>
        /// 找到同类弹幕并知道自己是第几个弹幕
        /// </summary>
        /// <param name="projType"></param>
        /// <param name="whoAmI"></param>
        /// <param name="owner"></param>
        /// <param name="index"></param>
        /// <param name="totalIndexesInGroup"></param>
        [DebuggerHidden]
        public static void GetMyProjIndexWithSameType(int projType, int whoAmI, int owner, out int index, out int totalIndexesInGroup)
        {
            index = 0;
            totalIndexesInGroup = 0;
            foreach (var projectile in Main.ActiveProjectiles)
            {
                if (projectile.owner == owner && projectile.type == projType)
                {
                    if (whoAmI > projectile.whoAmI)
                        index++;

                    totalIndexesInGroup++;
                }
            }
        }

        /// <summary>
        /// 获取自身是第几个召唤物弹幕
        /// </summary>
        /// <param name="Projectile"></param>
        /// <param name="index"></param>
        /// <param name="totalIndexesInGroup"></param>
        [DebuggerHidden]
        public static void GetMyGroupIndexAndFillBlackList(this Projectile Projectile, out int index, out int totalIndexesInGroup)
        {
            index = 0;
            totalIndexesInGroup = 0;
            foreach (var p in Main.ActiveProjectiles)
            {
                if (p.owner == Projectile.owner && p.type == Projectile.type)
                {
                    if (Projectile.whoAmI > p.whoAmI)
                        index++;

                    totalIndexesInGroup++;
                }
            }
        }

        /// <summary>
        /// 召唤物获取目标NPC的索引
        /// </summary>
        /// <param name="Projectile"></param>
        /// <param name="skipBodyCheck"></param>
        /// <returns></returns>
        public static int MinionFindTarget(this Projectile Projectile, bool skipBodyCheck = false, bool skipBossCheck = false, float maxChaseLength = 1000f)
        {
            Vector2 ownerCenter = Main.player[Projectile.owner].Center;
            int result = -1;
            float num = -1f;
            //如果有锁定的NPC那么就用锁定的，没有或不符合条件在从所有NPC里寻找
            NPC ownerMinionAttackTargetNPC = Projectile.OwnerMinionAttackTargetNPC;
            if (ownerMinionAttackTargetNPC != null && ownerMinionAttackTargetNPC.CanBeChasedBy(Projectile))
            {
                bool flag = true;
                if (!skipBossCheck && !ownerMinionAttackTargetNPC.boss)
                    flag = false;

                if (ownerMinionAttackTargetNPC.Distance(ownerCenter) > maxChaseLength)
                    flag = false;

                if (!skipBodyCheck && !Projectile.CanHitWithOwnBody(ownerMinionAttackTargetNPC))
                    flag = false;

                if (flag)
                    return ownerMinionAttackTargetNPC.whoAmI;
            }

            foreach (var nPC in Main.ActiveNPCs)
            {
                if (nPC.CanBeChasedBy(Projectile))
                {
                    float npcDistance2Owner = nPC.Distance(ownerCenter);
                    if (npcDistance2Owner <= maxChaseLength && (npcDistance2Owner <= num || num == -1f) && (skipBodyCheck || Projectile.CanHitWithOwnBody(nPC)))
                    {
                        num = npcDistance2Owner;
                        result = nPC.whoAmI;
                    }
                }
            }

            return result;
        }


        public static bool GetProjectile(int projType, int index, out Projectile p)
        {
            if (Main.projectile.IndexInRange(index))
            {
                Projectile proj = Main.projectile[index];
                if (proj.active && proj.type == projType)
                {
                    p = proj;
                    return true;
                }
            }

            p = null;
            return false;
        }

        public static bool GetProjectile<T>(int index, out Projectile p) where T : ModProjectile
        {
            if (Main.projectile.IndexInRange(index))
            {
                Projectile proj = Main.projectile[index];
                if (proj.active && proj.type == ModContent.ProjectileType<T>())
                {
                    p = proj;
                    return true;
                }
            }

            p = null;
            return false;
        }

        [DebuggerHidden]
        public static void GetMyProjIndexWithModProj<T>(Projectile Projectile, out int index, out int totalIndexesInGroup) where T : ModProjectile
        {
            GetMyProjIndexWithSameType(ModContent.ProjectileType<T>(), Projectile.whoAmI, Projectile.owner, out index, out totalIndexesInGroup);
        }

        /// <summary>
        /// 非常正常的更新弹幕的帧，从0到最大之间循环
        /// </summary>
        /// <param name="proj"></param>
        /// <param name="frameCountMax"></param>
        /// <param name="frameMax"></param>
        public static void UpdateFrameNormally(this Projectile proj, int frameCountMax, int frameMax, bool pingpong = false, int resetTo = 0)
        {
            if (pingpong)
            {
                if (proj.frameCounter > 0)
                {
                    if (++proj.frameCounter > frameCountMax + 1)
                    {
                        proj.frameCounter = 1;
                        if (++proj.frame > frameMax)
                            proj.frameCounter = -1;
                    }
                }
                else
                {
                    if (--proj.frameCounter < -(frameCountMax + 1))
                    {
                        proj.frameCounter = -1;
                        if (--proj.frame < 1)
                            proj.frameCounter = 1;
                    }
                }

                return;
            }

            if (++proj.frameCounter > frameCountMax)
            {
                proj.frameCounter = 0;
                if (++proj.frame > frameMax)
                    proj.frame = resetTo;
            }
        }

        /// <summary>
        /// 渐进追踪
        /// </summary>
        /// <param name="Projectile"></param>
        /// <param name="aimPos"></param>
        /// <param name="chaseSpeed"></param>
        /// <param name="numerator"></param>
        /// <param name="denominator"></param>
        public static void ChaseGradually(this Projectile Projectile, Vector2 aimPos, float chaseSpeed, float numerator, float denominator)
        {
            Vector2 center = Projectile.Center;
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
            Projectile.velocity = ((Projectile.velocity * numerator) + dir) / denominator;
        }

        /// <summary>
        /// 使用一个变量来获取对应npc数组中的NPC
        /// </summary>
        /// <param name="index"></param>
        /// <param name="npcType"></param>
        /// <param name="owner"></param>
        /// <param name="notExistAction"></param>
        /// <returns></returns>
        public static bool GetNPCOwner(this float index, int npcType, out NPC owner, Action notExistAction = null)
        {
            if (!Main.npc.IndexInRange((int)index))
            {
                notExistAction?.Invoke();
                owner = null;
                return false;
            }

            NPC npc = Main.npc[(int)index];
            if (!npc.active || npc.type != npcType)
            {
                notExistAction?.Invoke();
                owner = null;
                return false;
            }

            owner = npc;
            return true;
        }

        public static bool GetNPCOwner(this int index, out NPC owner, Action notExistAction = null)
        {
            if (!Main.npc.IndexInRange(index))
            {
                notExistAction?.Invoke();
                owner = null;
                return false;
            }

            NPC npc = Main.npc[index];
            if (!npc.active)
            {
                notExistAction?.Invoke();
                owner = null;
                return false;
            }

            owner = npc;
            return true;
        }

        public static bool GetNPCOwner(this float index, out NPC owner, Action notExistAction = null)
           => GetNPCOwner((int)index, out owner, notExistAction);

        public static bool GetNPCOwner<T>(this float index, out NPC owner, Action notExistAction = null) where T : ModNPC
        {
            if (!Main.npc.IndexInRange((int)index))
            {
                notExistAction?.Invoke();
                owner = null;
                return false;
            }

            NPC npc = Main.npc[(int)index];
            if (!npc.active || npc.type != ModContent.NPCType<T>())
            {
                notExistAction?.Invoke();
                owner = null;
                return false;
            }

            owner = npc;
            return true;
        }

        public static bool GetNPCOwner<T>(this int index, out NPC owner, Action notExistAction = null) where T : ModNPC
           => GetNPCOwner<T>((float)index, out owner, notExistAction);



        public static bool GetProjectileOwner(this int index, out Projectile owner, Action notExistAction = null)
        {
            if (!Main.projectile.IndexInRange(index))
            {
                notExistAction?.Invoke();
                owner = null;
                return false;
            }

            Projectile proj = Main.projectile[index];
            if (!proj.active)
            {
                notExistAction?.Invoke();
                owner = null;
                return false;
            }

            owner = proj;
            return true;
        }

        public static bool GetProjectileOwner(this float index, out Projectile owner, Action notExistAction = null)
            => GetProjectileOwner((int)index, out owner, notExistAction);

        public static bool GetProjectileOwner<T>(this float index, out Projectile owner, Action notExistAction = null) where T : ModProjectile
        {
            if (!Main.projectile.IndexInRange((int)index))
            {
                notExistAction?.Invoke();
                owner = null;
                return false;
            }

            Projectile proj = Main.projectile[(int)index];
            if (!proj.active || proj.type != ModContent.ProjectileType<T>())
            {
                notExistAction?.Invoke();
                owner = null;
                return false;
            }

            owner = proj;
            return true;
        }

        public static bool GetProjectileOwner<T>(this int index, out Projectile owner, Action notExistAction = null) where T : ModProjectile
        {
            return GetProjectileOwner<T>((float)index, out owner, notExistAction);
        }


        /// <summary>
        /// 说是开始攻击，然鹅实际上是清空自身所有的本地NPC无敌帧
        /// </summary>
        /// <param name="Projectile"></param>
        public static void StartAttack(this Projectile Projectile)
        {
            for (int i = 0; i < Projectile.localNPCImmunity.Length; i++)
            {
                Projectile.localNPCImmunity[i] = 0;
            }
        }


        public static bool IsActiveAndHostile(this Projectile projectile) => projectile.active && projectile.hostile;

        /// <summary>
        /// 直接生成弹幕，默认仅在弹幕拥有者端生成弹幕
        /// </summary>
        /// <param name="projectile"></param>
        /// <param name="position"></param>
        /// <param name="velocity"></param>
        /// <param name="type"></param>
        /// <param name="damage"></param>
        /// <param name="knockback"></param>
        /// <param name="ai0"></param>
        /// <param name="ai1"></param>
        /// <param name="ai2"></param>
        /// <returns></returns>
        public static int NewProjectileFromThis(this Projectile projectile, Vector2 position, Vector2 velocity
            , int type, int damage, float knockback, float ai0 = 0, float ai1 = 0, float ai2 = 0)
        {
            if (projectile.IsOwnedByLocalPlayer())
                return Projectile.NewProjectile(projectile.GetSource_FromAI(), position, velocity, type, damage, knockback, projectile.owner, ai0, ai1, ai2);

            return -1;
        }

        /// <summary>
        /// 直接生成弹幕，默认仅在弹幕拥有者端生成弹幕
        /// </summary>
        /// <typeparam name="T"></typeparam>
        /// <param name="projectile"></param>
        /// <param name="position"></param>
        /// <param name="velocity"></param>
        /// <param name="damage"></param>
        /// <param name="knockback"></param>
        /// <param name="ai0"></param>
        /// <param name="ai1"></param>
        /// <param name="ai2"></param>
        /// <returns></returns>
        public static int NewProjectileFromThis<T>(this Projectile projectile, Vector2 position, Vector2 velocity
            , int damage, float knockback, float ai0 = 0, float ai1 = 0, float ai2 = 0) where T : ModProjectile
        {
            if (projectile.IsOwnedByLocalPlayer())
                return Projectile.NewProjectile(projectile.GetSource_FromAI(), position, velocity, ModContent.ProjectileType<T>(), damage, knockback, projectile.owner, ai0, ai1, ai2);

            return -1;
        }

        /// <summary>
        /// 检测玩家是否存活，存活的话就给buff并且让弹幕持续存在
        /// </summary>
        /// <param name="projectile"></param>
        /// <param name="buffType"></param>
        /// <returns></returns>
        public static bool CheckMinionOwnerActive(this Projectile projectile, int buffType)
        {
            Player owner = Main.player[projectile.owner];
            if (owner.dead || !owner.active)
            {
                owner.ClearBuff(buffType);
                return false;
            }

            if (owner.HasBuff(buffType))
                projectile.timeLeft = 2;

            return true;
        }

        /// <summary>
        /// 检测玩家是否存活，存活的话就给buff并且让弹幕持续存在
        /// </summary>
        /// <param name="projectile"></param>
        /// <param name="buffType"></param>
        /// <returns></returns>
        public static bool CheckMinionOwnerActive<T>(this Projectile projectile) where T : ModBuff
        {
            Player owner = Main.player[projectile.owner];
            if (owner.dead || !owner.active)
            {
                owner.ClearBuff(ModContent.BuffType<T>());
                return false;
            }

            if (owner.HasBuff(ModContent.BuffType<T>()))
                projectile.timeLeft = 2;

            return true;
        }

        public static void LoadGore(this ModProjectile modproj, int count)
        {
            for (int i = 0; i < count; i++)
                GoreLoader.AddGoreFromTexture<SimpleModGore>(modproj.Mod, modproj.Texture + "_Gore" + i);
        }

        public static void SpawnGore(this ModProjectile modproj, int count, float speed = 1, Func<Vector2> getVel = null)
        {
            for (int i = 0; i < count; i++)
            {
                Vector2 vel;
                if (getVel == null)
                    vel = NextVec2Dir() * speed;
                else
                    vel = getVel();

                Gore.NewGoreDirect(modproj.Projectile.GetSource_Death()
                    , Main.rand.NextVector2FromRectangle(modproj.Projectile.Hitbox)
                    , vel, modproj.Mod.Find<ModGore>(modproj.Name + "_Gore" + i).Type);
            }
        }

        /// <summary>
        /// 黏附到指定NPC上
        /// </summary>
        /// <param name="proj"></param>
        /// <param name="npc"></param>
        public static bool AttachToTarget(this Projectile proj, NPC npc)
        {
            if (proj.TryGetGlobalProjectile(out CoraliteGlobalProjectile cgp))
                cgp.IsAttached = true;
            if (npc.TryGetGlobalNPC(out CoraliteGlobalNPC cgnpc))
                return cgnpc.AddAttachProj(proj);

            return false;
        }

        /// <summary>
        /// 移除对指定NPC的黏附
        /// </summary>
        /// <param name="proj"></param>
        /// <param name="npc"></param>
        public static bool DeattachToTarget(this Projectile proj, NPC npc)
        {
            if (proj.TryGetGlobalProjectile(out CoraliteGlobalProjectile cgp))
                cgp.IsAttached = false;
            if (npc.TryGetGlobalNPC(out CoraliteGlobalNPC cgnpc))
                return cgnpc.RemoveAttachProj(proj);

            return false;
        }

        /// <summary>
        /// 弹幕下落
        /// </summary>
        /// <param name="proj"></param>
        public static void Falling(this Projectile proj, float maxY, float add)
        {
            if (maxY > 0)
            {
                if (proj.velocity.Y < maxY)
                    proj.velocity.Y += add;
            }
            else if (proj.velocity.Y > maxY)
                proj.velocity.Y += add;
        }

        /// <summary>
        /// 设置碰撞箱，通常在爆炸类弹幕中使用
        /// </summary>
        /// <param name="projectile"></param>
        /// <param name="x"></param>
        /// <param name="y"></param>
        public static void SetHitbox(this Projectile projectile, int x, int y = -1)
        {
            if (y == -1) y = x;
            projectile.position = projectile.Center;
            projectile.width = x;
            projectile.height = y;
            projectile.Center = projectile.position;
        }

        //--------------------------------------------------------------------------------------------
        //                                    以下是绘制相关部分
        //--------------------------------------------------------------------------------------------


        public enum TrailingMode
        {
            OnlyPosition = 0,
            RecordAll = 2,
            RecordAllAndSmooth = 3,
            RecordAllAndFollowPlayer = 4,
        }

        /// <summary>
        /// 快速设置拖尾相关数据
        /// </summary>
        /// <param name="trailingMode"></param>
        /// <param name="trailCacheLength"></param>
        public static void QuickTrailSets(int type, TrailingMode trailingMode, int trailCacheLength)
        {
            ProjectileID.Sets.TrailingMode[type] = (int)trailingMode;
            ProjectileID.Sets.TrailCacheLength[type] = trailCacheLength;
        }

        /// <summary>
        /// 快速设置拖尾相关数据
        /// </summary>
        /// <param name="trailingMode"></param>
        /// <param name="trailCacheLength"></param>
        public static void QuickTrailSets(this Projectile proj, TrailingMode trailingMode, int trailCacheLength)
            => QuickTrailSets(proj.type, trailingMode, trailCacheLength);

        public static void DrawShadowTrails(this Projectile projectile, Color drawColor, float maxAlpha, float alphaStep, int start, int howMany, int step, float extraRot = 0, float scale = -1)
        {
            Texture2D mainTex = TextureAssets.Projectile[projectile.type].Value;
            Vector2 toCenter = new(projectile.width / 2, projectile.height / 2);

            for (int i = start; i < howMany; i += step)
                Main.spriteBatch.Draw(mainTex, projectile.oldPos[i] + toCenter - Main.screenPosition, null,
                    drawColor * (maxAlpha - (i * alphaStep)), projectile.oldRot[i] + extraRot, mainTex.Size() / 2, scale == -1 ? projectile.scale : scale, 0, 0);
        }

        public static void DrawShadowTrailsSpriteEffect(this Projectile projectile, Color drawColor, float maxAlpha, float alphaStep, int start, int howMany, int step, float extraRot = 0, float scale = -1, SpriteEffects effect = SpriteEffects.None)
        {
            Texture2D mainTex = TextureAssets.Projectile[projectile.type].Value;
            Vector2 toCenter = new(projectile.width / 2, projectile.height / 2);

            for (int i = start; i < howMany; i += step)
                Main.spriteBatch.Draw(mainTex, projectile.oldPos[i] + toCenter - Main.screenPosition, null,
                    drawColor * (maxAlpha - (i * alphaStep)), projectile.oldRot[i] + extraRot, mainTex.Size() / 2, scale == -1 ? projectile.scale : scale, effect, 0);
        }

        /// <summary>
        /// 使用特殊帧矩形写法
        /// </summary>
        /// <param name="projectile"></param>
        /// <param name="drawColor"></param>
        /// <param name="maxAlpha"></param>
        /// <param name="alphaStep"></param>
        /// <param name="start"></param>
        /// <param name="howMany"></param>
        /// <param name="step"></param>
        /// <param name="frameBox"></param>
        /// <param name="extraRot"></param>
        /// <param name="scale"></param>
        /// <param name="effect"></param>
        public static void DrawShadowTrailsSpriteEffect(this Projectile projectile, Color drawColor, float maxAlpha, float alphaStep, int start, int howMany, int step, Rectangle frameBox, float extraRot = 0, float scale = -1, SpriteEffects effect = SpriteEffects.None)
        {
            Texture2D mainTex = projectile.GetTextureValue();
            Vector2 toCenter = new(projectile.width / 2, projectile.height / 2);
            Rectangle r = mainTex.Frame(frameBox.Width, frameBox.Height, frameBox.X, frameBox.Y);

            for (int i = start; i < howMany; i += step)
                Main.spriteBatch.Draw(mainTex, projectile.oldPos[i] + toCenter - Main.screenPosition, r,
                    drawColor * (maxAlpha - (i * alphaStep)), projectile.oldRot[i] + extraRot, r.Size() / 2, scale == -1 ? projectile.scale : scale, effect, 0);
        }

        public static void DrawShadowTrails(this Projectile projectile, Color drawColor, float maxAlpha, float alphaStep, int start, int howMany, int step, float scaleStep, float extraRot = 0, float scale = -1)
        {
            Texture2D mainTex = TextureAssets.Projectile[projectile.type].Value;
            Vector2 toCenter = new(projectile.width / 2, projectile.height / 2);

            for (int i = start; i < howMany; i += step)
                Main.spriteBatch.Draw(mainTex, projectile.oldPos[i] + toCenter - Main.screenPosition, null,
                    drawColor * (maxAlpha - (i * alphaStep)), projectile.oldRot[i] + extraRot, mainTex.Size() / 2, (scale == -1 ? projectile.scale : scale) * (1 - (i * scaleStep)), 0, 0);
        }

        public static void DrawShadowTrails(this Projectile projectile, Color drawColor, float maxAlpha, float alphaStep, int start, int howMany, int step, float scaleStep, Rectangle frameBox, float extraRot = 0, float scale = -1)
        {
            Texture2D mainTex = TextureAssets.Projectile[projectile.type].Value;
            Vector2 toCenter = new(projectile.width / 2, projectile.height / 2);
            var origin = frameBox.Size() / 2;

            for (int i = start; i < howMany; i += step)
                Main.spriteBatch.Draw(mainTex, projectile.oldPos[i] + toCenter - Main.screenPosition, frameBox,
                    drawColor * (maxAlpha - (i * alphaStep)), projectile.oldRot[i] + extraRot, origin, (scale == -1 ? projectile.scale : scale) * (1 - (i * scaleStep)), 0, 0);
        }

        public static void DrawShadowTrails(this Projectile projectile, Color drawColor, float maxAlpha, float alphaStep, int start, int howMany, int step, Vector2 scale, float extraRot = 0)
        {
            Texture2D mainTex = TextureAssets.Projectile[projectile.type].Value;
            Vector2 toCenter = new(projectile.width / 2, projectile.height / 2);

            for (int i = start; i < howMany; i += step)
                Main.spriteBatch.Draw(mainTex, projectile.oldPos[i] + toCenter - Main.screenPosition, null,
                    drawColor * (maxAlpha - (i * alphaStep)), projectile.oldRot[i] + extraRot, mainTex.Size() / 2, scale, 0, 0);
        }

        public static void DrawShadowTrails(this Projectile projectile, Color drawColor, float maxAlpha, float alphaStep, int start, int howMany, int step, Vector2 scale, float scaleStep, float extraRot = 0)
        {
            Texture2D mainTex = TextureAssets.Projectile[projectile.type].Value;
            Vector2 toCenter = new(projectile.width / 2, projectile.height / 2);

            for (int i = start; i < howMany; i += step)
                Main.spriteBatch.Draw(mainTex, projectile.oldPos[i] + toCenter - Main.screenPosition, null,
                    drawColor * (maxAlpha - (i * alphaStep)), projectile.oldRot[i] + extraRot, mainTex.Size() / 2, scale * (1 - (i * scaleStep)), 0, 0);
        }

        public static void DrawShadowTrails(this Projectile projectile, Color drawColor, float maxAlpha, float alphaStep, int start, int howMany, int step, float scale, Rectangle frameBox, float extraRot)
        {
            Texture2D mainTex = TextureAssets.Projectile[projectile.type].Value;
            Vector2 toCenter = new(projectile.width / 2, projectile.height / 2);

            for (int i = start; i < howMany; i += step)
                Main.spriteBatch.Draw(mainTex, projectile.oldPos[i] + toCenter - Main.screenPosition, frameBox,
                    drawColor * (maxAlpha - (i * alphaStep)), projectile.oldRot[i] + extraRot, frameBox.Size() / 2, scale, 0, 0);
        }

        public static void DrawShadowTrailsSacleStep(this Projectile projectile, Color drawColor, float maxAlpha, float alphaStep, int start, int howMany, int step, float scaleStep, Rectangle frameBox, float extraRot = 0, float scale = -1)
        {
            Texture2D mainTex = TextureAssets.Projectile[projectile.type].Value;
            Vector2 toCenter = new(projectile.width / 2, projectile.height / 2);
            var rect = mainTex.Frame(frameBox.Width, frameBox.Height, frameBox.X, frameBox.Y);

            for (int i = start; i < howMany; i += step)
                Main.spriteBatch.Draw(mainTex, projectile.oldPos[i] + toCenter - Main.screenPosition, rect,
                    drawColor * (maxAlpha - (i * alphaStep)), projectile.oldRot[i] + extraRot, rect.Size() / 2, (scale == -1 ? projectile.scale : scale) * (1 - (i * scaleStep)), 0, 0);
        }

        public static void DrawShadowTrailsSacleStep(this Projectile projectile, Color drawColor, float maxAlpha, float alphaStep, int start, int howMany, int step, float scaleStep, Rectangle? frameBox, SpriteEffects effect, float extraRot = 0, float scale = -1)
        {
            Texture2D mainTex = TextureAssets.Projectile[projectile.type].Value;
            Vector2 toCenter = new(projectile.width / 2, projectile.height / 2);
            Vector2 origin = frameBox.HasValue ? frameBox.Value.Size() / 2 : mainTex.Size() / 2;

            for (int i = start; i < howMany; i += step)
                Main.spriteBatch.Draw(mainTex, projectile.oldPos[i] + toCenter - Main.screenPosition, frameBox,
                    drawColor * (maxAlpha - (i * alphaStep)), projectile.oldRot[i] + extraRot, origin, (scale == -1 ? projectile.scale : scale) * (1 - (i * scaleStep)), effect, 0);
        }


        public static void DrawShadowTrails(this Projectile projectile, Color drawColor, float maxAlpha, float alphaStep, int start, int howMany, int step, Vector2 scale, Rectangle frameBox, float extraRot = 0)
        {
            Texture2D mainTex = TextureAssets.Projectile[projectile.type].Value;
            Vector2 toCenter = new(projectile.width / 2, projectile.height / 2);

            for (int i = start; i < howMany; i += step)
                Main.spriteBatch.Draw(mainTex, projectile.oldPos[i] + toCenter - Main.screenPosition, frameBox,
                    drawColor * (maxAlpha - (i * alphaStep)), projectile.oldRot[i] + extraRot, frameBox.Size() / 2, scale, 0, 0);
        }

        public static void DrawFramedShadowTrails(this Projectile projectile, Color drawColor, float maxAlpha, float alphaStep, int start, int howMany, int step, float scale, Rectangle frameBox, SpriteEffects effect, float extraRot = 0)
        {
            Texture2D mainTex = TextureAssets.Projectile[projectile.type].Value;
            Vector2 toCenter = new(projectile.width / 2, projectile.height / 2);
            var rect = mainTex.Frame(frameBox.Width, frameBox.Height, frameBox.X, frameBox.Y);

            for (int i = start; i < howMany; i += step)
                Main.spriteBatch.Draw(mainTex, projectile.oldPos[i] + toCenter - Main.screenPosition, rect,
                    drawColor * (maxAlpha - (i * alphaStep)), projectile.oldRot[i] + extraRot, rect.Size() / 2, scale, effect, 0);
        }

        public static void DrawLine(List<Vector2> list, Color originColor)
        {
            Texture2D texture = TextureAssets.FishingLine.Value;
            Rectangle frame = texture.Frame();
            Vector2 origin = new(frame.Width / 2, 2);

            Vector2 pos = list[0];
            for (int i = 0; i < list.Count - 1; i++)
            {
                Vector2 element = list[i];
                Vector2 diff = list[i + 1] - element;

                float rotation = diff.ToRotation() - MathHelper.PiOver2;
                Color color = Lighting.GetColor(element.ToTileCoordinates(), originColor);
                Vector2 scale = new(1, (diff.Length() + 2) / frame.Height);

                Main.EntitySpriteDraw(texture, pos - Main.screenPosition, frame, color, rotation, origin, scale, SpriteEffects.None, 0);

                pos += diff;
            }
        }

        public static void QuickDraw(this Projectile projectile, Color lightColor, float exRot)
        {
            Texture2D mainTex = projectile.GetTextureValue();

            Main.spriteBatch.Draw(mainTex, projectile.Center - Main.screenPosition, null, lightColor, projectile.rotation + exRot,
                mainTex.Size() / 2, projectile.scale, 0, 0);
        }

        public static void QuickDraw(this Projectile projectile, Color lightColor, float exRot, SpriteEffects effect)
        {
            Texture2D mainTex = projectile.GetTextureValue();

            Main.spriteBatch.Draw(mainTex, projectile.Center - Main.screenPosition, null, lightColor, projectile.rotation + exRot,
                mainTex.Size() / 2, projectile.scale, effect, 0);
        }

        public static void QuickDraw(this Projectile projectile, Color lightColor, float overrideRot, int EmmmItIsAStupidValue)
        {
            Texture2D mainTex = projectile.GetTextureValue();

            Main.spriteBatch.Draw(mainTex, projectile.Center - Main.screenPosition, null, lightColor, overrideRot,
                mainTex.Size() / 2, projectile.scale, 0, 0);
        }

        public static void QuickDraw(this Projectile projectile, Rectangle frameBox, Color lightColor, float exRot)
        {
            Texture2D mainTex = projectile.GetTextureValue();

            Main.spriteBatch.Draw(mainTex, projectile.Center - Main.screenPosition, frameBox, lightColor, projectile.rotation + exRot,
                frameBox.Size() / 2, projectile.scale, 0, 0);
        }

        /// <summary>
        /// 使用特殊的帧盒子传入方式，长宽表示多少帧，xy表示当前处于哪一帧
        /// </summary>
        /// <param name="projectile"></param>
        /// <param name="frameBox"></param>
        /// <param name="lightColor"></param>
        /// <param name="exRot"></param>
        public static void QuickFrameDraw(this Projectile projectile, Rectangle frameBox, Color lightColor, float exRot, Vector2? offset = null)
        {
            Texture2D mainTex = projectile.GetTextureValue();
            var rect = mainTex.Frame(frameBox.Width, frameBox.Height, frameBox.X, frameBox.Y);

            Main.spriteBatch.Draw(mainTex, projectile.Center - Main.screenPosition + (offset ?? Vector2.Zero), rect, lightColor, projectile.rotation + exRot,
                rect.Size() / 2, projectile.scale, 0, 0);
        }

        public static void QuickDraw(this Projectile projectile, Rectangle frameBox, Color lightColor, float exRot, float scaleMult)
        {
            Texture2D mainTex = projectile.GetTextureValue();

            Main.spriteBatch.Draw(mainTex, projectile.Center - Main.screenPosition, frameBox, lightColor, projectile.rotation + exRot,
                frameBox.Size() / 2, projectile.scale * scaleMult, 0, 0);
        }

        /// <summary>
        /// 使用特殊的帧盒子传入方式，长宽表示多少帧，xy表示当前处于哪一帧
        /// </summary>
        /// <param name="projectile"></param>
        /// <param name="frameBox"></param>
        /// <param name="lightColor"></param>
        /// <param name="exRot"></param>
        public static void QuickFrameDraw(this Projectile projectile, Rectangle frameBox, Color lightColor, float exRot, float scaleMult)
        {
            Texture2D mainTex = projectile.GetTextureValue();
            var rect = mainTex.Frame(frameBox.Width, frameBox.Height, frameBox.X, frameBox.Y);

            Main.spriteBatch.Draw(mainTex, projectile.Center - Main.screenPosition, rect, lightColor, projectile.rotation + exRot,
                rect.Size() / 2, projectile.scale * scaleMult, 0, 0);
        }

        /// <summary>
        /// 使用特殊的帧盒子传入方式，长宽表示多少帧，xy表示当前处于哪一帧
        /// </summary>
        /// <param name="projectile"></param>
        /// <param name="frameBox"></param>
        /// <param name="lightColor"></param>
        /// <param name="exRot"></param>
        public static void QuickFrameDraw(this Projectile projectile, Rectangle frameBox, Color lightColor, float exRot, SpriteEffects effect)
        {
            Texture2D mainTex = projectile.GetTextureValue();
            var rect = mainTex.Frame(frameBox.Width, frameBox.Height, frameBox.X, frameBox.Y);

            Main.spriteBatch.Draw(mainTex, projectile.Center - Main.screenPosition, rect, lightColor, projectile.rotation + exRot,
                rect.Size() / 2, projectile.scale, effect, 0);
        }

        /// <summary>
        /// 使用特殊的帧盒子传入方式，长宽表示多少帧，xy表示当前处于哪一帧
        /// </summary>
        /// <param name="projectile"></param>
        /// <param name="frameBox"></param>
        /// <param name="lightColor"></param>
        /// <param name="exRot"></param>
        public static void QuickFrameDraw(this Projectile projectile, Rectangle frameBox, Color lightColor, float exRot, float scaleMult, SpriteEffects effect)
        {
            Texture2D mainTex = projectile.GetTextureValue();
            var rect = mainTex.Frame(frameBox.Width, frameBox.Height, frameBox.X, frameBox.Y);

            Main.spriteBatch.Draw(mainTex, projectile.Center - Main.screenPosition, rect, lightColor, projectile.rotation + exRot,
                rect.Size() / 2, projectile.scale * scaleMult, effect, 0);
        }

        public static void QuickDraw(this Projectile projectile, Rectangle frameBox, SpriteEffects effect, Color lightColor, float exRot)
        {
            Texture2D mainTex = projectile.GetTextureValue();

            Main.spriteBatch.Draw(mainTex, projectile.Center - Main.screenPosition, frameBox, lightColor, projectile.rotation + exRot,
                frameBox.Size() / 2, projectile.scale, effect, 0);
        }

        public static void QuickDraw(this Projectile projectile, Vector2 overrideCenter, Color lightColor, float exRot)
        {
            Texture2D mainTex = projectile.GetTextureValue();

            Main.spriteBatch.Draw(mainTex, overrideCenter - Main.screenPosition, null, lightColor, projectile.rotation + exRot,
                mainTex.Size() / 2, projectile.scale, 0, 0);
        }

        public static void QuickDraw(this Projectile projectile, Color lightColor, float overrideScale, float exRot)
        {
            Texture2D mainTex = projectile.GetTextureValue();

            Main.spriteBatch.Draw(mainTex, projectile.Center - Main.screenPosition, null, lightColor, projectile.rotation + exRot,
                mainTex.Size() / 2, overrideScale, 0, 0);
        }

        public static void QuickDraw(this Projectile projectile, Color lightColor, Vector2 overrideScale, float exRot)
        {
            Texture2D mainTex = projectile.GetTextureValue();

            Main.spriteBatch.Draw(mainTex, projectile.Center - Main.screenPosition, null, lightColor, projectile.rotation + exRot,
                mainTex.Size() / 2, overrideScale, 0, 0);
        }

        public static void DrawPrettyStarSparkle(float opacity, SpriteEffects dir, Vector2 drawPos, Color drawColor, Color shineColor, float flareCounter, float fadeInStart, float fadeInEnd, float fadeOutStart, float fadeOutEnd, float rotation, Vector2 scale, Vector2 fatness)
        {
            Texture2D value = TextureAssets.Extra[ExtrasID.SharpTears].Value;
            Color color = shineColor * opacity * 0.5f;
            color.A = 0;
            Vector2 origin = value.Size() / 2f;
            Color color2 = drawColor * 0.5f;
            float num = Utils.GetLerpValue(fadeInStart, fadeInEnd, flareCounter, clamped: true) * Utils.GetLerpValue(fadeOutEnd, fadeOutStart, flareCounter, clamped: true);
            Vector2 vector = new Vector2(fatness.X * 0.5f, scale.X) * num;
            Vector2 vector2 = new Vector2(fatness.Y * 0.5f, scale.Y) * num;
            color *= num;
            color2 *= num;
            Main.EntitySpriteDraw(value, drawPos, null, color, ((float)Math.PI / 2f) + rotation, origin, vector, dir, 0);
            Main.EntitySpriteDraw(value, drawPos, null, color, 0f + rotation, origin, vector2, dir, 0);
            Main.EntitySpriteDraw(value, drawPos, null, color2, ((float)Math.PI / 2f) + rotation, origin, vector * 0.6f, dir, 0);
            Main.EntitySpriteDraw(value, drawPos, null, color2, 0f + rotation, origin, vector2 * 0.6f, dir, 0);
        }

        public static void DrawPrettyLine(float opacity, SpriteEffects dir, Vector2 drawPos, Color drawColor, Color shineColor, float flareCounter, float fadeInStart, float fadeInEnd, float fadeOutStart, float fadeOutEnd, float rotation, float scale, Vector2 fatness)
        {
            Texture2D value = TextureAssets.Extra[ExtrasID.SharpTears].Value;
            Color color = shineColor * opacity * 0.5f;
            color.A = 0;
            Vector2 origin = value.Size() / 2f;
            Color color2 = drawColor * 0.5f;
            float num = Utils.GetLerpValue(fadeInStart, fadeInEnd, flareCounter, clamped: true) * Utils.GetLerpValue(fadeOutEnd, fadeOutStart, flareCounter, clamped: true);
            Vector2 vector = new Vector2(fatness.X * 0.5f, scale) * num;
            color *= num;
            color2 *= num;
            Main.EntitySpriteDraw(value, drawPos, null, color, ((float)Math.PI / 2f) + rotation, origin, vector, dir, 0);
            Main.EntitySpriteDraw(value, drawPos, null, color2, ((float)Math.PI / 2f) + rotation, origin, vector * 0.6f, dir, 0);
        }

        /// <summary>
        /// 从<see cref="TextureAssets"/>中获取弹幕的贴图
        /// </summary>
        /// <param name="projectile"></param>
        /// <returns></returns>
        public static ATex GetTexture(this Projectile projectile)
        {
            return TextureAssets.Projectile[projectile.type];
        }

        /// <summary>
        /// 从<see cref="TextureAssets"/>中获取弹幕的贴图
        /// </summary>
        /// <param name="projectile"></param>
        /// <returns></returns>
        public static Texture2D GetTextureValue(this Projectile projectile)
        {
            return TextureAssets.Projectile[projectile.type].Value;
        }

        public static void InitOldPosCache(this Projectile projectile, int trailCount, bool useCenter = true)
        {
            //必须保证这三个数组长度相等
            if (projectile.oldPos.Length != trailCount)
                Array.Resize(ref projectile.oldPos, trailCount);
            if (projectile.oldRot.Length != trailCount)
                Array.Resize(ref projectile.oldRot, trailCount);
            if (projectile.oldSpriteDirection.Length != trailCount)
                Array.Resize(ref projectile.oldSpriteDirection, trailCount);

            for (int i = 0; i < trailCount; i++)
            {
                if (useCenter)
                    projectile.oldPos[i] = projectile.Center;
                else
                    projectile.oldPos[i] = projectile.position;
            }
        }

        public static void InitOldRotCache(this Projectile projectile, int trailCount)
        {
            if (projectile.oldPos.Length != trailCount)
                Array.Resize(ref projectile.oldPos, trailCount);
            if (projectile.oldRot.Length != trailCount)
                Array.Resize(ref projectile.oldRot, trailCount);
            if (projectile.oldSpriteDirection.Length != trailCount)
                Array.Resize(ref projectile.oldSpriteDirection, trailCount);

            for (int i = 0; i < trailCount; i++)
                projectile.oldRot[i] = projectile.rotation;
        }

        public static void UpdateOldPosCache(this Projectile projectile, bool useCenter = true, bool addVelocity = true)
        {
            for (int i = 0; i < projectile.oldPos.Length - 1; i++)
                projectile.oldPos[i] = projectile.oldPos[i + 1];
            projectile.oldPos[^1] = (useCenter ? projectile.Center : projectile.position) + (addVelocity ? projectile.velocity : Vector2.Zero);
        }

        public static void UpdateOldRotCache(this Projectile projectile)
        {
            for (int i = 0; i < projectile.oldRot.Length - 1; i++)
                projectile.oldRot[i] = projectile.oldRot[i + 1];
            projectile.oldRot[^1] = projectile.rotation;
        }

        public static void DrawCrystal(SpriteBatch spriteBatch, int noiseFrame, Vector2 noiseBasePos, Vector2 noiseScale, float uTime
            , Color highlightC, Color brightC, Color darkC, Action doDraw, Action<SpriteBatch> endSpriteBatch
            , float lightRange = 0.2f, float lightLimit = 0.35f, float addC = 0.75f, bool hasWorld = true)
        {
            Effect effect = ShaderLoader.GetShader("Crystal");

            Matrix world = Matrix.CreateTranslation(-Main.screenPosition.Vec3());
            Matrix view = Main.GameViewMatrix.TransformationMatrix;
            Matrix projection = Matrix.CreateOrthographicOffCenter(0, Main.screenWidth, Main.screenHeight, 0, -1, 1);

            Texture2D noiseTex = GemTextures.CrystalNoises[noiseFrame].Value;

            Matrix m = hasWorld ? world * view * projection : view * projection;

            effect.Parameters["transformMatrix"].SetValue(m);
            effect.Parameters["basePos"].SetValue((noiseBasePos - Main.screenPosition) * Main.GameZoomTarget);
            effect.Parameters["scale"].SetValue(noiseScale / Main.GameZoomTarget);
            effect.Parameters["uTime"].SetValue(uTime);
            effect.Parameters["lightRange"].SetValue(lightRange);
            effect.Parameters["lightLimit"].SetValue(lightLimit);
            effect.Parameters["addC"].SetValue(addC);
            effect.Parameters["highlightC"].SetValue(highlightC.ToVector4());
            effect.Parameters["brightC"].SetValue(brightC.ToVector4());
            effect.Parameters["darkC"].SetValue(darkC.ToVector4());

            spriteBatch.End();
            spriteBatch.Begin(SpriteSortMode.Immediate, BlendState.AlphaBlend, SamplerState.PointWrap, DepthStencilState.Default, RasterizerState.CullNone, effect, Main.GameViewMatrix.ZoomMatrix);

            Main.graphics.GraphicsDevice.Textures[1] = noiseTex;
            doDraw();
            endSpriteBatch(spriteBatch);
        }
    }
}