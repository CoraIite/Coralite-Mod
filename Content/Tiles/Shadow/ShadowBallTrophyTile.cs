using Coralite.Core;
using Terraria;
using Terraria.ID;
using Terraria.Localization;
using Terraria.ObjectData;

namespace Coralite.Content.Tiles.Shadow
{
    public class ShadowBallTrophyTile : ModTile
    {
        public override string Texture => AssetDirectory.ShadowTiles + Name;

        public override void SetStaticDefaults()
        {
            Main.tileFrameImportant[Type] = true;
            Main.tileLavaDeath[Type] = true;
            TileID.Sets.FramesOnKillWall[Type] = true;

            TileObjectData.newTile.CopyFrom(TileObjectData.Style3x3Wall);
            TileObjectData.newTile.StyleHorizontal = true;
            TileObjectData.addTile(Type);

            AddMapEntry(Coralite.ShadowPurple, Language.GetText("MapObject.Trophy"));
            DustType = DustID.WoodFurniture;
        }
    }
}