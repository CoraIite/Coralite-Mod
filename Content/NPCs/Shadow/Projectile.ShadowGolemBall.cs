using Coralite.Core;
using Coralite.Helpers;
using Microsoft.Xna.Framework.Graphics;
using Terraria;
using Terraria.ID;

namespace Coralite.Content.NPCs.Shadow
{
    public class ShadowGolemBall : ModProjectile
    {
        public override string Texture => AssetDirectory.ShadowProjectiles + Name;

        public override void SetDefaults()
        {
            Projectile.width = Projectile.height = 32;
            Projectile.scale = 0.8f;
            Projectile.aiStyle = -1;
            Projectile.penetrate = 1;
            Projectile.timeLeft = 300;

            Projectile.friendly = false;
            Projectile.hostile = true;
            Projectile.netImportant = true;
            Projectile.tileCollide = true;
            Projectile.ignoreWater = true;
        }

        public override void AI()
        {
            Projectile.rotation += 0.03f;
            Projectile.UpdateFrameNormally(4, 3);
        }

        public override void OnHitPlayer(Player target, Player.HurtInfo info)
        {
            Projectile.Kill();
        }

        public override void OnKill(int timeLeft)
        {
            float direction = Projectile.velocity.ToRotation();
            for (int i = 0; i < 8; i++)
            {
                Dust dust = Dust.NewDustPerfect(Projectile.Center + Main.rand.NextVector2Circular(5, 5), DustID.Granite, (direction + Main.rand.NextFloat(-0.4f, 0.4f)).ToRotationVector2() * Main.rand.Next(6, 8), 0, default, Main.rand.NextFloat(1.3f, 1.8f));
                dust.noGravity = true;
            }
        }

        public override bool PreDraw(ref Color lightColor)
        {
            Texture2D maintex = Projectile.GetTextureValue();
            Rectangle rect = maintex.Frame(1, 4, 0, Projectile.frame);
            Vector2 origin = rect.Size() / 2;
            Vector2 position = Projectile.Center - Main.screenPosition;

            for (int i = 0; i < 4; i++)
            {
                Main.spriteBatch.Draw(maintex, position + (Main.GlobalTimeWrappedHourly + i * MathHelper.PiOver2).ToRotationVector2() * 3, rect, Coralite.ShadowPurple with { A = 0 } * 0.6f, Projectile.rotation, origin, Projectile.scale, SpriteEffects.None, 0f);
            }

            Main.spriteBatch.Draw(maintex, position, rect, Color.White * 0.9f, Projectile.rotation, origin, Projectile.scale, SpriteEffects.None, 0f);
            return false;
        }
    }
}
