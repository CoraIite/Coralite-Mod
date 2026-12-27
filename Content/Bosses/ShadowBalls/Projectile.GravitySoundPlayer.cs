using Coralite.Core;
using Coralite.Helpers;
using ReLogic.Utilities;
using Terraria;
using Terraria.Audio;

namespace Coralite.Content.Bosses.ShadowBalls
{
    public class GravitySoundPlayer : ModProjectile, IShadowBallProj
    {
        public override string Texture => AssetDirectory.Blank;

        private SlotId sound;

        public ref float Owner => ref Projectile.ai[0];

        public override void SetDefaults()
        {
            Projectile.tileCollide = false;
        }

        public override bool? CanDamage() => false;
        public override bool? Colliding(Rectangle projHitbox, Rectangle targetHitbox) => false;

        public override void AI()
        {
            if (!Owner.GetNPCOwner(out NPC owner, Projectile.Kill))
            {
                if (SoundEngine.TryGetActiveSound(sound, out var result2))
                    result2.Stop();
                return;
            }

            Projectile.Center = owner.Center;

            if (Projectile.ai[1] == 0)
            {
                sound = Helper.PlayPitched(AssetDirectory.Sounds.ShadowBall + "GravitySuck", 0.15f, -0.2f, Projectile.Center, s => s with { IsLooped = true }, 1);
            }

            if (SoundEngine.TryGetActiveSound(sound, out var result))
            {
                result.Volume = Helper.Clamp(Projectile.ai[1] / 30f, 0, 1);
            }

            Projectile.ai[1]++;
        }

        public override bool PreDraw(ref Color lightColor) => false;

        public void StopAttack()
        {
            if (SoundEngine.TryGetActiveSound(sound, out var result2))
                result2.Stop();
            Projectile.Kill();
        }
    }
}
