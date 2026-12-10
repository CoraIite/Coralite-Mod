using Coralite.Content.Items.HyacinthSeries;
using Coralite.Content.Items.LandOfTheLustrousSeries;
using Coralite.Content.Items.Materials;
using Coralite.Core;
using Coralite.Core.Loaders;
using Coralite.Core.Prefabs.Projectiles;
using Coralite.Helpers;
using InnoVault.Vectors;
using Microsoft.Xna.Framework.Graphics;
using System;
using Terraria;
using Terraria.DataStructures;
using Terraria.ID;
using static Terraria.ModLoader.ModContent;

namespace Coralite.Content.Items.Misc_Shoot
{
    public class BlackMagic : ModItem
    {
        public override string Texture => AssetDirectory.Misc_Shoot + Name;

        public int shootCount;

        public override void SetDefaults()
        {
            Item.SetWeaponValues(57, 5.5f, 20);
            Item.DefaultToRangedWeapon(ProjectileType<EternalBloomHeldProj>(), AmmoID.Bullet, 9, 16f, true);
            Item.SetShopValues(Terraria.Enums.ItemRarityColor.LightPurple6, Item.sellPrice(0, 7));
            Item.rare = RarityType<BlackMagicRarity>();

            Item.useStyle = ItemUseStyleID.Rapier;
            Item.UseSound = CoraliteSoundID.Gun3_Item41;

            Item.useTurn = false;
            Item.noUseGraphic = true;
        }

        public override bool Shoot(Player player, EntitySource_ItemUse_WithAmmo source, Vector2 position, Vector2 velocity, int type, int damage, float knockback)
        {
            Projectile.NewProjectile(new EntitySource_ItemUse(player, Item), player.Center, Vector2.Zero, ProjectileType<BlackMagicHeldProj>(), 0, knockback, player.whoAmI);

            shootCount++;
            if (shootCount<6)
            {
                return true;
            }

            shootCount = 0;
            Projectile.NewProjectile(source, position, velocity, ProjectileType<RubyBullet>(), 0, knockback, player.whoAmI);

            return false;
        }

        public override void AddRecipes()
        {
            CreateRecipe()
                .AddIngredient<BloodyOrb>(5)
                .AddIngredient(ItemID.Ruby)
                .AddIngredient(ItemID.JungleRose)
                .AddIngredient(ItemID.SoulofNight,8)
                .AddTile(TileID.MythrilAnvil)
                .Register();
        }
    }

    public class BlackMagicRarity : ModRarity
    {
        public override Color RarityColor
        {
            get
            {
                float factor = Math.Abs(MathF.Sin(Main.GlobalTimeWrappedHourly * 2)) * 2;
                if (factor < 1)
                    return Color.Lerp(new Color(235, 96, 106), new Color(155, 68, 100), factor);
                return Color.Lerp(new Color(155, 68, 100), new Color(82, 97, 121), factor - 1);
            }
        }
    }

    public class BlackMagicHeldProj : BaseGunHeldProj
    {
        public BlackMagicHeldProj() : base(0.2f, 24, -8, AssetDirectory.Misc_Shoot) { }

        public override void ModifyAI(float factor)
        {
            Lighting.AddLight(Projectile.Center, new Vector3(0.5f, 0.1f, 0.1f));
        }
    }

    public class RubyBullet : ModProjectile, IDrawPrimitive,IDrawNonPremultiplied
    {
        public override string Texture => AssetDirectory.LandOfTheLustrousSeriesItems+ "LozengeProj";

        private StrokeStyle trailStyle;
        public Vector2 rand = Main.rand.NextVector2CircularEdge(64, 64);

        public bool init = true;

        public override void SetDefaults()
        {
            Projectile.DamageType = DamageClass.Ranged;
            Projectile.width = Projectile.height = 20;
            Projectile.friendly = true;
            Projectile.timeLeft = 300;
            Projectile.extraUpdates = 1;
            CoraliteSets.Projectiles.Reflectable[Type] = true;
        }

