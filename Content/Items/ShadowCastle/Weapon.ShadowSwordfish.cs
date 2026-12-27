using Coralite.Content.CoraliteNotes;
using Coralite.Content.CoraliteNotes.ShadowChapter1;
using Coralite.Content.Items.AlchorthentSeries;
using Coralite.Core;
using Coralite.Core.Systems.KeySystem;
using Coralite.Helpers;
using Microsoft.Xna.Framework.Graphics;
using System;
using Terraria;
using Terraria.DataStructures;
using Terraria.ID;

namespace Coralite.Content.Items.ShadowCastle
{
    public class ShadowSwordfish : ModItem, IConsultableItem
    {
        public override string Texture => AssetDirectory.ShadowCastleItems + Name;
        public Knowledge GetKnowledge => CoraliteContent.GetKnowledge<ShadowBallKnowledge>();
        public int GetPageIndex => CoraliteNoteUIState.BookPanel.GetPageIndex<ShadowPage1>();

        public override void SetStaticDefaults()
        {
            ItemID.Sets.StaffMinionSlotsRequired[Type] = 1;
        }

        public override void SetDefaults()
        {
            Item.SetWeaponValues(35, 3f);
            Item.SetShopValues(Terraria.Enums.ItemRarityColor.Orange3, Item.sellPrice(gold: 3, silver: 50));
            Item.DamageType = DamageClass.Summon;
            Item.useTime = Item.useAnimation = 24;
            Item.useStyle = ItemUseStyleID.HoldUp;
            Item.noMelee = true;
            Item.UseSound = CoraliteSoundID.SummonStaff_Item44;
            Item.shoot = ModContent.ProjectileType<ShadowSwordfishProj>();
            Item.buffType = ModContent.BuffType<ShadowSwordfishBuff>();
        }

        public override bool AltFunctionUse(Player player) => true;

        public override bool Shoot(Player player, EntitySource_ItemUse_WithAmmo source, Vector2 position, Vector2 velocity, int type, int damage, float knockback)
        {
            if (player.altFunctionUse == 2)
            {
                player.MinionNPCTargetAim(false);
                return false;
            }

            player.AddBuff(Item.buffType, 60);
            var fish = Projectile.NewProjectileDirect(source, player.Center, Vector2.Zero, type, damage, knockback, player.whoAmI);
            fish.originalDamage = Item.damage;
            return false;
        }
    }

    public class ShadowSwordfishBuff : BaseAlchorthentBuff<ShadowSwordfishProj>
    {
    }

    public class ShadowSwordfishProj : BaseAlchorthentMinion<ShadowSwordfishBuff>
    {
        public override string Texture => AssetDirectory.ShadowCastleItems + Name;

        private enum Move : byte
        {
            Idle,
            Swim,
            Ready,
            Dash,
            Down,
            BackToOwner
        }

        private ref float Dir => ref Projectile.ai[0];
        private ref float Swap => ref Projectile.ai[1];
        private ref float Distance => ref Projectile.ai[2];
        private ref float Wave => ref Projectile.localAI[0];

        public override void SetStaticDefaults()
        {
            Main.projPet[Type] = true;
            Main.projFrames[Type] = 4;
            Projectile.QuickTrailSets(Helper.TrailingMode.RecordAll, 12);
            ProjectileID.Sets.MinionSacrificable[Type] = true;
            ProjectileID.Sets.MinionTargettingFeature[Type] = true;
            ProjectileID.Sets.CultistIsResistantTo[Type] = true;
        }

        public override void SetOtherDefault()
        {
            Projectile.width = 32;
            Projectile.height = 24;
            Projectile.minion = true;
            Projectile.minionSlots = 1;
            Projectile.tileCollide = false;
            Projectile.usesIDStaticNPCImmunity = false;
            Projectile.localNPCHitCooldown = 15;
        }

        public override bool MinionContactDamage() => CanDamageNPC;

