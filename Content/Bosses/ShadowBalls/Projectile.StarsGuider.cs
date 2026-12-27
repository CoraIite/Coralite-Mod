using Coralite.Content.Particles;
using Coralite.Core;
using Coralite.Core.Loaders;
using Coralite.Core.Systems.BossStateSystem;
using Coralite.Helpers;
using InnoVault.PRT;
using Microsoft.Xna.Framework.Graphics;
using System;
using System.Collections.Generic;
using Terraria;
using Terraria.ID;

namespace Coralite.Content.Bosses.ShadowBalls
{
    public class StarsGuider : CoraliteBossHostileProj, IShadowBallProj
    {
        public override string Texture => AssetDirectory.Lasers + "MultLines";

        public const float ArcHalfAngle = 1.2f;

        public const int ArcLineWidth = 16 * 18;
        public const int MeteorShowerWidth = 16 * 30;

        public ref float Style => ref Projectile.ai[0];
        public ref float Distance => ref Projectile.ai[1];
        public ref float WarnTime => ref Projectile.ai[2];

        public ref float LineWidth => ref Projectile.localAI[0];
        public ref float Timer => ref Projectile.localAI[1];
        public ref float LinePercent => ref Projectile.localAI[2];

        public float alpha = 1;

        public override void SetStaticDefaults()
        {
            ProjectileID.Sets.DrawScreenCheckFluff[Type] = 3000;
        }

        public override void SetDefaults()
        {
            Projectile.width = Projectile.height = 32;
            Projectile.tileCollide = false;
            Projectile.timeLeft = 3600;
        }

        public override bool ShouldUpdatePosition() => false;

        public override bool? CanDamage() => false;