        public override void AI()
        {
            Projectile.ShimmerReflect();

            if (VaultUtils.isServer)
                return;

            const int trailCount = 14;

            trailStyle ??= new StrokeStyle
            {
                Parameterization = StrokeParameterization.PointIndex,
                WidthFunction = TrailWidth,
                ColorFunction = TrailColor,
            };

            if (init)
            {
                Projectile.InitOldPosCache(trailCount);
                Projectile.InitOldRotCache(trailCount);
                init = false;
            }

            Projectile.rotation = Projectile.velocity.ToRotation();
            Projectile.UpdateFrameNormally(8, 19);
            Projectile.UpdateOldPosCache();
            Projectile.UpdateOldRotCache();

            Lighting.AddLight(Projectile.Center, new Vector3(0.5f, 0.1f, 0.1f));

            if (Projectile.timeLeft % 3 == 0)
                SpawnTriangleParticle(Projectile.Center + Main.rand.NextVector2Circular(12, 12), Projectile.velocity * Main.rand.NextFloat(0.2f, 0.4f));
            if (Main.rand.NextBool(5))
                Projectile.SpawnTrailDust(8f, DustID.RedTorch, Main.rand.NextFloat(0.2f, 0.4f));
        }

        private float TrailWidth(float t) => Helper.Lerp(0, 12, t) * 2f; //全宽

        private Color TrailColor(float t, float side)
        {
            return Color.Lerp(Color.Transparent, RubyProj.brightC * 0.5f, t);
        }

        public static void SpawnTriangleParticle(Vector2 pos, Vector2 velocity)
        {
            Color c1 = RubyProj.highlightC;
            c1.A = 125;
            Color c2 = RubyProj.brightC;
            c2.A = 125;
            Color c3 = RubyProj.darkC;
            c3.A = 100;
            Color c = Main.rand.NextFromList(RubyProj.highlightC, RubyProj.brightC, c1, c2, c3);
            CrystalTriangle.Spawn(pos, velocity, c, 9, Main.rand.NextFloat(0.05f, 0.3f));
        }

        public override bool PreDraw(ref Color lightColor)
        {
            return false;
        }

        public void DrawPrimitives()
        {
            if (trailStyle == null)
                return;

            Effect effect = ShaderLoader.GetShader("Flow2");

            effect.Parameters["uTime"].SetValue(Main.GlobalTimeWrappedHourly);
            effect.Parameters["uTextImage"].SetValue(CoraliteAssets.Laser.EnergyFlowSPA.Value);

            VectorRenderer.DrawStroke(Projectile.oldPos, trailStyle, new VectorDrawOptions(VectorSpace.World, effect)
            {
                Blend = BlendState.AlphaBlend,
                MatrixParameter = "transformMatrix",
            });
        }

        public void DrawNonPremultiplied(SpriteBatch spriteBatch)
        {
            rand.X += 0.15f;

            Helper.DrawCrystal(spriteBatch, Projectile.frame, Projectile.Center + rand, Vector2.One
                , ((float)(Main.timeForVisualEffects + Projectile.timeLeft) * (Main.gamePaused ? 0.02f : 0.01f)) + (Projectile.whoAmI / 3f)
                , RubyProj.highlightC, RubyProj.brightC, RubyProj.darkC, () =>
                {
                    Texture2D mainTex = Projectile.GetTextureValue();
                    spriteBatch.Draw(mainTex, Projectile.Center, null, Color.White, Projectile.rotation, mainTex.Size() / 2, Projectile.scale, 0, 0);
                }, sb =>
                {
                    sb.End();
                    sb.Begin(SpriteSortMode.Deferred, BlendState.NonPremultiplied, SamplerState.PointWrap, DepthStencilState.None, RasterizerState.CullNone, null, Main.GameViewMatrix.TransformationMatrix);
                });
        }
    }

    public class RubyShape
    {

    }
}
