using Coralite.Content.CoraliteNotes;
using Coralite.Content.CoraliteNotes.ShadowChapter1;
using Coralite.Content.Items.Shadow;
using Coralite.Core;
using Coralite.Core.Prefabs.Projectiles;
using Coralite.Core.Systems.KeySystem;
using Coralite.Helpers;
using InnoVault.GameContent.BaseEntity;
using Microsoft.Xna.Framework.Graphics;
using System.IO;
using Terraria;
using Terraria.Audio;
using Terraria.DataStructures;
using Terraria.ID;

namespace Coralite.Content.Items.ShadowCastle
{
    public class ShadowWave : ModItem, IConsultableItem
    {
        public override string Texture => AssetDirectory.ShadowCastleItems + Name;
        public Knowledge GetKnowledge => CoraliteContent.GetKnowledge<ShadowBallKnowledge>();
        public int GetPageIndex => CoraliteNoteUIState.BookPanel.GetPageIndex<ShadowPage1>();

        public int ShootCount = 9;

        public override void SetStaticDefaults()
        {
            ItemID.Sets.ItemsThatAllowRepeatedRightClick[Type] = true;
        }

        public override void SetDefaults()
        {
            Item.SetWeaponValues(42, 3f, 2);
            Item.SetShopValues(Terraria.Enums.ItemRarityColor.Orange3, Item.sellPrice(gold: 3, silver: 50));
            Item.DefaultToRangedWeapon(ProjectileID.Bullet, AmmoID.Bullet, 17, 14f, true);

            Item.useTurn = false;
            Item.noUseGraphic = true;

            Item.useStyle = ItemUseStyleID.Rapier;
            //Item.UseSound = CoraliteSoundID.Gun3_Item41;
            Item.useAmmo = AmmoID.Bullet;
        }

        public override void NetReceive(BinaryReader reader)
        {
            ShootCount = reader.ReadInt32();
        }

        public override void NetSend(BinaryWriter writer)
        {
            writer.Write(ShootCount);
        }

        public override bool AltFunctionUse(Player player) => true;

        public override bool CanConsumeAmmo(Item ammo, Player player)
        {
            return ShootCount > 0;
        }

        public override bool Shoot(Player player, EntitySource_ItemUse_WithAmmo source, Vector2 position, Vector2 velocity, int type, int damage, float knockback)
        {
            if (player.altFunctionUse == 2)//右键填充弹药
            {
                SoundEngine.PlaySound(CoraliteSoundID.AmmoBox_Item149, player.Center);
                Projectile.NewProjectile(new EntitySource_ItemUse(player, Item), position, Vector2.Zero, ModContent.ProjectileType<ShadowWaveReLoad>(), damage, knockback, player.whoAmI);
                return false;
            }

            Projectile.NewProjectile(new EntitySource_ItemUse(player, Item), position, Vector2.Zero, ModContent.ProjectileType<ShadowWaveHeldProj>(), 1, knockback, player.whoAmI);

            if (ShootCount < 1)//没弹药了重新装填
            {
                SoundEngine.PlaySound(CoraliteSoundID.AmmoBox_Item149, player.Center);
                Projectile.NewProjectile(new EntitySource_ItemUse(player, Item), position, Vector2.Zero, ModContent.ProjectileType<ShadowWaveReLoad>(), damage, knockback, player.whoAmI, ai2: 1);

                //CombatText.NewText(new Rectangle((int)player.Center.X, (int)player.Center.Y, 1, 1), Color.White, "弹夹是空的！");
                return false;
            }

            SoundEngine.PlaySound(CoraliteSoundID.Gun3_Item41, player.Center);
            ShootCount--;
            return true;
        }

        public override void PostDrawInInventory(SpriteBatch spriteBatch, Vector2 position, Rectangle frame, Color drawColor, Color itemColor, Vector2 origin, float scale)
        {
            position += Main.screenPosition;
            Main.instance.DrawHealthBar(position.X, position.Y + 12, ShootCount + 1, 10, 1, 1);
        }

        public override void AddRecipes()
        {
            CreateRecipe()
                .AddIngredient(ItemID.Handgun)
                .AddIngredient<ShadowLiquid>(10)
                .AddTile(TileID.Anvils)
                .Register();
        }
    }

    public class ShadowWaveHeldProj : BaseGunHeldProj
    {
        public ShadowWaveHeldProj() : base(0.4f, 16, -8, AssetDirectory.ShadowCastleItems)
        { }

