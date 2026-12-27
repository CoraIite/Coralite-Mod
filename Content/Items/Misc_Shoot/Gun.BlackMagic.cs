using Coralite.Content.Items.HyacinthSeries;
using Coralite.Content.Items.LandOfTheLustrousSeries;
using Coralite.Content.Items.Materials;
using Coralite.Core;
using Coralite.Core.Configs;
using Coralite.Core.Loaders;
using Coralite.Core.Prefabs.Projectiles;
using Coralite.Helpers;
using InnoVault.Vectors;
using Microsoft.Xna.Framework.Graphics;
using System;
using Terraria;
using Terraria.DataStructures;
using Terraria.GameContent;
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
            Item.DefaultToRangedWeapon(ProjectileType<EternalBloomHeldProj>(), AmmoID.Bullet, 20, 16f, true);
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
            if (shootCount < 6)
            {
                return true;
            }

            shootCount = 0;
            Projectile.NewProjectile(source, position, velocity, ProjectileType<RubyBullet>(), damage * 2, knockback, player.whoAmI);

            return false;
        }

        public override void AddRecipes()
        {
            CreateRecipe()
                .AddIngredient<BloodyOrb>(5)
                .AddIngredient(ItemID.Ruby)
                .AddIngredient(ItemID.JungleRose)
                .AddIngredient(ItemID.SoulofNight, 8)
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

    public class RubyBullet : ModProjectile, IDrawPrimitive, IDrawNonPremultiplied
    {
        public override string Texture => AssetDirectory.LandOfTheLustrousSeriesItems + "LozengeProj";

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

            if (Helper.IsServer)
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

        public override void OnKill(int timeLeft)
        {
            if (VisualEffectSystem.HitEffect_SpecialParticles)
                for (int i = 0; i < 12; i++)
                {
                    Vector2 dir = Helper.NextVec2Dir();
                    RubyProj.SpawnTriangleParticle(Projectile.Center + (dir * Main.rand.NextFloat(6, 12)), dir * Main.rand.NextFloat(1f, 3f));
                }

            float rot = Main.rand.NextFloat(MathHelper.TwoPi);
            for (int i = 0; i < 5; i++)
            {
                Projectile.NewProjectileFromThis<RubyShape>(Projectile.Center, (rot + Main.rand.NextFloat(-0.3f, 0.3f)).ToRotationVector2() * Main.rand.NextFloat(14, 20), (int)(Projectile.damage * 0.35f), Projectile.knockBack * 0.3f);
                rot += MathHelper.TwoPi / 5;
            }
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

    public class RubyShape : ModProjectile, IDrawAdditive
    {
        public override string Texture => AssetDirectory.Blank;
        public ref float Timer => ref Projectile.ai[0];

        public override void SetDefaults()
        {
            Projectile.DamageType = DamageClass.Ranged;
            Projectile.friendly = true;
            Projectile.timeLeft = 400;
            Projectile.width = Projectile.height = 16;
            Projectile.penetrate = -1;
            Projectile.tileCollide = true;
            Projectile.idStaticNPCHitCooldown = 10;
            Projectile.usesIDStaticNPCImmunity = true;
            Projectile.ignoreWater = true;
        }

        public override void AI()
        {
            Projectile.velocity *= 0.93f;
            Timer++;

            if (Main.rand.NextBool())
            {
                Projectile.SpawnTrailDust(DustID.RedTorch, Main.rand.NextFloat(0.2f, 0.4f));
            }

            float length = Projectile.velocity.Length();
            if (length < 1f * 1f)
            {
                Projectile.Kill();
            }

            Projectile.rotation += MathF.Sign(Projectile.velocity.X) * length / 60;
        }

        public override bool OnTileCollide(Vector2 oldVelocity)
        {
            Projectile.TileReflect(oldVelocity, 0.95f);
            return false;
        }

        public override void OnHitNPC(NPC target, NPC.HitInfo hit, int damageDone)
        {
            Projectile.velocity *= 0.9f;
            Projectile.damage = (int)(Projectile.damage * 0.95f);
        }

        public override void OnKill(int timeLeft)
        {
            if (VisualEffectSystem.HitEffect_Dusts)
                for (int i = 0; i < 4; i++)
                {
                    Dust d = Dust.NewDustPerfect(Projectile.Center, DustID.RedTorch, Helper.NextVec2Dir(2, 4), Scale: Main.rand.NextFloat(1f, 1.5f));
                    d.noGravity = true;
                }

            if (VisualEffectSystem.HitEffect_SpecialParticles)
                for (int i = 0; i < 3; i++)
                {
                    Vector2 dir = Helper.NextVec2Dir();
                    RubyProj.SpawnTriangleParticle(Projectile.Center + (dir * Main.rand.NextFloat(6, 12)), dir * Main.rand.NextFloat(1f, 3f));
                }
        }

        public override bool PreDraw(ref Color lightColor)
        {
            Main.instance.LoadItem(ItemID.Ruby);
            Texture2D mainTex = TextureAssets.Item[ItemID.Ruby].Value;

            Main.spriteBatch.Draw(mainTex, Projectile.Center - Main.screenPosition, null, lightColor, Projectile.rotation,
                mainTex.Size() / 2, Projectile.scale, 0, 0);
            return false;
        }

        public virtual void DrawAdditive(SpriteBatch spriteBatch)
        {
            Color color = RubyProj.brightC;

            Vector2 startPos = Projectile.Center - Main.screenPosition;

            float factor = Timer / 10;
            float fadeFactor = Math.Abs(factor - MathF.Truncate(factor));
            float rot = ((int)factor) * MathHelper.TwoPi / 3;

            for (int i = 0; i < 3; i++)
                Helper.DrawPrettyStarSparkle(1, 0, startPos, color, Color.White
                , fadeFactor, 0, 0.25f, 0.75f, 1, rot, new Vector2(4f, 2f), Vector2.One);
        }
    }
}
