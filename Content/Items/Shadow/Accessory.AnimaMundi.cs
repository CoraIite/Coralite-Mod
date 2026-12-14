using Coralite.Content.Bosses.ShadowBalls;
using Coralite.Content.CoraliteNotes;
using Coralite.Content.CoraliteNotes.ShadowChapter1;
using Coralite.Content.ModPlayers;
using Coralite.Core;
using Coralite.Core.Attributes;
using Coralite.Core.Loaders;
using Coralite.Core.Prefabs.Items;
using Coralite.Core.Systems.KeySystem;
using Coralite.Helpers;
using InnoVault.PRT;
using InnoVault.Vectors;
using Microsoft.Xna.Framework.Graphics;
using System;
using Terraria;
using Terraria.ID;

namespace Coralite.Content.Items.Shadow
{
    [PlayerEffect]
    public class AnimaMundi() : BaseAccessory(ItemRarityID.Orange, Item.sellPrice(0, 4)), IDashable, IConsultableItem
    {
        public override string Texture => AssetDirectory.ShadowItems + Name;

        public float Priority => IDashable.AccessoryDashHigh;

        public Knowledge GetKnowledge => CoraliteContent.GetKnowledge<ShadowBallKnowledge>();
        public int GetPageIndex => CoraliteNoteUIState.BookPanel.GetPageIndex<ShadowPage1>();

        public bool Dash(Player Player, int DashDir)
        {
            var vel = DashDir switch
            {
                CoralitePlayer.DashRight => new Vector2(8, 0),
                CoralitePlayer.DashLeft => new Vector2(-8, 0),
                CoralitePlayer.DashDown => new Vector2(0, 8),
                CoralitePlayer.DashUp => new Vector2(0, -8),
                _ => Vector2.Zero
            };

            if (Main.myPlayer == Player.whoAmI)
            {
                Projectile.NewProjectile(Player.GetSource_Accessory(Item), Player.Center,
                    vel, ModContent.ProjectileType<AnimaMundiProj>(), Player.GetWeaponDamage(Item), Item.knockBack, Player.whoAmI);
                Projectile.NewProjectile(Player.GetSource_Accessory(Item), Player.Center,
                    Vector2.Zero, ModContent.ProjectileType<AnimaMundiSplit>(), Player.GetWeaponDamage(Item), Item.knockBack, Player.whoAmI, 180);
            }

            Player.AddImmuneTime(ImmunityCooldownID.General, 200);
            Player.immune = true;

            Player.GetModPlayer<CoralitePlayer>().DashDelay = 180 + 60 * 6;
            Player.GetModPlayer<CoralitePlayer>().DashTimer = 180;

            return true;
        }

        public override void SetDefaults()
        {
            base.SetDefaults();
            Item.damage = 50;
            Item.expert = true;
        }

        public override void UpdateAccessory(Player player, bool hideVisual)
        {
            if (player.TryGetModPlayer(out CoralitePlayer cp))
            {
                cp.AddDash(this);
                if (player.ownedProjectileCounts[ModContent.ProjectileType<AnimaMundiProj>()]>0)
                {
                    cp.AddEffect(nameof(AnimaMundi));
                    cp.AddEffect(MiscPlayerEffects.NoTileCollide);
                }
            }
        }
    }

    public class AnimaMundiSplit : ModProjectile
    {
        public override string Texture => AssetDirectory.Blank;

        public ShadowSplit split;

        public ref float SplitTime => ref Projectile.ai[0];
        public ref float Timer => ref Projectile.ai[2];

        public override void SetDefaults()
        {
            Projectile.width = 40;
            Projectile.height = 7 * 24;
            Projectile.penetrate = -1;
            Projectile.usesLocalNPCImmunity = true;
            Projectile.localNPCHitCooldown = -1;
            Projectile.tileCollide = false;
            Projectile.friendly = true;
        }

        public override void AI()
        {
            if (!VaultUtils.isServer)
            {
                if (split == null)
                {
                    split = new ShadowSplit(7, new Vector2(0, -1));
                    split.InitSplit(Projectile.Center, 24, 9);
                }

                if (Timer <= 16)
                {
                    SpawnParticle(Vector2.Lerp(split.SplitPos[0], split.SplitPos[^1], Timer / 16), Helper.NextVec2Dir(1, 2));

                    split.SplitDistance = Timer / 16f;
                }
                else if (Timer < 16 + SplitTime)
                {

                }
                else if (Timer < 16 + SplitTime + 16)
                {
                    split.SplitWidthFactor =1- (Timer - 16 - SplitTime) / 16;
                }
                else
                    Projectile.Kill();
            }

            Timer++;
        }

        private void SpawnParticle(Vector2 basePos, Vector2 vel)
        {
            int type = Main.rand.NextFromList(0, 0, 0, 1, 1, 1, 2);
            type = type switch
            {
                0 => PRTLoader.GetParticleID<SmallBlackBall>(),
                1 => PRTLoader.GetParticleID<MiddleBlackBall>(),
                _ => PRTLoader.GetParticleID<BigBlackBall>(),
            };

            PRTLoader.NewParticle(basePos + Main.rand.NextVector2Circular(32, 32), vel, type, Color.White, Scale: 1);
        }

        public override bool PreDraw(ref Color lightColor)
        {
            split?.DrawSplit(60, ShadowSplit.CommonSplitColor);
            return false;
        }
    }

    public class AnimaMundiProj : ModProjectile, IDrawPrimitive
    {
        public override string Texture => AssetDirectory.Blank;

