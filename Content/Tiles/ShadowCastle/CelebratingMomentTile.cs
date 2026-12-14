using Coralite.Core;
using Coralite.Core.Prefabs.Tiles;
using Terraria.ID;

namespace Coralite.Content.Tiles.ShadowCastle
{
    public class CelebratingMomentTile : ModTile
    {
        public override string Texture => AssetDirectory.ShadowCastleTiles + Name;

        public override void SetStaticDefaults()
        {
            this.PaintingPrefab(6, 4, Color.Brown, DustID.WoodFurniture);
        }
    }
}
