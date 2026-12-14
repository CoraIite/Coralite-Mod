using Coralite.Core;
using Coralite.Core.Prefabs.Tiles;
using Terraria.ID;

namespace Coralite.Content.Tiles.ShadowCastle
{
    public class FinalTrialTile : ModTile
    {
        public override string Texture => AssetDirectory.ShadowCastleTiles + Name;

        public override void SetStaticDefaults()
        {
            this.PaintingPrefab(3, 3, Color.DarkOrange, DustID.OrangeTorch);
        }
    }
}
