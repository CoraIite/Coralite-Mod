using Coralite.Content.Tiles.Shadow;
using Coralite.Core;
using Coralite.Core.Prefabs.Items;

namespace Coralite.Content.Items.Shadow
{
    public class ShadowBallRelic : BaseRelicItem
    {
        public ShadowBallRelic() : base(ModContent.TileType<ShadowBallRelicTile>(), AssetDirectory.ShadowItems) { }
    }
}
