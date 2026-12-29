using Coralite.Content.CoraliteNotes;
using Coralite.Content.CoraliteNotes.ShadowChapter1;
using Coralite.Core;
using Coralite.Core.Systems.KeySystem;
using Coralite.Helpers;
using Microsoft.Xna.Framework.Graphics;
using System;
using System.Collections.Generic;
using Terraria;
using Terraria.DataStructures;
using Terraria.GameContent;
using Terraria.ID;

namespace Coralite.Content.Items.ShadowCastle
{
    public class TwinsYoyo : ModItem, IConsultableItem
    {
        public override string Texture => AssetDirectory.ShadowCastleItems + Name;

        public Knowledge GetKnowledge => CoraliteContent.GetKnowledge<ShadowBallKnowledge>();
        public int GetPageIndex => CoraliteNoteUIState.BookPanel.GetPageIndex<ShadowPage1>();

        public override void SetStaticDefaults()
        {
            ItemID.Sets.ShimmerTransformToItem[ItemID.Valor] = Type;
            ItemID.Sets.ShimmerTransformToItem[Type] = ItemID.Valor;

            ItemID.Sets.Yoyo[Type] = true;
            ItemID.Sets.GamepadExtraRange[Type] = 10;
            ItemID.Sets.GamepadSmartQuickReach[Type] = true;
        }

        public override void SetDefaults()
        {
            Item.SetShopValues(Terraria.Enums.ItemRarityColor.Orange3, Item.sellPrice(0, 1, 75));
            Item.SetWeaponValues(28, 3.85f);
            Item.DamageType = DamageClass.MeleeNoSpeed;
            Item.useStyle = ItemUseStyleID.Shoot;
            Item.useAnimation = Item.useTime = 25;
            Item.UseSound = SoundID.Item1;
            Item.channel = true;
            Item.noUseGraphic = true;
            Item.noMelee = true;
            Item.shoot = ModContent.ProjectileType<TwinsYoyoProj>();
            Item.shootSpeed = 16f;
        }

        public override void ModifyTooltips(List<TooltipLine> tooltips)
        {
            int index = tooltips.FindIndex(line => line.IsModifier || line.Name is "JourneyResearch" or "Price" or "SpecialPrice");
            tooltips.Insert(index < 0 ? tooltips.Count : index, new TooltipLine(Mod, "OneDropLogo", "1"));
        }

        public override bool PreDrawTooltipLine(DrawableTooltipLine line, ref int yOffset)
        {
            if (line.Mod != Mod.Name || line.Name != "OneDropLogo")
                return true;

            //原版只自动绘制 Terraria 的标志行
            Texture2D logo = TextureAssets.OneDropLogo.Value;
            Vector2 pos = new(line.X, line.Y);
            float scale = (line.BaseScale.X + line.BaseScale.Y) * 0.5f;
            DrawLogo(pos - Vector2.UnitX, Color.Black);
            DrawLogo(pos + Vector2.UnitX, Color.Black);
            DrawLogo(pos - Vector2.UnitY, Color.Black);
            DrawLogo(pos + Vector2.UnitY, Color.Black);
            DrawLogo(pos, line.OverrideColor ?? line.Color);
            return false;

            void DrawLogo(Vector2 position, Color color)
            {
                Main.spriteBatch.Draw(logo, position, null, color, line.Rotation, line.Origin, scale, SpriteEffects.None, 0f);
            }
        }
    }

    [VaultLoaden(AssetDirectory.ShadowCastleItems)]
    public class TwinsYoyoProj : ModProjectile
    {
        public override string Texture => AssetDirectory.Blank;
        public static ATex TwinsYoyoLime { get; private set; }
        public static ATex TwinsYoyoPurple { get; private set; }

        private ref float Timer => ref Projectile.ai[2];
        private float radius;
        private Vector2 posA, posB;
        private float scaleA, scaleB;

