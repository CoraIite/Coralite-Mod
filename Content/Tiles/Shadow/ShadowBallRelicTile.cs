using Coralite.Content.Items.Shadow;
using Coralite.Core;
using Coralite.Core.Prefabs.Tiles;
using Microsoft.Xna.Framework.Graphics;
using System.Collections.Generic;
using Terraria;

namespace Coralite.Content.Tiles.Shadow
{
    [VaultLoaden(AssetDirectory.ShadowTiles)]
    public class ShadowBallRelicTile : BaseBossRelicTile
    {
        public override string Texture => AssetDirectory.ShadowTiles + "ShadowBallRelicPedestal";
        public override string RelicTextureName => AssetDirectory.ShadowTiles + Name;

        public static ATex RelicEXTex { get; private set; }

        public override bool CanDrop(int i, int j) => true;

        public override IEnumerable<Item> GetItemDrops(int i, int j)
        {
            return
            [
                new(ModContent.ItemType<ShadowBallRelic>())
            ];
        }

        public override void DrawRelicTop(SpriteBatch spriteBatch, Texture2D texture, Vector2 offScreen, Point p, Tile tile)
        {
            Texture2D extraTexture = RelicEXTex.Value;
            const int count = 12;
            const float radius = 30f;
            float time = Main.GlobalTimeWrappedHourly;

            // 与基类保持相同的中心和上下浮动
            float bob = (float)System.Math.Sin(time * MathHelper.TwoPi / 5f) * 4f;
            Vector2 worldCenter = p.ToWorldCoordinates(24f, 64f) + new Vector2(0f, -40f + bob);
            Vector2 drawCenter = worldCenter + offScreen - Main.screenPosition;
            bool direction = tile.TileFrameY / FrameHeight != 0;
            SpriteEffects effects = direction ? SpriteEffects.FlipHorizontally : SpriteEffects.None;

            Matrix orbitRotation = Matrix.CreateRotationX(MathHelper.PiOver2 + System.MathF.Sin(time * 0.6f) * 0.4f)
                * Matrix.CreateRotationZ(time * 0.3f);

            // 仅在本次绘制中保存投影结果，不分配持久状态。
            System.Span<(Vector2 Offset, float Depth, int Frame)> ornaments = stackalloc (Vector2, float, int)[count];
            for (int i = 0; i < count; i++)
            {
                float angle = time * 0.8f + i * MathHelper.TwoPi / count;
                Vector3 position = Vector3.Transform(new Vector3(angle.ToRotationVector2(), 0f), orbitRotation) * radius;
                float perspective = 1000f / (1000f - position.Z);
                Vector2 offset = new Vector2(position.X, position.Y) * perspective;
                if (direction)
                    offset.X = -offset.X;

                int frame = (i % 4) switch
                {
                    1 => 0,
                    3 => 2,
                    _ => 1
                };
                ornaments[i] = (offset, position.Z, frame);
            }

            System.MemoryExtensions.Sort(
                ornaments,
                static (a, b) => a.Depth.CompareTo(b.Depth));

            Color color = Lighting.GetColor(p.X, p.Y);

            for (int layer = 0; layer < 2; layer++)
            {
                // 后半圈 -> 圣物主体（包含基类光晕）-> 前半圈
                if (layer == 1)
                    base.DrawRelicTop(spriteBatch, texture, offScreen, p, tile);

                for (int i = 0; i < count; i++)
                {
                    var (Offset, Depth, Frame) = ornaments[i];
                    if ((Depth >= 0f) != (layer == 1))
                        continue;

                    Rectangle frame = extraTexture.Frame(3, 1, Frame, 0);
                    float scale = 1f + Utils.Remap(Depth / radius, -1f, 1f, -0.15f, 0.15f);

                    spriteBatch.Draw(extraTexture, drawCenter + Offset, frame, color, 0f, frame.Size() / 2f, scale, effects, 0f);
                }
            }
        }
    }
}
