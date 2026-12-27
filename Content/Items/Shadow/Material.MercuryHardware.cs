using Coralite.Content.CoraliteNotes;
using Coralite.Content.CoraliteNotes.ShadowChapter1;
using Coralite.Core;
using Coralite.Core.Prefabs.Items;
using Coralite.Core.Systems.KeySystem;
using Terraria;
using Terraria.ID;

namespace Coralite.Content.Items.Shadow
{
    public class MercuryHardware() : BaseMaterial(Item.CommonMaxStack, Item.sellPrice(silver: 20), ItemRarityID.Orange, AssetDirectory.ShadowItems), IConsultableItem
    {
        public Knowledge GetKnowledge => CoraliteContent.GetKnowledge<ShadowBallKnowledge>();
        public int GetPageIndex => CoraliteNoteUIState.BookPanel.GetPageIndex<ShadowPage1>();
    }
}
