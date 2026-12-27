using Coralite.Content.Particles;
using Coralite.Core;
using Coralite.Helpers;
using InnoVault.PRT;
using Terraria;

namespace Coralite.Content.Bosses.ShadowBalls
{
    public class StarCrown : ModProjectile, IDrawOnShadowBall, IShadowBallProj
    {
        public override string Texture => AssetDirectory.Blank;
        private ref float OwnerIndex => ref Projectile.ai[0];
        private ref float TotalTime => ref Projectile.ai[1];
        private ref float F => ref Projectile.ai[2];

        private ref float Timer => ref Projectile.localAI[2];

        //星星连线
        public PRTGroup group;
        public Particle lastStar;

        public override void SetDefaults()
        {
            Projectile.tileCollide = false;
        }

        public override void AI()
        {
            if (!OwnerIndex.GetNPCOwner<ShadowBall>(out NPC owner, Projectile.Kill))
            {
                return;
            }
            SetCenter(owner);

            if (Timer < 30)
            {
                F = Timer / 30f * 0.5f;
            }
            else if (Timer > TotalTime - 30)
            {
                F = 0.5f + (Timer - TotalTime + 30) / 30;
            }
            else
            {
                group ??= new PRTGroup();
                if ((Timer - 30) % 9 == 0)
                {
                    int count = (int)(((Timer - 30) / 9) % 7);
                    const int halfWidth = 130;
                    var p = group.NewParticle<StarChain_PrettyStar>(Projectile.Center + new Vector2(-halfWidth + halfWidth * 2 * count / 6f, Main.rand.NextFloat(-30, 30)), Vector2.Zero, new Color(230, 250, 81), 0.01f);

                    p.Alpha = 0.9f;
                    p.TargetScale = 0.8f;
                    p.ShineTime = 16;
                    p.FadeTime = 9;
                    p.LineWidth = 20;

                    if (count != 0)
                        p.ChainedParticle = lastStar;

                    lastStar = p;
                }
            }
            if (Timer > TotalTime)
            {
                Projectile.Kill();
            }

            if (group != null)
            {
                group.Update();
                foreach (var p in group)
                    p.Position += Projectile.position - Projectile.oldPosition;
            }
            Timer++;
        }

        public virtual void SetCenter(NPC owner)
        {
            Projectile.Center = owner.Center + new Vector2(0, -140);
        }

        public void StopAttack()
        {
            if (Timer < TotalTime - 30)
            {
                Timer = TotalTime - 30;
            }
        }

        public override bool PreDraw(ref Color lightColor)
        {
            return false;
        }

        public void Draw()
        {
            Vector2 pos = Projectile.Center - Main.screenPosition;
            Color lightGreen = new Color(230, 250, 151) * 0.5f;
            Color green = new Color(181, 209, 157) * 0.5f;

            for (int i = 0; i < 3; i++)
                Helper.DrawPrettyStarSparkle(1, 0, pos, lightGreen, green, F, 0, 0.5f, 0.5f, 1, 0, new Vector2(1.4f, 1) * (4 - i), Vector2.One * (2.5f - i / 3f * 1.5f));

            for (int i = 0; i < 3; i++)
                Helper.DrawPrettyStarSparkle(1, 0, pos, lightGreen, green, F, 0, 0.5f, 0.5f, 1, MathHelper.PiOver4, Vector2.One * 0.6f * (4 - i), Vector2.One * 0.6f * (3 - 1));

            group?.Draw(Main.spriteBatch);
        }
    }

    public class StarCrownP2 : StarCrown
    {
        public override void SetCenter(NPC owner)
        {
            Projectile.Center = owner.Center + new Vector2(0, -80);
        }

        public override bool PreDraw(ref Color lightColor)
        {
            Draw();
            return false;
        }
    }
}