        public ref float Timer => ref Projectile.ai[2];
        public ref float TrailWidth => ref Projectile.localAI[1];

        public StrokeStyle trailStyle;

        public override void SetDefaults()
        {
            Projectile.tileCollide = true;
            Projectile.width  = 32;
            Projectile.height = 16 * 3;
            Projectile.friendly = true;
            Projectile.penetrate = -1;
            Projectile.usesLocalNPCImmunity = true;
            Projectile.localNPCHitCooldown = 30;
        }

        public override void AI()
        {
            if (!VaultUtils.isServer && trailStyle == null)
            {
                trailStyle ??= new StrokeStyle
                {
                    Parameterization = StrokeParameterization.PointIndex,
                    WidthFunction = ShadowTrailWidth,
                    ColorFunction = ShadowTrailColor,
                };

                Projectile.InitOldPosCache(32);
            }

            if (Timer <= 20)
            {
                TrailWidth = Helper.X2Ease(Timer / 20f) * 48;
            }
            else if (Timer>160)
            {
                TrailWidth = (180-Timer) / 20f* 48;
            }

            Projectile.ShimmerReflect();
            Player owner = Main.player[Projectile.owner];

            owner.Center = Projectile.oldPos[^3];
            owner.velocity = Vector2.Zero;

            if (owner.controlLeft)
            {
                if (Projectile.velocity.X > -8)
                    Projectile.velocity.X -= 0.75f;
                if (Projectile.velocity.X > 0)
                    Projectile.velocity.X -= 0.5f;
            }
            else if (owner.controlRight)
            {
                if (Projectile.velocity.X < 8)
                    Projectile.velocity.X += 0.75f;
                if (Projectile.velocity.X < 0)
                    Projectile.velocity.X += 0.5f;
            }
            else
            {
                if (MathF.Abs(Projectile.velocity.X) > 4)
                {
                    Projectile.velocity.X *= 0.9f;
                }
            }

            if (owner.controlUp || owner.controlJump)
            {
                if (Projectile.velocity.Y > -8)
                    Projectile.velocity.Y -= 0.75f;
                if (Projectile.velocity.Y>0)
                    Projectile.velocity.Y -= 0.5f;
            }
            else if (owner.controlDown)
            {
                if (Projectile.velocity.Y < 8)
                    Projectile.velocity.Y += 0.75f;
                if (Projectile.velocity.Y < 0)
                    Projectile.velocity.Y += 0.5f;
            }
            else
                Projectile.velocity.Y *= 0.85f;

            if (!VaultUtils.isServer)
            {
                Projectile.UpdateOldPosCache();
                if (Timer % 8 == 0)
                {
                    PRTLoader.NewParticle(Projectile.oldPos[^6] + Main.rand.NextVector2Circular(8, 8), Helper.NextVec2Dir(0.2f, 0.5f), Main.rand.NextFromList(PRTLoader.GetParticleID<SmallBlackBall>(), PRTLoader.GetParticleID<MiddleBlackBall>()), Color.White * Main.rand.NextFloat(0.3f, 0.8f), 1);
                }
            }

            Timer++;
            if (Timer > 180)
            {
                Projectile.Kill();
                owner.velocity = Projectile.velocity;
            }
        }

        public override bool OnTileCollide(Vector2 oldVelocity)
        {
            Projectile.TileReflect(oldVelocity, 0.5f);
            return false;
        }

        public override void OnKill(int timeLeft)
        {
            for (int i = 0; i < 8; i++)
            {
                int type = Main.rand.NextFromList(0, 0, 0, 1, 1, 1, 2);
                type = type switch
                {
                    0 => PRTLoader.GetParticleID<SmallBlackBall>(),
                    1 => PRTLoader.GetParticleID<MiddleBlackBall>(),
                    _ => PRTLoader.GetParticleID<BigBlackBall>(),
                };

                PRTLoader.NewParticle(Projectile.Center + Main.rand.NextVector2Circular(32, 32), Helper.NextVec2Dir(1, 2), type, Color.White, Scale: 1);

            }
        }

        public override bool PreDraw(ref Color lightColor)
        {
            CoraliteAssets.LightBall.BallAlpha.Value.QuickCenteredDraw(Main.spriteBatch, Projectile.oldPos[^7] - Main.screenPosition, Color.Black, 0, TrailWidth / 48 * 0.3f);

            return false;
        }

        public void DrawPrimitives()
        {
            if (trailStyle == null)
                return;

            Effect effect = ShaderLoader.GetShader("StarsTrail");

            effect.Parameters["sampleTexture"].SetValue(CoraliteAssets.Trail.LightShot.Value);
            effect.Parameters["gradientTexture"].SetValue(ShadowProj.ShadowProjGradient.Value);
            effect.Parameters["worldSize"].SetValue(new Vector2(Main.screenWidth, Main.screenHeight));
            effect.Parameters["uTime"].SetValue(Main.GlobalTimeWrappedHourly / 5);
            effect.Parameters["uExchange"].SetValue(0.5f);

            VectorRenderer.DrawStroke(Projectile.oldPos, trailStyle, new VectorDrawOptions(VectorSpace.World, effect)
            {
                Blend = BlendState.AlphaBlend,
                MatrixParameter = "transformMatrix",
            });
        }

        private float ShadowTrailWidth(float t) => TrailWidth * 2f; //全宽
        private Color ShadowTrailColor(float t, float side) => Color.White;
    }
}
