using Coralite.Core;
using Coralite.Core.Configs;
using Coralite.Core.Systems.BossStateSystem;
using Coralite.Helpers;
using Terraria;
using Terraria.ID;

namespace Coralite.Content.Items.Shadow
{
    public class InvertedShadowBullet : CoraliteBossHostileProj
    {
        public override string Texture => AssetDirectory.ShadowBalls + "ShadowStar";

        private ref float Timer => ref Projectile.localAI[1];

        public const int TrailCount = 16;
        public int TexType = Main.rand.Next(3);

        public float alpha = 0;

        public override void SetDefaults()
        {
            Projectile.width = Projectile.height = 20;

            Projectile.extraUpdates = 1;
            Projectile.aiStyle = -1;
            Projectile.penetrate = 1;
            Projectile.timeLeft = 1800;

            Projectile.friendly = true;
            Projectile.netImportant = true;
            Projectile.tileCollide = false;
            Projectile.ignoreWater = true;
            Projectile.usesLocalNPCImmunity = true;
        }

        public override void Initialize()
        {
            Projectile.rotation = Projectile.velocity.ToRotation();

            Projectile.InitOldRotCache(TrailCount);
            Projectile.InitOldPosCache(TrailCount);
        }

        public override void AI()
        {
            Projectile.rotation = Projectile.velocity.ToRotation();

            if (Timer < 20)
                alpha = Helper.BezierEase(Timer / 20f);
            else
            {
                alpha = 1;
                if (Timer > 35)
                    Projectile.tileCollide = true;
                if (Main.rand.NextBool(2))
                {
                    Projectile.SpawnTrailDust(DustID.SilverCoin, Main.rand.NextFloat(0.01f, 0.15f), newColor: Color.White);
                }
            }

            Projectile.UpdateOldPosCache();
            Projectile.UpdateOldRotCache();
            Timer++;
        }

        public override void OnHitNPC(NPC target, NPC.HitInfo hit, int damageDone)
        {
            SpawnDust();
        }

        public override bool OnTileCollide(Vector2 oldVelocity)
        {
            SpawnDust();
            return base.OnTileCollide(oldVelocity);
        }

        public void SpawnDust()
        {
            if (VisualEffectSystem.HitEffect_Dusts)
            {
                float direction = Projectile.velocity.ToRotation();
                for (int i = 0; i < 8; i++)
                {
                    Dust dust = Dust.NewDustPerfect(Projectile.Center + Main.rand.NextVector2Circular(5, 5), DustID.SilverCoin, (direction + Main.rand.NextFloat(-0.4f, 0.4f)).ToRotationVector2() * Main.rand.Next(6, 8), 0, default, Main.rand.NextFloat(1.3f, 1.8f));
                    dust.noGravity = true;
                    dust = Dust.NewDustPerfect(Projectile.Center + Main.rand.NextVector2Circular(5, 5), DustID.SilverFlame, (direction + Main.rand.NextFloat(-0.4f, 0.4f)).ToRotationVector2() * Main.rand.Next(5, 7), 0, default, Main.rand.NextFloat(1.2f, 1.6f));
                    dust.noGravity = true;
                }
            }
        }

        public override bool PreDraw(ref Color lightColor)
        {
            if (Projectile.oldPos.Length != TrailCount)
            {
                return false;
            }

            Color trailColor = Color.Silver * alpha;
            Color c2 = Color.White * alpha;

            float length = 0.6f + TrailCount / 30f * 0.9f;
            float scale = 0.5f + TrailCount / 30f * 2.5f;

            Color lightGreen = new Color(230, 250, 81) * alpha;
            Color green = new Color(101, 209, 187) * alpha;

            for (int i = 0; i < TrailCount; i++)//绘制拖尾
            {
                float f = 1 - i / (float)TrailCount;
                Vector2 pos = Projectile.oldPos[i] - Main.screenPosition;
                Helper.DrawPrettyLine(1 - f, 0, pos, Color.Lerp(lightGreen, green, f), trailColor, f, 0, 0.01f, 0.4f, 1, Projectile.oldRot[i], scale, new Vector2(length, 1));
            }

            Helper.DrawPrettyStarSparkle(1, 0, Projectile.Center - Main.screenPosition, c2 with { A = 0 }, Color.White, 0.5f, 0, 0.5f, 0.5f, 1, 0, Vector2.One, Vector2.One * 0.8f);

            Projectile.QuickFrameDraw(new Rectangle(0, TexType, 1, 3), c2, 0);

            return false;
        }
    }

}