        public override void SetStaticDefaults()
        {
            ProjectileID.Sets.YoyosLifeTimeMultiplier[Type] = 11f;
            ProjectileID.Sets.YoyosMaximumRange[Type] = 235f;
            ProjectileID.Sets.YoyosTopSpeed[Type] = 14f;
        }

        public override void SetDefaults()
        {
            Projectile.width = Projectile.height = 16;
            Projectile.aiStyle = ProjAIStyleID.Yoyo;
            Projectile.friendly = true;
            Projectile.DamageType = DamageClass.MeleeNoSpeed;
            Projectile.penetrate = -1;
        }

        public override void OnSpawn(IEntitySource source)
        {
            //手套生成的副球初始 ai[0] 为 1，用计时正负同步转向
            Timer = Projectile.ai[0] == 1f ? -1f : 1f;
        }

        public override void PostAI()
        {
            if (posA == Vector2.Zero || posB == Vector2.Zero)
            {
                posA = Projectile.Center;
                posB = Projectile.Center;
            }

            if (Projectile.ai[0] < 0)//回收
                radius -= 4f;
            else//展开
                radius = Math.Abs(Timer) * 3.5f;

            radius = MathHelper.Clamp(radius, 0f, 24f);

            Timer += Timer < 0 ? -1 : 1;
        }

        //原版在移动后、遍历目标前调用，碰撞和绘制共用本次的球心
        public override void ModifyDamageHitbox(ref Rectangle hitbox)
        {
            float angle = Timer * 0.18f;
            float depth = MathF.Sin(angle);
            Vector2 offset = new Vector2(MathF.Cos(angle), depth * 0.35f).RotatedBy(Timer * 0.035f) * radius;
            int steps = Math.Max(1, (int)MathF.Ceiling(offset.Length() / 4f));
            Vector2 step = offset / steps;
            scaleA = Projectile.scale * (1f + depth * 0.2f);
            scaleB = Projectile.scale * (1f - depth * 0.2f);
            posA = Projectile.Center + GetOffset(step, steps, scaleA);
            posB = Projectile.Center + GetOffset(-step, steps, scaleB);
        }

        private Vector2 GetOffset(Vector2 step, int steps, float scale)
        {
            //两侧分别沿半径探测，保留最后一个未被挡住的位置
            int size = (int)MathF.Ceiling(Projectile.width * scale);
            Vector2 start = Projectile.Center - new Vector2(size * 0.5f);
            for (int i = 1; i <= steps; i++)
            {
                if (Collision.SolidCollision(start + step * i, size, size))
                    return step * (i - 1);
            }

            return step * steps;
        }

        public override bool? Colliding(Rectangle projHitbox, Rectangle targetHitbox)
        {
            float sizeA = Projectile.width * 0.5f * scaleA;
            float sizeB = Projectile.width * 0.5f * scaleB;
            return Vector2.DistanceSquared(posA, targetHitbox.ClosestPointInRect(posA)) <= sizeA * sizeA
                || Vector2.DistanceSquared(posB, targetHitbox.ClosestPointInRect(posB)) <= sizeB * sizeB;
        }

        public override bool PreDrawExtras() => false;

