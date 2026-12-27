using Coralite.Core;
using Coralite.Core.Loaders;
using Coralite.Helpers;
using InnoVault.PRT;
using InnoVault.Vectors;
using Microsoft.Xna.Framework.Graphics;
using System.Collections.Generic;
using Terraria;

namespace Coralite.Content.Bosses.ShadowBalls
{
    public class DragProj : ModProjectile, IDrawPrimitive, IDrawWarp, IShadowBallProj
    {
        public override string Texture => AssetDirectory.Blank;

        public ref float NpcIndex => ref Projectile.ai[0];
        public ref float State => ref Projectile.ai[1];
        public ref float Timer => ref Projectile.ai[2];
        public ref float Alpha => ref Projectile.localAI[0];
        public ref float LerpValue => ref Projectile.localAI[1];

        public ShadowSplit split;
        public Vector2[] WarpPos;

        private StrokeStyle DragEffectStyle;

        public override bool ShouldUpdatePosition() => false;

        public override void SetDefaults()
        {
            Projectile.ignoreWater = true;
            Projectile.honeyWet = true;
            Projectile.tileCollide = false;
        }

        public override void AI()
        {
            if (!NpcIndex.GetNPCOwner(out NPC owner, Projectile.Kill))
                return;

            switch (State)
            {
                default:
                case 0://初始化
                    {
                        if (Helper.NotServer)
                        {
                            ShadowBall.SplitSound(Projectile.Center);
                            InitDrag();
                            InitSplit(owner);
                            InitWarp(owner);
                        }

                        State = 1;
                    }
                    break;
                case 1://裂隙正常打开
                    {
                        //更新吸收点
                        if (Timer <= 18)
                        {
                            SpawnParticle(Vector2.Lerp(split.SplitPos[0], split.SplitPos[^1], Timer / 18f), Helper.NextVec2Dir(1, 2));
                            split.SplitDistance = Timer / 18f;
                        }

                        Vector2 startPos = owner.Center;
                        Vector2 endPos = Vector2.Lerp(owner.Center, Projectile.Center, LerpValue);
                        Vector2 endPos2 = Vector2.Lerp(owner.Center, Projectile.Center, LerpValue / 0.7f);

                        if (Timer % 23 == 0)
                            Helper.PlayPitched(CoraliteSoundID.LaserSwing_Item15, Projectile.Center, volume: 0.2f);

                        for (int i = 0; i < 30; i++)
                        {
                            Projectile.oldPos[i] = Vector2.Lerp(startPos, endPos, i / 30f);
                            WarpPos[i] = Vector2.Lerp(startPos, endPos2, i / 30f);
                        }

                        if (Timer > 12)
                        {
                            SpawnParticle(startPos + Main.rand.NextVector2Circular(owner.width / 3, owner.height / 3), Helper.NextVec2Dir(1, 2));

                            if (LerpValue < 0.7f)
                            {
                                LerpValue += 0.03f;
                            }
                        }

                        if (Alpha < 1)
                        {
                            Alpha += 0.08f;
                            if (Alpha > 1)
                            {
                                Alpha = 1;
                            }
                        }

                        Timer++;
                    }
                    break;
                case 2://裂隙消失
                    {
                        Timer++;
                        split.SplitDistance = 1 - Timer / 25;

                        if (Timer > 25)
                            Projectile.Kill();
                    }
                    break;
            }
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

            PRTLoader.NewParticle(basePos + Main.rand.NextVector2Circular(12, 12), vel, type, Color.White, Scale: 1);
        }

        private void InitWarp(NPC owner)
        {
            if (!owner.boss)
                return;

            WarpPos = new Vector2[30];
        }

        private void InitSplit(NPC owner)
        {
            split = new ShadowSplit(9, (owner.Center - Projectile.Center).SafeNormalize(Vector2.Zero).RotatedBy(-MathHelper.PiOver2));
            split.InitSplit(Projectile.Center, owner.width / 4, owner.width / 10);
        }

        private void InitDrag()
        {
            Projectile.InitOldPosCache(30);
            DragEffectStyle ??= new StrokeStyle
            {
                Parameterization = StrokeParameterization.PointIndex,
                WidthFunction = DragTrailWidth,
                ColorFunction = DragTrailColor,
            };
        }

        public void TurnToFade()
        {
            State = 2;
            Timer = 0;
            Alpha = 0;
        }

        public void StopAttack()
        {
            TurnToFade();
        }

