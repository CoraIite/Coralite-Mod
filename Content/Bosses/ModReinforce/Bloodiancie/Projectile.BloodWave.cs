using Coralite.Content.Bosses.Rediancie;
using Coralite.Core;
using Coralite.Helpers;
using Terraria;

namespace Coralite.Content.Bosses.ModReinforce.Bloodiancie
{
    public class BloodWave : ModProjectile
    {
        public override string Texture => AssetDirectory.Blank;

        public override void SetDefaults()
        {
            Projectile.width = Projectile.height = 32;

            Projectile.friendly = false;
            Projectile.hostile = true;
            Projectile.netImportant = true;
            Projectile.scale = 1.6f;
            Projectile.aiStyle = -1;
            Projectile.penetrate = -1;
            Projectile.timeLeft = 600;
            Projectile.tileCollide = false;
            Projectile.ignoreWater = false;
        }

        public override bool? Colliding(Rectangle projHitbox, Rectangle targetHitbox) => false;

        public override void AI()
        {
            if ((int)Projectile.ai[0] % 10 == 0 && !Helper.IsClient)
            {
                int type = Main.rand.NextFromList(ModContent.ProjectileType<Rediancie_Explosion>(), ModContent.ProjectileType<Rediancie_BigBoom>());

                Projectile.NewProjectileFromThis(Projectile.Center + new Vector2(Main.rand.NextFloat(-16, 16), Main.rand.NextFloat(-80, 80)), Vector2.Zero, type, Helper.ScaleValueForDiffMode(40, 45, 50, 50), 8);
            }

            if (Projectile.ai[0] > 150)
            {
                //Projectile.NewProjectile(Projectile.GetSource_FromAI(), Projectile.Center,
                //    Vector2.Zero, ModContent.ProjectileType<Bloodiancie_BigBoom>(), Helpers.Helper.ScaleValueForDiffMode(40, 45, 50, 50), 8f);

                Projectile.Kill();
            }

            Projectile.ai[0]++;
        }

        public override void OnKill(int timeLeft)
        {
            if (!Helper.IsClient)
                Projectile.NewProjectileFromThis<Bloodiancie_BigBoom>(Projectile.Center,
                    Vector2.Zero, Helper.ScaleValueForDiffMode(40, 45, 50, 50), 8f);
        }

        public override bool PreDraw(ref Color lightColor) => false;
    }
}
