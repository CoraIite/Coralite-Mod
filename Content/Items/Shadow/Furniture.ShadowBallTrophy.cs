using Coralite.Content.Tiles.Shadow;
using Coralite.Core;
using Terraria;
using Terraria.ID;

namespace Coralite.Content.Items.Shadow
{
    public class ShadowBallTrophy : ModItem
    {
        public override string Texture => AssetDirectory.ShadowItems + Name;

        public override void SetDefaults()
        {
            Item.DefaultToPlaceableTile(ModContent.TileType<ShadowBallTrophyTile>());

            Item.rare = ItemRarityID.Orange;
            Item.value = Item.buyPrice(0, 1);
        }
    }
}