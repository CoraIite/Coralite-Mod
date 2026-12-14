using Coralite.Content.Tiles.ShadowCastle;
using Coralite.Core;
using Coralite.Core.Prefabs.Items;
using Terraria;
using Terraria.ID;

namespace Coralite.Content.Items.ShadowCastle
{
    public class CelebratingMoment() : BasePlaceableItem(Item.sellPrice(0, 1), ItemRarityID.Orange, ModContent.TileType<CelebratingMomentTile>(), AssetDirectory.ShadowCastleItems)
    {
    }
}