        public override void AIMoves()
        {
            CanDamageNPC = false;

            switch ((Move)State)
            {
                case Move.Idle://在玩家身边分三列绕圈
                    {
                        Swap = 0;
                        Projectile.GetMyGroupIndexAndFillBlackList(out int index, out int count);
                        if (index == 0 && FindTarget())
                            break;

                        if (Timer < 30)
                            Timer++;

                        Vector2 pos = GetIdlePos(index, count, out Vector2 dir);
                        int range = 16 * 4 + count;

                        if (Vector2.DistanceSquared(Projectile.Center, pos) > range * range)
                        {
                            State = (byte)Move.BackToOwner;
                            Timer = 0;
                        }

                        Face(dir);
                        Projectile.velocity = Vector2.Lerp(Projectile.velocity, (pos - Projectile.Center) * 0.08f, 0.02f + Timer / 30f * 0.05f);
                        if (Projectile.velocity.LengthSquared() > 25 * 25)
                            Projectile.velocity = Projectile.velocity.SafeNormalize(Vector2.Zero) * 25;

                        if (Main.rand.NextBool(8))
                        {
                            Projectile.SpawnTrailDust(DustID.PurpleTorch, Main.rand.NextFloat(0.1f, 0.3f), Scale: Main.rand.NextFloat(1, 1.5f));
                        }

                        break;
                    }
                case Move.Swim://游进目标周围25格后开始蓄力
                    {
                        if (!TryGetTarget(out Vector2 center))
                            break;

                        //追赶时跟上目标的移动，避免队尾一直落在蓄力范围外
                        SwimTo(GetAttackPos(center), 24, 0.12f, Main.npc[Target].velocity);
                        FaceVelocity();
                        const int range = 16 * 25;
                        if (Projectile.DistanceSQ(center) <= range * range)
                        {
                            State = (byte)Move.Ready;
                            Timer = 15;
                        }
                        break;
                    }
                case Move.Ready://逐渐收速，朝向目标蓄力
                    {
                        if (!TryGetTarget(out Vector2 center))
                            break;

                        SwimTo(GetAttackPos(center), 0.6f + Timer * 0.9f, 0.24f);
                        Face(center - Projectile.Center);
                        if (--Timer == 0)
                            State = (byte)Move.Dash;
                        break;
                    }
                case Move.Dash://起冲时锁定方向，穿过目标后逐渐减速
                    {
                        const float dashSpeed = 32f;
                        if (Timer == 0)
                        {
                            if (!TryGetTarget(out Vector2 center))
                                break;

                            Vector2 dir = center - Projectile.Center;
                            Distance = Math.Max(48f, dir.Length()) * 2;
                            Projectile.velocity = dir.SafeNormalize(Vector2.UnitX * Dir) * dashSpeed;
                            Projectile.InitOldPosCache(Projectile.oldPos.Length, useCenter: false);
                        }

                        //前半程全速，越过起冲时的目标位置后再收速
                        float speed = Projectile.velocity.Length();
                        float nextSpeed = Timer * dashSpeed < Distance ? dashSpeed : Math.Max(12f, speed * 0.94f);
                        nextSpeed = Math.Min(nextSpeed, Distance);
                        Projectile.velocity = speed > 0 ? Projectile.velocity * (nextSpeed / speed) : Vector2.UnitX * Dir * nextSpeed;
                        CanDamageNPC = true;
                        FaceVelocity();
                        Timer++;
                        Distance -= nextSpeed;

                        //只叠加两帧的高度差，冲刺结束时回到原轨迹
                        float wave = MathF.Sin(Timer * 0.45f) * Math.Min(4f, Distance / 16f);
                        Projectile.position.Y += wave - Wave;
                        Wave = wave;

                        Projectile.SpawnTrailDust(DustID.ShadowbeamStaff, Main.rand.NextFloat(0.1f, 0.3f), Scale: Main.rand.NextFloat(1, 1.5f));

                        if (Distance <= 0)
                        {
                            Swap = 1 - Swap;
                            State = (byte)Move.Down;
                            Timer = 8;
                        }
                        break;
                    }
                case Move.Down://冲刺后快速减速
                    Projectile.velocity *= 0.85f;
                    FaceVelocity();
                    if (--Timer == 0)
                        NextAttack();
                    break;
                case Move.BackToOwner://沿速度方向游回自己的待机点
                    {
                        Swap = 0;

                        Projectile.GetMyGroupIndexAndFillBlackList(out int index, out int count);
                        if (index == 0 && FindTarget())
                            break;

                        Vector2 pos = GetIdlePos(index, count);
                        SwimTo(pos, 25f + Owner.velocity.Length(), 0.15f, Owner.velocity);
                        FaceVelocity();

                        if (Vector2.Distance(Projectile.Center, pos) > 3000)
                        {
                            Projectile.Center = pos;
                            Timer = 0;
                            State = (byte)Move.Idle;
                        }

                        if (Main.rand.NextBool(8))
                        {
                            Projectile.SpawnTrailDust(DustID.PurpleTorch, Main.rand.NextFloat(0.1f, 0.3f), Scale: Main.rand.NextFloat(1, 1.5f));
                        }

                        int range = 16 * 3 + count;
                        if (Projectile.DistanceSQ(pos) <= range * range)
                        {
                            Timer = 0;
                            State = (byte)Move.Idle;
                        }
                        break;
                    }
            }

            //游得越快换帧越快
            float speedNow = Projectile.velocity.Length();
            Projectile.UpdateFrameNormally((int)(8f / (1 + speedNow * 0.15f)), Main.projFrames[Type] - 1);
        }

        private void NextAttack()
        {
            //各条鱼冲刺结束的时间不同，减速结束时再取一次头鱼的目标
            Projectile head = Projectile;
            foreach (var p in Main.ActiveProjectiles)
            {
                if (p.owner == Projectile.owner && p.type == Type && p.whoAmI < head.whoAmI)
                    head = p;
            }

            if (head == Projectile)
            {
                Target = -1;
                State = (byte)Move.BackToOwner;
                FindTarget();
                return;
            }

            Target = ((ShadowSwordfishProj)head.ModProjectile).Target;
            if (!TryGetTarget(out Vector2 center))
                return;

            Dir = center.X >= Projectile.Center.X ? 1 : -1;
            State = (byte)Move.Swim;
        }

