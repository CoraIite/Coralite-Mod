using Coralite.Core.Loaders;
using Microsoft.Xna.Framework.Graphics;
using System;
using System.Collections.Generic;
using Terraria;

namespace Coralite.Helpers
{
    public static partial class Helper
    {
        public static void DrawTrail(GraphicsDevice device, Action draw
            , BlendState blendState = null, SamplerState samplerState = null, RasterizerState rasterizerState = null)
        {
            RasterizerState originalState = Main.graphics.GraphicsDevice.RasterizerState;
            BlendState originalBlendState = Main.graphics.GraphicsDevice.BlendState;
            SamplerState originalSamplerState = Main.graphics.GraphicsDevice.SamplerStates[0];

            device.BlendState = blendState ?? originalBlendState;
            device.SamplerStates[0] = samplerState ?? originalSamplerState;
            device.RasterizerState = rasterizerState ?? originalState;

            draw();

            device.RasterizerState = originalState;
            device.BlendState = originalBlendState;
            device.SamplerStates[0] = originalSamplerState;
            Main.pixelShader.CurrentTechnique.Passes[0].Apply();
        }

        private static ColoredVertex[] trailBuffer = Array.Empty<ColoredVertex>();

        //顶点使用世界坐标，不需要减去屏幕位置
        public static void DrawBasicTrail(List<ColoredVertex> vertices, Texture2D texture)
        {
            if (trailBuffer.Length < vertices.Count)
                trailBuffer = new ColoredVertex[vertices.Capacity];

            vertices.CopyTo(trailBuffer);
            DrawBasicTrail(trailBuffer, vertices.Count, texture);
        }

        public static void DrawBasicTrail(ColoredVertex[] vertices, Texture2D texture)
            => DrawBasicTrail(vertices, vertices.Length, texture);

        private static void DrawBasicTrail(ColoredVertex[] vertices, int count, Texture2D texture)
        {
            if (count < 3)
                return;

            var device = Main.graphics.GraphicsDevice;
            BasicEffect effect = EffectLoader.TextureColorEffect;
            effect.World = Matrix.Identity;
            effect.View = Matrix.Identity;
            effect.Projection = VaultUtils.GetTransfromMatrix();
            effect.Texture = texture;

            DrawTrail(device, () =>
            {
                effect.CurrentTechnique.Passes[0].Apply();
                device.DrawUserPrimitives(PrimitiveType.TriangleStrip, vertices, 0, count - 2);
            }, BlendState.AlphaBlend, Main.DefaultSamplerState, RasterizerState.CullNone);
        }

        /// <summary>
        /// 快速绘制
        /// </summary>
        /// <param name="tex"></param>
        /// <param name="spriteBatch"></param>
        /// <param name="pos"></param>
        /// <param name="selfColor"></param>
        /// <param name="rotation"></param>
        /// <param name="scale"></param>
        public static void QuickCenteredDraw(this Texture2D tex, SpriteBatch spriteBatch, Vector2 pos, Color? selfColor = null, float rotation = 0, float scale = 1, SpriteEffects effect = SpriteEffects.None)
        {
            spriteBatch.Draw(tex, pos, null, selfColor ?? Color.White, rotation, tex.Size() / 2, scale, effect, 0);
        }

        /// <summary>
        /// 快速绘制
        /// </summary>
        /// <param name="tex"></param>
        /// <param name="spriteBatch"></param>
        /// <param name="pos"></param>
        /// <param name="selfColor"></param>
        /// <param name="rotation"></param>
        /// <param name="scale"></param>
        public static void QuickCenteredDraw(this Texture2D tex, SpriteBatch spriteBatch, Vector2 pos, Vector2 scale, Color? selfColor = null, float rotation = 0, SpriteEffects effect = SpriteEffects.None)
        {
            spriteBatch.Draw(tex, pos, null, selfColor ?? Color.White, rotation, tex.Size() / 2, scale, effect, 0);
        }

        public static void QuickBottomDraw(this Texture2D tex, SpriteBatch spriteBatch, Vector2 pos, Color? selfColor = null, float rotation = 0, float scale = 1)
        {
            spriteBatch.Draw(tex, pos, null, selfColor ?? Color.White, rotation, new Vector2(tex.Width / 2, tex.Height), scale, 0, 0);
        }

        /// <summary>
        /// 快速绘制
        /// </summary>
        /// <param name="tex"></param>
        /// <param name="spriteBatch"></param>
        /// <param name="pos"></param>
        /// <param name="selfColor"></param>
        /// <param name="rotation"></param>
        /// <param name="scale"></param>
        public static void QuickCenteredDraw(this Texture2D tex, SpriteBatch spriteBatch, Rectangle frame, Vector2 pos, Color? selfColor = null, float rotation = 0, float scale = 1, SpriteEffects effect = SpriteEffects.None)
        {
            var frameBox = tex.Frame(frame.Width, frame.Height, frame.X, frame.Y);
            spriteBatch.Draw(tex, pos, frameBox, selfColor ?? Color.White, rotation, frameBox.Size() / 2, scale, effect, 0);
        }

        /// <summary>
        /// 快速绘制
        /// </summary>
        /// <param name="tex"></param>
        /// <param name="spriteBatch"></param>
        /// <param name="pos"></param>
        /// <param name="selfColor"></param>
        /// <param name="rotation"></param>
        /// <param name="scale"></param>
        public static void QuickCenteredDraw(this Texture2D tex, SpriteBatch spriteBatch, Rectangle frame, Vector2 pos, Vector2 scale, Color? selfColor = null, float rotation = 0, SpriteEffects effect = SpriteEffects.None)
        {
            var frameBox = tex.Frame(frame.Width, frame.Height, frame.X, frame.Y);
            spriteBatch.Draw(tex, pos, frameBox, selfColor ?? Color.White, rotation, frameBox.Size() / 2, scale, effect, 0);
        }

        public static void QuickCenteredDraw(this Texture2D tex, SpriteBatch spriteBatch, Rectangle frame, Vector2 pos, SpriteEffects effect, Color? selfColor = null, float rotation = 0, float scale = 1)
        {
            var frameBox = tex.Frame(frame.Width, frame.Height, frame.X, frame.Y);
            spriteBatch.Draw(tex, pos, frameBox, selfColor ?? Color.White, rotation, frameBox.Size() / 2, scale, effect, 0);
        }
    }
}