        public override void AI()
        {
            switch (Style)
            {
                default:
                case 0:
                    if (Timer == 0)
                        Projectile.rotation = (Owner.Center - Projectile.Center).ToRotation();

                    LineWidth = ArcLineWidth;
                    if (Timer < 30)//生成十字星星
                    {
                        for (int i = 0; i < 2; i++)
                        {
                            var p = PRTLoader.NewParticle<CrossLightParticle>(Projectile.Center + (Projectile.rotation - ArcHalfAngle + ArcHalfAngle * 2 * LinePercent + Main.rand.NextFloat(-0.1f, 0.1f)).ToRotationVector2() * (Distance + Main.rand.NextFloat(-LineWidth * 0.2f, LineWidth * 0.2f)), Vector2.Zero, new Color(180, 210, 81) * 0.3f, Main.rand.NextFloat(0.4f, 1));
                            p.maxTime = Main.rand.Next(16, 32);
                            p.Rotation = MathHelper.PiOver4;
                        }
                    }

                    if (Timer > 30 && Timer < WarnTime + 50 && Timer % 4 == 0)
                    {
                        SpawnStars_Starline();
                    }
                    break;
                case 1:
                    {
                        LineWidth = MeteorShowerWidth;
                        Projectile.rotation = Projectile.velocity.ToRotation();

                        if (Timer < 30)//生成十字星星
                        {
                            for (int i = 0; i < 2; i++)
                            {
                                var p = PRTLoader.NewParticle<CrossLightParticle>(
                                    Projectile.Center
                                    + Projectile.rotation.ToRotationVector2() * Distance * LinePercent
                                    + (Projectile.rotation + MathHelper.PiOver2).ToRotationVector2() * Main.rand.NextFloat(-LineWidth * 0.2f, LineWidth * 0.2f),
                                    Vector2.Zero, new Color(180, 210, 81) * 0.3f, Main.rand.NextFloat(0.4f, 1));
                                p.maxTime = Main.rand.Next(16, 32);
                                //p.Rotation = MathHelper.PiOver4;
                            }
                        }

                        if (Timer > 30 && Timer < WarnTime + 50 && Timer % 4 == 0)
                        {
                            SpawnStars_MeteorShower();
                        }
                    }
                    break;
                case 2:
                    Projectile.rotation = (Owner.Center - Projectile.Center).ToRotation();
                    LineWidth = 16 * 8;
                    if (Timer < 30)//生成十字星星
                    {
                        for (int i = 0; i < 2; i++)
                        {
                            var p = PRTLoader.NewParticle<CrossLightParticle>(Projectile.Center + (Projectile.rotation - ArcHalfAngle + ArcHalfAngle * 2 * LinePercent + Main.rand.NextFloat(-0.1f, 0.1f)).ToRotationVector2() * (Distance + Main.rand.NextFloat(-LineWidth * 0.2f, LineWidth * 0.2f)), Vector2.Zero, new Color(180, 210, 81) * 0.3f, Main.rand.NextFloat(0.4f, 1));
                            p.maxTime = Main.rand.Next(16, 32);
                            p.Rotation = MathHelper.PiOver4;
                        }
                    }

                    if (Timer > 30 && Timer < WarnTime + 50 && Timer % 4 == 0)
                    {
                        SpawnStars_Starline();
                    }
                    break;
                case 3:
                    {
                        LineWidth = 16 * 8;
                        Projectile.rotation = Projectile.velocity.ToRotation();

                        if (Timer < 30)//生成十字星星
                        {
                            for (int i = 0; i < 2; i++)
                            {
                                var p = PRTLoader.NewParticle<CrossLightParticle>(
                                    Projectile.Center
                                    + Projectile.rotation.ToRotationVector2() * Distance * LinePercent
                                    + (Projectile.rotation + MathHelper.PiOver2).ToRotationVector2() * Main.rand.NextFloat(-LineWidth * 0.2f, LineWidth * 0.2f),
                                    Vector2.Zero, new Color(180, 210, 81) * 0.3f, Main.rand.NextFloat(0.4f, 1));
                                p.maxTime = Main.rand.Next(16, 32);
                                //p.Rotation = MathHelper.PiOver4;
                            }
                        }

                        if (Timer > 30 && Timer < WarnTime + 50 && Timer % 4 == 0)
                        {
                            SpawnStars_MeteorShower();
                        }
                    }
                    break;

            }

            Timer++;
            if (Timer < 30)
                LinePercent = Helper.SqrtEase(Timer / 30f);
            else if (Timer < 30 + WarnTime)
                LinePercent = 1;
            else if (Timer < 30 + WarnTime + 30)
                alpha = 1 - Helper.SqrtEase((Timer - 30 - WarnTime) / 30f);
            else
                Projectile.Kill();
        }

        public void StopAttack()
        {
            if (Timer < WarnTime + 30)
                Timer = 30 + WarnTime;
        }

        public void SpawnStars_Starline()
        {
            Vector2 dir = (Owner.Center - Projectile.Center).SafeNormalize(Vector2.Zero);
            //for (int i = 0; i < howmany; i++)
            {
                float totalR = ArcHalfAngle * 2 + Main.rand.NextFloat(-0.3f, 0.3f);

                Vector2 pos = Projectile.Center + dir.RotatedBy(-totalR / 2) * (Distance + Main.rand.NextFloat(-LineWidth * 0.35f, LineWidth * 0.35f));

                Projectile.NewProjectileFromThis<ShadowStar>(pos, Vector2.Zero, Helper.GetProjDamage(60, 65, 100), 0, ai0: 0, ai1: Projectile.whoAmI, ai2: totalR / (30 + 60 + 30) * Main.rand.NextFloat(0.9f, 1.4f));
            }
        }

        public void SpawnStars_MeteorShower()
        {
            Vector2 dir = Projectile.velocity;
            Vector2 n = Projectile.velocity.RotatedBy(-MathHelper.PiOver2);
            //for (int i = 0; i < howmany; i++)
            {
                Vector2 pos = Projectile.Center + n * (Main.rand.NextFloat(-LineWidth * 0.4f, LineWidth * 0.4f));
                int runTime = Main.rand.Next(10, 30);
                float speed = Distance / (30 + runTime + 30);

                Projectile.NewProjectileFromThis<ShadowStar>(pos, dir * speed, Helper.GetProjDamage(60, 65, 100), 0, ai0: 1, ai1: Projectile.whoAmI, ai2: runTime);
            }
        }

