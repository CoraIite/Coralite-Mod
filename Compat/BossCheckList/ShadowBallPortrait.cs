using Coralite.Content.Bosses.ShadowBalls;
using Coralite.Helpers;
using Microsoft.Xna.Framework.Graphics;
using System;
using System.Collections.Generic;
using Terraria;
using Terraria.GameContent;
using static Coralite.Content.Bosses.ShadowBalls.ShadowBall;

namespace Coralite.Compat.BossCheckList
{
    public static class ShadowBallPortrait
    {
        private static readonly List<(Vector3 Offset, bool IsLock)> locks = new();

        public static void DrawPortrait(SpriteBatch spriteBatch, Rectangle rect, Color color)
        {
            Vector2 center = rect.Center();
            float scale = Math.Min(rect.Width, rect.Height) / 320f;
            float time = Main.GlobalTimeWrappedHourly * 0.8f;
            int frame = (int)(time * 15);
            int shell = MaxShellFrameY - Math.Abs(frame % (2 * MaxShellFrameY) - MaxShellFrameY);
            Texture2D tex = TextureAssets.Npc[ModContent.NPCType<ShadowBall>()].Value;

            UpdateLocks(time * 0.6f);
            DrawLocks(true);

            spriteBatch.End();
            var rasterizer = spriteBatch.GraphicsDevice.RasterizerState;
            var sampler = spriteBatch.GraphicsDevice.SamplerStates[0];
            spriteBatch.Begin(SpriteSortMode.Immediate, BlendState.AlphaBlend, SamplerState.LinearClamp,
                DepthStencilState.None, rasterizer, GetP1LinesEffect(color, color.A / 255f), Main.UIScaleMatrix);
            ShadowBallP1LinesBack.Value.QuickCenteredDraw(spriteBatch, center, Color.Transparent, 0, scale);
            spriteBatch.End();

            spriteBatch.Begin(SpriteSortMode.Deferred, BlendState.NonPremultiplied, sampler,
                DepthStencilState.None, rasterizer, null, Main.UIScaleMatrix);
            DrawLayer(2, 2);
            DrawLayer(2, 1, -time * 2);
            DrawLayer(2, 0, time * 1.5f);
            DrawLayer(1, frame % MaxFrameY);
            DrawLayer(0, shell, MathF.Sin(time) * 0.3f);
            spriteBatch.End();

            spriteBatch.Begin(SpriteSortMode.Deferred, BlendState.AlphaBlend, sampler,
                DepthStencilState.None, rasterizer, null, Main.UIScaleMatrix);
            DrawLocks(false);

            void DrawLayer(int x, int y, float rotation = 0)
                => tex.QuickCenteredDraw(spriteBatch, new Rectangle(x, y, MaxFrameX, MaxFrameY), center, color, rotation, scale);

            void DrawLocks(bool back)
            {
                Texture2D lockTex = ShadowLockTex.Value;
                foreach (var (offset, isLock) in locks)
                {
                    if ((offset.Z < 0) != back)
                        continue;

                    Vector2 direction = new(offset.X, offset.Y);
                    Vector2 pos = center + direction * scale;
                    float size = scale * Utils.Remap(offset.Z / 140, -1, 1, 0.75f, 1.5f);
                    if (isLock)
                        lockTex.QuickCenteredDraw(spriteBatch, new Rectangle(0, 1, 5, 2), pos, color, direction.ToRotation() + MathHelper.PiOver2, size);
                    lockTex.QuickCenteredDraw(spriteBatch, new Rectangle(isLock ? 0 : 4, 0, 5, 2), pos, color, 0, size);
                }
            }
        }

        private static void UpdateLocks(float time)
        {
            locks.Clear();
            int count = GetMaxSmallBall() / 3;
            for (int layer = 0; layer < 3; layer++)
            {
                float radius = 80 + 25 * layer;
                float spin = time * (layer + 1) * (layer == 1 ? -1 : 1);
                float tilt = 1.57f + MathF.Sin(time * (1 + layer * 0.5f)) * (0.4f + layer * 0.1f);
                Matrix rotation = Matrix.CreateRotationX(tilt) * Matrix.CreateRotationZ(time + MathHelper.TwoPi * layer / 3);
                for (int i = 0; i < count; i++)
                {
                    float angle = spin + MathHelper.TwoPi * i / count;
                    Vector3 offset = Vector3.Transform(angle.ToRotationVector2().Vec3(), rotation) * radius;
                    locks.Add((offset, i % 2 == 0));
                }
            }
            locks.Sort((a, b) => a.Offset.Z.CompareTo(b.Offset.Z));
        }
    }
}
