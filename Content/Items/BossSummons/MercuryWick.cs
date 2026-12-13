using Coralite.Content.Bosses.ShadowBalls;
using Coralite.Content.CoraliteNotes;
using Coralite.Content.CoraliteNotes.ShadowChapter1;
using Coralite.Core;
using Coralite.Core.Systems.KeySystem;
using Terraria;
using Terraria.DataStructures;
using Terraria.GameContent.Creative;
using Terraria.ID;

namespace Coralite.Content.Items.BossSummons
{
    public class MercuryWick : ModItem, IConsultableItem
    {
        public override string Texture => AssetDirectory.BossSummons + Name;

        public Knowledge GetKnowledge => CoraliteContent.GetKnowledge<ShadowBallKnowledge>();
        public int GetPageIndex => CoraliteNoteUIState.BookPanel.GetPageIndex<ShadowBallPage>();

        public override void SetStaticDefaults()
        {
            CreativeItemSacrificesCatalog.Instance.SacrificeCountNeededByItemId[Type] = 1;
            ItemID.Sets.SortingPriorityBossSpawns[Type] = 12;

            NPCID.Sets.MPAllowedEnemies[ModContent.NPCType<ShadowBall>()] = true;
        }

        public override void SetDefaults()
        {
            Item.maxStack = 99;
            Item.useAnimation = 30;
            Item.useTime = 30;
            Item.value = Item.buyPrice(0, 15);
            Item.useStyle = ItemUseStyleID.HoldUp;
            Item.rare = ItemRarityID.Orange;
            Item.shoot = ModContent.ProjectileType<SpawnProj>();
            Item.consumable = true;
        }

        public override void UpdateInventory(Player player)
        {
            KnowledgeSystem.CheckForUnlock<ShadowBallKnowledge>(Coralite.ShadowPurple);
        }

        public override bool CanUseItem(Player player)
        {
            if (!Main.dayTime)
            {
                return false;
            }

            foreach (var proj in Main.ActiveProjectiles)
            {
                if (proj.type == ModContent.ProjectileType<SpawnProj>())
                {
                    return false;
                }
            }

            return !NPC.AnyNPCs(ModContent.NPCType<ShadowBall>());
        }

        public override bool Shoot(Player player, EntitySource_ItemUse_WithAmmo source, Vector2 position, Vector2 velocity, int type, int damage, float knockback)
        {
            Projectile.NewProjectile(player.GetSource_FromThis(), player.Center + new Vector2(0, -SpawnProj.SplitPointDistance * (13) / 2), Vector2.Zero, ModContent.ProjectileType<SpawnProj>(), 0, 0, player.whoAmI);

            return false;
        }
    }
}