        public override void InitializeGun()
        {
            float rotation = TargetRot + (DirSign > 0 ? 0 : MathHelper.Pi);
            Vector2 dir = rotation.ToRotationVector2();
            Vector2 center = Projectile.Center + (dir * 24);
            for (int i = 0; i < 8; i++)
            {
                Dust dust = Dust.NewDustPerfect(center + Main.rand.NextVector2Circular(8, 8),
                    DustID.Shadowflame, dir.RotatedBy(Main.rand.NextFloat(-0.4f, 0.4f)) * Main.rand.NextFloat(4f, 12f), Scale: Main.rand.NextFloat(0.8f, 1.2f));
                dust.noGravity = true;
            }
        }
    }

    public class ShadowWaveReLoad : BaseHeldProj
    {
        public override string Texture => AssetDirectory.ShadowCastleItems + "ShadowWave";

        ref float State => ref Projectile.ai[0];
        ref float Timer => ref Projectile.ai[1];
        ref float IsAutoUse => ref Projectile.ai[2];

        public override void SetDefaults()
        {
            Projectile.width = Projectile.height = 16;
            Projectile.friendly = true;
            Projectile.tileCollide = false;
            Projectile.timeLeft = 400;
        }

        public override bool? Colliding(Rectangle projHitbox, Rectangle targetHitbox) => false;
        public override bool? CanDamage() => false;

        public override void Initialize()
        {
            Projectile.rotation = ToMouseA;
        }

        public override void AI()
        {
            Owner.itemTime = Owner.itemAnimation = 2;
            SetHeld();
            Owner.itemRotation = ToMouseA + (DirSign > 0 ? 0f : MathHelper.Pi) + (Owner.gravDir > 0 ? 0f : MathHelper.Pi) + (DirSign * 0.3f);
            Projectile.Center = Owner.Center + (UnitToMouseV * 20);
            Owner.direction = Main.MouseWorld.X > Owner.Center.X ? 1 : -1;

            switch (State)
            {
                default:
                case 0://转枪并填充弹药，如果之后一直按住那么就进入下一个阶段
                    {
                        if (Timer < 24)
                        {
                            Projectile.rotation += MathHelper.TwoPi / (24 / 2);
                        }
                        else
                        {
                            if (Item.ModItem is ShadowWave sw)//填充弹药
                                sw.ShootCount = 9;

                            if (IsAutoUse == 0)
                            {
                                Timer = 0;
                                State++;
                                break;
                            }
                            else
                                Projectile.Kill();
                        }
                        Timer++;
                    }
                    break;
                case 1:
                    {
                        //if (!DownRight)//清空弹夹！！
                        //{

                        SoundEngine.PlaySound(CoraliteSoundID.Shotgun_Item36, Owner.Center);

                        if (Owner.PickAmmo(Item, out int proj, out float speed, out int damage, out float knockBack, out _))
                            for (int i = 0; i < 9; i++)
                            {
                                Vector2 dir = i == 0 ? UnitToMouseV : UnitToMouseV.RotatedBy(Main.rand.NextFloat(-0.3f, 0.3f));

                                Projectile.NewProjectileFromThis(Owner.Center, dir * speed * Main.rand.NextFloat(0.9f, 1.1f), proj,
                                (int)(damage * 0.45f), knockBack);
                            }

                        if (Item.ModItem is ShadowWave sw)//清空弹药
                            sw.ShootCount = 0;

                        State++;
                        Projectile.Kill();
                        Projectile.NewProjectileFromThis(Owner.Center, Vector2.Zero, ModContent.ProjectileType<ShadowWaveHeldProj>(),
                            1, 1);

                        Owner.itemTime = Owner.itemAnimation = (int)(Owner.itemTimeMax * 0.8f);
                        //}
                        //else
                        //    Projectile.timeLeft = 20;

                        Projectile.rotation = ToMouseA;
                    }
                    break;
            }
        }

        public override bool PreDraw(ref Color lightColor)
        {
            Texture2D mainTex = Projectile.GetTextureValue();

            SpriteEffects effects = DirSign > 0 ? SpriteEffects.None : SpriteEffects.FlipHorizontally;
            float rot = Projectile.rotation + (DirSign > 0 ? 0f : MathHelper.Pi);
            Main.spriteBatch.Draw(mainTex, Projectile.Center - Main.screenPosition, null, lightColor, rot, mainTex.Size() / 2, Projectile.scale, effects, 0f);

            return false;
        }
    }
}
