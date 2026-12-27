using Coralite.Content.Bosses.ShadowBalls;
using Coralite.Core;
using Coralite.Core.Prefabs.Items;
using Coralite.Core.Systems.MagikeSystem;
using Coralite.Core.Systems.MagikeSystem.MagikeCraft;
using Coralite.Core.Systems.MagikeSystem.MagikeLevels;
using Coralite.Helpers;
using Microsoft.Xna.Framework.Graphics;
using Terraria;
using Terraria.GameContent.ItemDropRules;

namespace Coralite.Content.Items.Shadow
{
    [VaultLoaden(AssetDirectory.ShadowItems)]
    internal class ShadowBallBossBag : BaseBossBag, IMagikeCraftable
    {
        public override string Texture => AssetDirectory.ShadowItems + Name;

        public override Color OutLineColor => Coralite.ShadowPurple with { A = 50 } * 0.5f;

        public static ATex ShadowBallBossBagAnmi { get; private set; }

        public override bool NoGravity => true;

        public override void SetStaticDefaults()
        {
            base.SetStaticDefaults();
            //Main.RegisterItemAnimation(Type, new DrawAnimationVertical(3, 14));
            //ItemID.Sets.AnimatesAsSoul[Item.type] = true;
        }

        public override void ModifyItemLoot(ItemLoot itemLoot)
        {
            itemLoot.Add(ItemDropRule.NotScalingWithLuck(ModContent.ItemType<AnimaMundi>()));

            itemLoot.Add(ItemDropRule.Common(ModContent.ItemType<ShadowLiquid>(), 1, 15, 24));
            itemLoot.Add(ItemDropRule.Common(ModContent.ItemType<MercuryHardware>(), 1, 4, 7));
            itemLoot.Add(ItemDropRule.CoinsBasedOnNPCValue(ModContent.NPCType<ShadowBall>()));
        }

        public override bool PreDrawInInventory(SpriteBatch spriteBatch, Vector2 position, Rectangle frame, Color drawColor, Color itemColor, Vector2 origin, float scale)
        {
            ShadowBallBossBagAnmi.Value.QuickCenteredDraw(spriteBatch, new Rectangle(0, ((int)Main.timeForVisualEffects % (3 * 14)) / 3, 1, 14), position, 0, scale: scale);

            return false;
        }

        public override bool PreDrawInWorld(SpriteBatch spriteBatch, Color lightColor, Color alphaColor, ref float rotation, ref float scale, int whoAmI)
        {
            Texture2D texture = ShadowBallBossBagAnmi.Value;
            Rectangle frame = texture.Frame(1, 14, 0, ((int)Main.timeForVisualEffects % (3 * 14)) / 3);

            Vector2 frameOrigin = frame.Size() / 2f;
            Vector2 offset = new((Item.width / 2) - frameOrigin.X, Item.height - frame.Height);
            Vector2 drawPos = Item.position - Main.screenPosition + frameOrigin + offset;

            float time = Main.GlobalTimeWrappedHourly;
            float timer = (Item.timeSinceItemSpawned / 240f) + (time * 0.04f);

            time %= 4f;
            time /= 2f;

            if (time >= 1f)
                time = 2f - time;

            time = (time * 0.5f) + 0.5f;
            DrawOutline(spriteBatch, rotation, scale, texture, frame, frameOrigin, drawPos, time, timer);

            PostDrawOutline(drawPos, time);
            ShadowBallBossBagAnmi.Value.QuickCenteredDraw(spriteBatch, new Rectangle(0, ((int)Main.timeForVisualEffects % (3 * 14)) / 3, 1, 14), drawPos, 0, lightColor, scale: scale);

            return false;
        }

        public void AddMagikeCraftRecipe()
        {
            int cost = MagikeHelper.CalculateMagikeCost<ShadowLevel>(12, 60 * 4);

            MagikeRecipe.CreateCraftRecipe<ShadowBallBossBag, ShadowLiquid>(cost, resultItemStack: 34)
                .RegisterNewCraft<MercuryHardware>(cost, resultItemStack: 11)
                .RegisterNewCraft<ShadowBallMask>(MagikeHelper.CalculateMagikeCost<ShadowLevel>())
                .RegisterNewCraft<ShadowBallTrophy>(MagikeHelper.CalculateMagikeCost<ShadowLevel>(2, 120))
                .Register();
        }
    }
}
