using Coralite.Content.CoraliteNotes;
using Coralite.Content.CoraliteNotes.ShadowChapter1;
using Coralite.Core;
using Coralite.Core.Systems.KeySystem;
using Terraria;
using Terraria.DataStructures;
using Terraria.ID;

namespace Coralite.Content.Items.Shadow
{
    public class ShadowSickle : ModItem,IConsultableItem
    {
        public override string Texture => AssetDirectory.ShadowItems + Name;
        public Knowledge GetKnowledge => CoraliteContent.GetKnowledge<ShadowBallKnowledge>();
        public int GetPageIndex => CoraliteNoteUIState.BookPanel.GetPageIndex<ShadowPage1>();

        public override void SetStaticDefaults()
        {

        }

        public override void SetDefaults()
        {
            Item.height = Item.width = 40;
            Item.damage = 24;
            Item.useTime = 5;
            Item.useAnimation = 5;
            Item.knockBack = 0f;

            Item.value = Item.sellPrice(0, 3, 0, 0);
            Item.rare = ItemRarityID.Orange;
            Item.DamageType = DamageClass.Melee;
            Item.useStyle = ItemUseStyleID.Rapier;

            Item.autoReuse = true;
            Item.useTurn = false;
            Item.noUseGraphic = true;
            Item.noMelee = true;
            Item.channel = true;

            Item.shoot = ModContent.ProjectileType<ShadowSickleProj>();
        }

        public override bool Shoot(Player player, EntitySource_ItemUse_WithAmmo source, Vector2 position, Vector2 velocity, int type, int damage, float knockback)
        {
            if (Main.myPlayer == player.whoAmI)
                Projectile.NewProjectile(source, player.Center, Vector2.Zero, type, damage, knockback, player.whoAmI);
            return false;
        }

        public override void AddRecipes()
        {
            CreateRecipe()
                .AddIngredient<ShadowLiquid>( 12)
                .AddTile(TileID.Anvils)
                .Register();
        }

        //public override int ChoosePrefix(UnifiedRandom rand)
        //{
        //    return rand.NextFromList(PrefixID.Keen, PrefixID.Superior, PrefixID.Forceful, PrefixID.Broken,
        //        PrefixID.Damaged, PrefixID.Shoddy, PrefixID.Hurtful, PrefixID.Strong, PrefixID.Unpleasant,
        //        PrefixID.Weak, PrefixID.Ruthless, PrefixID.Godly, PrefixID.Demonic, PrefixID.Zealous, PrefixID.Quick,
        //        PrefixID.Deadly, PrefixID.Agile, PrefixID.Nimble, PrefixID.Murderous, PrefixID.Slow, PrefixID.Sluggish,
        //        PrefixID.Lazy, PrefixID.Annoying, PrefixID.Nasty, PrefixID.Dangerous, PrefixID.Savage, PrefixID.Sharp,
        //        PrefixID.Pointy, PrefixID.Tiny, PrefixID.Terrible, PrefixID.Dull, PrefixID.Unhappy, PrefixID.Bulky, PrefixID.Shameful,
        //        PrefixID.Heavy, PrefixID.Light, PrefixID.Legendary);
        //}

        public override bool AllowPrefix(int pre) => true;

        public override bool MeleePrefix() => true;
    }
}