using Coralite.Core;
using Terraria;
using Terraria.DataStructures;
using Terraria.ID;

namespace Coralite.Content.Items.Misc
{
    public class MacaronTart : ModItem
    {
        public override string Texture => AssetDirectory.MiscItems + Name;

        public override void SetStaticDefaults()
        {
            Item.ResearchUnlockCount = 5;

            Main.RegisterItemAnimation(Type, new DrawAnimationVertical(int.MaxValue, 3));

            ItemID.Sets.FoodParticleColors[Item.type] = [
                new Color(214, 88, 111),
                new Color(237, 205, 167),
                new Color(227, 135, 90)
            ];

            ItemID.Sets.IsFood[Type] = true;
        }

        public override void SetDefaults()
        {
            Item.DefaultToFood(22, 22, BuffID.WellFed3, 60 * 60 * 20);
            Item.value = Item.sellPrice(0, 10);
            Item.rare = ItemRarityID.Red;
        }
    }
}