        public override bool PreDraw(ref Color lightColor)
        {
            if (!NpcIndex.GetNPCOwner(out NPC owner, Projectile.Kill))
                return false;

            split?.DrawSplit(owner.width * 0.6f, ShadowSplit.CommonSplitColor);

            return false;
        }

        public void DrawPrimitives()
        {
            if (Alpha == 0 || DragEffectStyle == null || State == 2)
                return;

            Effect effect = ShaderLoader.GetShader("ShadowStarsDissolve");

            effect.Parameters["baseTexture"].SetValue(CoraliteAssets.Trail.BoosterASP.Value);
            effect.Parameters["exTexture"].SetValue(CoraliteAssets.Laser.WaterFlow.Value);
            effect.Parameters["worldSize"].SetValue(new Vector2(Main.screenWidth, Main.screenHeight));
            effect.Parameters["uTime"].SetValue(Main.GlobalTimeWrappedHourly / 5);
            effect.Parameters["uExchange"].SetValue(0.9f);
            effect.Parameters["baseMult"].SetValue(0.87f);

            VectorRenderer.DrawStroke(Projectile.oldPos, DragEffectStyle, new VectorDrawOptions(VectorSpace.World, effect)
            {
                Blend = BlendState.AlphaBlend,
                MatrixParameter = "transformMatrix",
            });
        }

        private float DragTrailWidth(float t)
        {
            if (!NpcIndex.GetNPCOwner(out NPC owner))
                return 20f * 2f; //全宽
            return Helper.Lerp(owner.width / 2, 20, t) * 2f; //全宽
        }

        private Color DragTrailColor(float t, float side) => new Color(169, 60, 198) * Alpha;

        public void DrawWarp()
        {
            if (Alpha == 0 || WarpPos == null || State == 2)
                return;

            Texture2D Texture = CoraliteAssets.Laser.WaterFlow.Value;

            CoraliteSystem.InitBars();
            List<ColoredVertex> bars = CoraliteSystem.Vertexes;

            if (!NpcIndex.GetNPCOwner(out NPC owner, Projectile.Kill))
                return;

            Vector2 normal = (owner.Center - Projectile.Center).SafeNormalize(Vector2.Zero).RotatedBy(MathHelper.PiOver2);

            float r = (Projectile.Center - owner.Center).ToRotation() % 6.18f;
            float dir = (r >= 3.14f ? r - 3.14f : r + 3.14f) / MathHelper.TwoPi;

            for (int i = 0; i < 30; i++)
            {
                float factor = (float)i / 29;
                Color c;
                if (i < 3)
                    c = new Color(dir, 0.55f, 0f, Alpha * (i / 3f));
                else if (i > 23)
                    c = new Color(dir, 0.55f, 0f, Alpha * (1 - (i - 24) / 5f));
                else
                    c = new Color(dir, 0.55f, 0f, Alpha);

                Vector2 Center = WarpPos[i];
                Vector2 r2 = normal * Helper.Lerp(owner.width / 2, 20, factor);
                Vector2 Top = Center + r2;
                Vector2 Bottom = Center - r2;

                bars.Add(new(Top, c, new Vector3(factor, 0, 1)));
                bars.Add(new(Bottom, c, new Vector3(factor, 1, 1)));
            }

            Main.spriteBatch.End();
            Main.spriteBatch.Begin(SpriteSortMode.Immediate, BlendState.NonPremultiplied, SamplerState.PointWrap, DepthStencilState.Default, RasterizerState.CullNone);

            Effect effect = ShaderLoader.GetShader("ShadowWarp");

            effect.Parameters["uTransform"].SetValue(VaultUtils.GetTransfromMatrix());
            effect.Parameters["uTime"].SetValue(-Main.GlobalTimeWrappedHourly);

            effect.CurrentTechnique.Passes[0].Apply();
            Main.graphics.GraphicsDevice.SamplerStates[0] = SamplerState.PointWrap;

            Main.graphics.GraphicsDevice.Textures[0] = Texture;
            Main.graphics.GraphicsDevice.DrawUserPrimitives(PrimitiveType.TriangleStrip, bars.ToArray(), 0, bars.Count - 2);


            Main.spriteBatch.End();
            Main.spriteBatch.Begin(0, BlendState.AlphaBlend, Main.DefaultSamplerState, DepthStencilState.None, RasterizerState.CullNone, null, Main.GameViewMatrix.TransformationMatrix);
        }
    }
}