        private bool FindTarget()
        {
            int target = Projectile.MinionFindTarget(skipBossCheck: true);
            if (target == -1)
                return false;

            int dir = Main.npc[target].Center.X >= Projectile.Center.X ? 1 : -1;

            foreach (var p in Main.ActiveProjectiles)
            {
                if (p.owner != Projectile.owner || p.type != Type)
                    continue;

                var fish = (ShadowSwordfishProj)p.ModProjectile;
                if (fish.State != (byte)Move.Idle && fish.State != (byte)Move.BackToOwner)
                    continue;

                fish.Target = target;
                fish.Dir = dir;
                fish.Timer = 0;
                fish.Swap = Swap;
                fish.State = (byte)Move.Swim;
            }

            return true;
        }

        private void SwimTo(Vector2 pos, float maxSpeed, float turn, Vector2 targetSpeed = default)
        {
            Vector2 speed = (pos - Projectile.Center) * 0.05f + targetSpeed;
            if (speed.LengthSquared() > maxSpeed * maxSpeed)
                speed = speed.SafeNormalize(Vector2.Zero) * maxSpeed;

            Projectile.velocity = Vector2.Lerp(Projectile.velocity, speed, turn);
        }

        private bool TryGetTarget(out Vector2 center)
        {
            if (Target < 0 || !Main.npc[Target].CanBeChasedBy(Projectile) || Main.npc[Target].DistanceSQ(Owner.Center) > 1200 * 1200)
            {
                Target = -1;
                Timer = 0;
                State = (byte)Move.BackToOwner;
                center = default;
                return false;
            }

            center = Main.npc[Target].Center;
            return true;
        }

        private Vector2 GetAttackPos(Vector2 center)
        {
            //长队只压缩前后间隔，头鱼和队尾都能游进蓄力范围
            Projectile.GetMyGroupIndexAndFillBlackList(out int index, out int count);
            Vector2 offset = GetOffset(index);
            float scale = Math.Min(1f, 160f / (count / 3 * 55 + 30));
            return center + new Vector2(-(160 + offset.X * scale) * Dir, offset.Y);
        }

        private Vector2 GetOffset(int index)
        {
            //每三条鱼一组，上下两列落后中列半个间距
            float x = index / 3 * 55;
            int row = index % 3;
            if (row == 0)
                return new Vector2(x, 0);

            float dir = (row == 1 ? -1 : 1) * (Swap == 1 ? -1 : 1);

            float a = MathF.Sin(index * 0.75f + Main.GameUpdateCount * 0.05f);

            float y = (35 + a * 12) * dir;
            return new Vector2(x + 30, y);
        }

        public override Vector2 GetIdlePos(int index, int count) => GetIdlePos(index, count, out _);

        private Vector2 GetIdlePos(int index, int count, out Vector2 dir)
        {
            //把前后间距换成角度差，三列分别沿外圈、中圈、内圈游动
            Vector2 offset = GetOffset(index);

            float x = 122 + count * 4;
            float y = 54 + count * 2;
            float angle = Main.GameUpdateCount % 240 * (MathHelper.TwoPi / 240) - offset.X / x;
            Vector2 radius = new(x - offset.Y, y - offset.Y);
            Vector2 unit = angle.ToRotationVector2();
            //沿椭圆切线朝向，玩家移动只影响位置
            dir = new Vector2(-unit.Y * radius.X, unit.X * radius.Y);
            Vector2 pos = Owner.Center + unit * radius;

            int t = ((int)(Main.GameUpdateCount % 180) + index * 37) % 180;
            if (t < 45)
                pos.Y += MathF.Sin(t * (MathHelper.TwoPi / 45)) * 10;

            return pos;
        }

        private void FaceVelocity()
        {
            if (Projectile.velocity.LengthSquared() > 0.01f)
                Face(Projectile.velocity);
        }

        private void Face(Vector2 dir)
        {
            Projectile.spriteDirection = dir.X >= 0 ? 1 : -1;
            Projectile.rotation = dir.ToRotation() + (dir.X < 0 ? MathHelper.Pi : 0);
        }

        public override bool PreDraw(ref Color lightColor)
        {
            Texture2D tex = Projectile.GetTextureValue();
            Rectangle frame = tex.Frame(1, Main.projFrames[Type], 0, Projectile.frame);
            Vector2 origin = frame.Size() / 2;
            SpriteEffects effect = Projectile.spriteDirection < 0 ? SpriteEffects.FlipHorizontally : SpriteEffects.None;

            if (CanDamageNPC)
                Projectile.DrawShadowTrailsSpriteEffect(Coralite.ShadowPurple with { A = 20 }, 0.55f, 0.55f / Projectile.oldPos.Length, 0, Projectile.oldPos.Length, 2,
                    new Rectangle(0, Projectile.frame, 1, Main.projFrames[Type]), effect: effect);

            Main.EntitySpriteDraw(tex, Projectile.Center - Main.screenPosition, frame, lightColor,
                Projectile.rotation, origin, Projectile.scale, effect);
            return false;
        }
    }
}
