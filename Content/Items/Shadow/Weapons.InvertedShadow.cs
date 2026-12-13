using Coralite.Core;
using Terraria;
using Terraria.DataStructures;
using Terraria.ID;
using static Terraria.ModLoader.ModContent;

namespace Coralite.Content.Items.Shadow
{
    public class InvertedShadow : ModItem
    {
        public override string Texture => AssetDirectory.ShadowItems + Name;

        public override void SetDefaults()
        {
            Item.SetWeaponValues(24, 4f,2);
            Item.SetShopValues(Terraria.Enums.ItemRarityColor.Orange3, Item.sellPrice( gold: 3, silver: 50));
            Item.DefaultToRangedWeapon(ProjectileID.Bullet, AmmoID.Bullet, 20, 15, true);

            Item.useTurn = false;
            Item.UseSound = SoundID.Item40;
        }

        public override Vector2? HoldoutOffset()
        {
            return new Vector2(-10, 0);
        }

        public override bool Shoot(Player player, EntitySource_ItemUse_WithAmmo source, Vector2 position, Vector2 velocity, int type, int damage, float knockback)
        {
            Projectile.NewProjectile(new EntitySource_ItemUse(player, Item), player.Center, Vector2.Zero, ProjectileType<DrawInvertedPlayerProj>(), damage, knockback, player.whoAmI);
            return base.Shoot(player, source, position, velocity, type, damage, knockback);
        }

        public override void AddRecipes()
        {
            CreateRecipe()
                .AddIngredient<MercuryHardware>()
                .AddIngredient<ShadowLiquid>(7)
                .AddTile(TileID.Anvils)
                .Register();
        }
    }
}