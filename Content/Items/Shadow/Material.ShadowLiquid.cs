using Coralite.Content.CoraliteNotes;
using Coralite.Content.CoraliteNotes.ShadowChapter1;
using Coralite.Core;
using Coralite.Core.Prefabs.Items;
using Coralite.Core.Systems.KeySystem;
using Terraria;
using Terraria.ID;

namespace Coralite.Content.Items.Shadow
{
    public class ShadowLiquid() : BaseMaterial(Item.CommonMaxStack, Item.sellPrice(silver: 5, copper: 50), ItemRarityID.Orange, AssetDirectory.ShadowItems), IConsultableItem
    {
        public Knowledge GetKnowledge => CoraliteContent.GetKnowledge<ShadowBallKnowledge>();
        public int GetPageIndex => CoraliteNoteUIState.BookPanel.GetPageIndex<ShadowPage1>();

        public override void SetStaticDefaults()
        {
            //Main.RegisterItemAnimation(Item.type, new DrawAnimationVertical(4, 7));
            //ItemID.Sets.AnimatesAsSoul[Item.type] = true;
            //ItemID.Sets.ItemNoGravity[Item.type] = true;
            ItemID.Sets.ShimmerTransformToItem[Type] = ItemID.Bone;
            ItemID.Sets.ShimmerTransformToItem[ItemID.Bone] = Type;
        }
    }
}