        public override bool PreDraw(ref Color lightColor)
        {
            if (LinePercent > 0)
            {
                CoraliteSystem.InitBars();
                Texture2D mainTex = Projectile.GetTextureValue();

                List<ColoredVertex> bars = Style switch
                {
                    1 or 3 => PrepareMeteorShowerBars(mainTex),
                    _ => PrepareArcBars(mainTex),
                };

                Effect effect = ShaderLoader.GetShader("ShadowLaser");
                effect.Parameters["uTime"].SetValue(Main.GlobalTimeWrappedHourly * 1.5f + Projectile.whoAmI * 0.2143f);
                effect.Parameters["transformMatrix"].SetValue(VaultUtils.GetTransfromMatrix());
                effect.Parameters["sampleTexture"].SetValue(mainTex);
                effect.Parameters["gradientTexture"].SetValue(CoraliteAssets.Misc.White32x32.Value);
                effect.Parameters["extTexture"].SetValue(CoraliteAssets.Laser.EnergyFlow.Value);
                effect.Parameters["warptTexture"].SetValue(CoraliteAssets.Distortion.Twist.Value);
                effect.Parameters["cOff"].SetValue(0.05f);

                Main.graphics.GraphicsDevice.SamplerStates[0] = SamplerState.PointWrap;
                Main.graphics.GraphicsDevice.BlendState = BlendState.AlphaBlend;
                foreach (EffectPass pass in effect.CurrentTechnique.Passes)
                {
                    pass.Apply();
                    Main.graphics.GraphicsDevice.DrawUserPrimitives(PrimitiveType.TriangleStrip,
                        bars.ToArray(), 0, bars.Count - 2);
                }

            }

            return false;
        }

        public List<ColoredVertex> PrepareArcBars(Texture2D mainTex)
        {
            const int pointCounts = 60;

            List<ColoredVertex> bars = CoraliteSystem.Vertexes;

            float per = 2f * (pointCounts + 1) / mainTex.Width;
            float centerAngle = Projectile.rotation;
            float currAngle = ArcHalfAngle * 2 * MathHelper.Clamp(LinePercent, 0f, 1f);
            float radius = Distance;

            for (int i = 0; i <= pointCounts; i++)
            {
                float factor = i / (float)pointCounts;
                float angle = centerAngle - ArcHalfAngle + (currAngle * factor);

                Vector2 dir = angle.ToRotationVector2();

                Vector2 center = Projectile.Center + dir * radius;
                float f = MathF.Sin(factor * MathHelper.Pi);
                Vector2 width = dir * LineWidth / 2;
                Color color = Color.White * (0.3f * f * alpha);
                float u = (1f - factor) * per;

                bars.Add(new(center - width, color, new Vector2(u, 0f)));
                bars.Add(new(center + width, color, new Vector2(u, 1f)));
            }

            return bars;
        }

        public List<ColoredVertex> PrepareMeteorShowerBars(Texture2D mainTex)
        {
            const int pointCounts = 60;

            List<ColoredVertex> bars = CoraliteSystem.Vertexes;

            float per = 2f * (pointCounts + 1) / mainTex.Width;
            float totalLength = Distance * LinePercent;
            Vector2 dir = Projectile.rotation.ToRotationVector2();
            Vector2 n = (Projectile.rotation - MathHelper.PiOver2).ToRotationVector2() * LineWidth / 2;

            for (int i = 0; i <= pointCounts; i++)
            {
                float factor = i / (float)pointCounts;

                float length = factor * totalLength;

                Vector2 center = Projectile.Center + dir * length;
                float f = MathF.Sin(factor * MathHelper.Pi);
                Color color = Color.White * (0.3f * f * alpha);
                float u = (1f - factor) * per;

                bars.Add(new(center - n, color, new Vector2(u, 0f)));
                bars.Add(new(center + n, color, new Vector2(u, 1f)));
            }

            return bars;
        }
    }
}