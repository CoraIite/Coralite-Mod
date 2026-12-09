using Coralite.Core;
using Coralite.Helpers;
using Terraria;
using Terraria.ID;

namespace Coralite.Content.Items.Shadow
{
    public class ShadowPickaxe : ModItem
    {
        public override string Texture => AssetDirectory.ShadowItems + Name;

        public override void SetDefaults()
        {
            Item.DefaultToPickaxe(6, 20, 3.5f, 100);
            Item.SetShopValues(Terraria.Enums.ItemRarityColor.Orange3, Item.sellPrice(0, 1, 50));
        }

        public override void AddRecipes()
        {
            CreateRecipe()
                .AddIngredient<ShadowLiquid>( 8)
                .AddTile(TileID.Anvils)
                .Register();
        }
    }
}