        public override bool PreDraw(ref Color lightColor)
        {
            if (scaleA == 0f)
                return false;

            Player player = Main.player[Projectile.owner];
            Vector2 start = player.MountedCenter;
            if (player.mount.Active && player.mount.Type == MountID.Wolf)
                start += new Vector2(player.direction * 14, -10f);

            start.Y += player.gfxOffY;
            if (player.heldProj == Projectile.whoAmI)
                player.itemRotation = ((Projectile.Center - start) * player.direction).ToRotation();

            Color color = GetStringColor(player.stringColor);
            DrawString(start, posA, color);
            DrawString(start, posB, color);

            //先画远端的球
            if (scaleA > scaleB)
            {
                DrawBall(TwinsYoyoPurple.Value, posB, scaleB);
                DrawStar(Projectile.Center - Main.screenPosition);
                DrawBall(TwinsYoyoLime.Value, posA, scaleA);
            }
            else
            {
                DrawBall(TwinsYoyoLime.Value, posA, scaleA);
                DrawStar(Projectile.Center - Main.screenPosition);
                DrawBall(TwinsYoyoPurple.Value, posB, scaleB);
            }

             void DrawStar(Vector2 pos)
            {
                Color c = Color.Lerp(new Color(155, 234, 59), new Color(142, 102, 211), 0.5f + 0.5f * MathF.Sin(Main.GlobalTimeWrappedHourly * 3));

                float f = radius / 24f;

                Helper.DrawPrettyStarSparkle(0.4f, 0, pos, c with { A = 100 }, c with { A = 0 }, f, 0, 1, 1, 2, Main.GlobalTimeWrappedHourly, Vector2.One * 0.6f, Vector2.One);
                Helper.DrawPrettyStarSparkle(0.4f, 0, pos, c with { A = 0 } * 0.4f, c with { A = 0 }*0.6f, f, 0, 1, 1, 2, Main.GlobalTimeWrappedHourly + MathHelper.PiOver4, Vector2.One * 0.4f, Vector2.One * 0.4f);
            }

            return false;
        }

        private void DrawBall(Texture2D texture, Vector2 pos, float scale)
        {
            Color color = Projectile.GetAlpha(Lighting.GetColor(pos.ToTileCoordinates()));
            Main.EntitySpriteDraw(texture, pos - Main.screenPosition, null, color, Projectile.rotation, texture.Size() * 0.5f, scale, SpriteEffects.None);
        }

        private static Color GetStringColor(int dye)
        {
            Color color = dye switch
            {
                0 => Color.White,
                13 => new Color(20, 20, 20),
                14 => new Color(200, 200, 200),
                27 => new Color(Main.DiscoR, Main.DiscoG, Main.DiscoB),
                28 => new Color(163, 116, 91),
                _ => WorldGen.paintColor(dye)
            };
            if (dye is not (13 or 27))
            {
                color.R = Math.Max(color.R, (byte)75);
                color.G = Math.Max(color.G, (byte)75);
                color.B = Math.Max(color.B, (byte)75);
            }

            color.A = (byte)(color.A * 0.4f);
            return color;
        }

        private void DrawString(Vector2 start, Vector2 end, Color color)
        {
            //沿用原版每段12像素的弯曲算法
            Texture2D line = TextureAssets.FishingLine.Value;
            Vector2 pos = start - (end - start).SafeNormalize(Vector2.Zero) * 1.2f;
            Vector2 offset = end - pos;
            float speedX = Math.Abs(Projectile.velocity.X);
            float slack = 1f - Math.Min(1f, (speedX + Math.Abs(Projectile.velocity.Y)) / 16f);
            float length = offset.Length();
            while (length > 8f && float.IsFinite(length))
            {
                offset = end - pos;
                offset.Y -= Projectile.height * 0.4f;
                if (length > 12f)
                {
                    float factor = Math.Min(1f, length / 80f);
                    float bend = 0.15f * slack * factor * factor;
                    if (offset.Y <= 0f)
                    {
                        bend *= Math.Min(1f, speedX / 3f) - 0.5f;
                        if (bend > 0f)
                            bend *= 2f;
                    }

                    offset.X *= 1f - bend;
                    offset.Y *= 1f + bend;
                }

                int height = (int)Math.Min(12f, length - 8f);
                Vector2 drawPos = pos - Main.screenPosition + line.Size() * 0.5f - new Vector2(6f, 0f);
                Main.EntitySpriteDraw(line, drawPos, new Rectangle(0, 0, line.Width, height), Lighting.GetColor(pos.ToTileCoordinates(), color) * 0.5f,
                    offset.ToRotation() - MathHelper.PiOver2, new Vector2(line.Width * 0.5f, 0f), 1f, SpriteEffects.None);
                if (length < 20f)
                    break;

                length = offset.Length();
                if (length > 8f)
                    pos += offset * (12f / length);
            }
        }
    }
}
