using Coralite.Content.Bosses.ShadowBalls;
using Coralite.Content.CoraliteNotes;
using Coralite.Content.CoraliteNotes.ShadowChapter1;
using Coralite.Core;
using Coralite.Core.Systems.FlyingShieldSystem;
using Coralite.Core.Systems.KeySystem;
using Coralite.Helpers;
using InnoVault.PRT;
using Terraria;
using Terraria.ID;

namespace Coralite.Content.Items.Shadow
{
    public class ShadowShield : BaseFlyingShieldItem<ShadowShieldGuard>,IConsultableItem
    {
        public ShadowShield() : base(Item.sellPrice(0, 2), ItemRarityID.Orange, AssetDirectory.ShadowItems)
        {
        }

        public Knowledge GetKnowledge => CoraliteContent.GetKnowledge<ShadowBallKnowledge>();
        public int GetPageIndex => CoraliteNoteUIState.BookPanel.GetPageIndex<ShadowPage1>();

        public override void SetDefaults2()
        {
            Item.useTime = Item.useAnimation = 27;
            Item.shoot = ModContent.ProjectileType<ShadowShieldProj>();
            Item.knockBack = 2;
            Item.shootSpeed = 18;
            Item.damage = 38;
        }

        public override void AddRecipes()
        {
            CreateRecipe()
                .AddIngredient<MercuryHardware>(2)
                .AddIngredient<ShadowLiquid>(8)
                .AddTile(TileID.Anvils)
                .Register();
        }
    }

    public class ShadowShieldProj : BaseFlyingShield
    {
        public override string Texture => AssetDirectory.ShadowItems + "ShadowShield";

        public override void SetDefaults()
        {
            base.SetDefaults();
            Projectile.width = Projectile.height = 40;
        }

        public override void SetOtherValues()
        {
            flyingTime = 26;
            backTime = 6;
            backSpeed = 16;
            trailCachesLength = 8;
            trailWidth = 24 / 2;
        }

        public override Color GetColor(float factor)
        {
            return Coralite.ShadowPurple * factor;
        }

        public override void OnHitNPC(NPC target, NPC.HitInfo hit, int damageDone)
        {
            if (State != (int)FlyingShieldStates.JustHited && State != (int)FlyingShieldStates.Backing)
                SpawnShadowSplit(target);

            base.OnHitNPC(target, hit, damageDone);
        }

        public void SpawnShadowSplit(NPC target)
        {
            float dir = (target.Center - Projectile.Center).ToRotation();

            Vector2 direction = dir.ToRotationVector2();

            int damage1 = (int)(Projectile.damage * 0.6f);

            Projectile.NewProjectileFromThis<ShadowShieldSpit>(Vector2.Lerp(Projectile.Center, target.Center, 0.4f), direction.RotatedBy(Main.rand.NextFromList(-MathHelper.PiOver2, MathHelper.PiOver2) + Main.rand.NextFloat(-0.7f, 0.7f)), damage1, Projectile.knockBack * 0.3f);
        }
    }

    public class ShadowShieldGuard : BaseFlyingShieldGuard
    {
        public override string Texture => AssetDirectory.ShadowItems + "ShadowShield";

        public override void SetDefaults()
        {
            base.SetDefaults();
            Projectile.width = 42;
            Projectile.height = 54;
        }

        public override void SetOtherValues()
        {
            damageReduce = 0.1f;
        }
    }

    public class ShadowShieldSpit : ModProjectile
    {
        public override string Texture => AssetDirectory.Blank;

        public ShadowSplit split;

        public ref float Width => ref Projectile.ai[1];
        public ref float Timer => ref Projectile.ai[2];

        public override bool ShouldUpdatePosition() => false;


        public override void SetDefaults()
        {
            Projectile.width = 40;
            Projectile.height = 7 * 24;
            Projectile.penetrate = -1;
            Projectile.usesLocalNPCImmunity = true;
            Projectile.localNPCHitCooldown = 20;
            Projectile.tileCollide = false;
            Projectile.friendly = true;
        }

        public override bool? Colliding(Rectangle projHitbox, Rectangle targetHitbox)
        {
            if (Timer<12)
            {
                return false;
            }
            float a = 0;
            Vector2 dir = Projectile.velocity * 3 * Width;
            return Collision.CheckAABBvLineCollision(targetHitbox.TopLeft(), targetHitbox.Size(), Projectile.Center + dir, Projectile.Center - dir, 32, ref a);
        }

        public override void AI()
        {
            const int splitTime = 12;
            if (!VaultUtils.isServer)
            {
                if (split == null)
                {
                    Width = Main.rand.Next(28, 40);
                    split = new ShadowSplit(8, Projectile.velocity);
                    split.InitSplit(Projectile.Center, (int)Width, 9);
                }

                if (Timer <= splitTime)
                {
                    SpawnParticle(Vector2.Lerp(split.SplitPos[0], split.SplitPos[^1], Timer / splitTime), Helper.NextVec2Dir(1, 2));

                    split.SplitDistance = Timer / splitTime;
                }
                else if (Timer < splitTime + 20)
                {

                }
                else if (Timer < splitTime + 20 + splitTime)
                {
                    split.SplitWidthFactor = 1 - (Timer - splitTime - 20) / splitTime;
                }
                else
                    Projectile.Kill();
            }

            Timer++;
        }

        private void SpawnParticle(Vector2 basePos, Vector2 vel)
        {
            int type = Main.rand.NextFromList(0, 0, 0, 1, 1);
            type = type switch
            {
                0 => PRTLoader.GetParticleID<SmallBlackBall>(),
                1 => PRTLoader.GetParticleID<MiddleBlackBall>(),
                _ => PRTLoader.GetParticleID<BigBlackBall>(),
            };

            PRTLoader.NewParticle(basePos + Main.rand.NextVector2Circular(32, 32), vel, type, Color.White, Scale: 1);
        }

        public override void OnHitNPC(NPC target, NPC.HitInfo hit, int damageDone)
        {
            if (Projectile.damage > 15)
            {
                Projectile.damage--;
            }
        }

        public override bool PreDraw(ref Color lightColor)
        {
            split?.DrawSplit(60, ShadowSplit.CommonSplitColor);
            return false;
        }
    }
}