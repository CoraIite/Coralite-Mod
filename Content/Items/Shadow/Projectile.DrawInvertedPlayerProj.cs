using Coralite.Core;
using Coralite.Helpers;
using InnoVault.GameContent.BaseEntity;
using Microsoft.Xna.Framework.Graphics;
using Terraria;
using Terraria.ID;
using static Terraria.ModLoader.ModContent;

namespace Coralite.Content.Items.Shadow
{
    [VaultLoaden(AssetDirectory.ShadowItems)]
    public class DrawInvertedPlayerProj : BaseHeldProj
    {
        public override string Texture => AssetDirectory.ShadowItems + "InvertedShadow";
        public override bool? CanDamage() => false;
        public override bool ShouldUpdatePosition() => false;

        public Player Shadow;

        public ref float DrawPlayerOffsetY => ref Projectile.localAI[1];

        public static ATex InvertedShadowGunFlame { get; private set; }

        public float shadow = 0.001f;

        public override void SetDefaults()
        {
            Projectile.width = Projectile.height = 14;
            Projectile.aiStyle = -1;
            Projectile.penetrate = 1;
            Projectile.timeLeft = 25;

            Projectile.friendly = true;
            Projectile.netImportant = true;
            Projectile.tileCollide = true;
            Projectile.ignoreWater = true;
        }

        public override void Initialize()
        {
            //初始化这个影子玩家
            Shadow = new Player
            {
                hair = Owner.hair,
                skinColor = Owner.skinColor,
                skinVariant = Owner.skinVariant,
                Male = Owner.Male
            };

            for (int i = 0; i < 3; i++)
            {
                Shadow.armor[i] = Owner.armor[i];//装备
                Shadow.armor[i + 10] = Owner.armor[i + 10];//外观装备
                Shadow.dye[i] = Owner.dye[i];
            }

            int worldX = (int)(Owner.Bottom.X / 16);
            int worldY = (int)(Owner.Bottom.Y / 16);
            Tile tile = Main.tile[worldX, worldY];

            if (tile.HasTile)
            {
                if (TileID.Sets.Platforms[tile.TileType])
                    DrawPlayerOffsetY = 8;
                else
                    DrawPlayerOffsetY = 16;
            }
            else
                DrawPlayerOffsetY = 0;

            Shadow.position = new Vector2(Owner.position.X + Owner.width, Owner.position.Y + (Owner.height * 2) + DrawPlayerOffsetY);
            Vector2 shadowCenter = Shadow.position - new Vector2(Shadow.width / 2, Shadow.height / 2);

            Projectile.rotation = (Main.MouseWorld - Shadow.Center - new Vector2(0, Shadow.height)).ToRotation();


            Projectile.NewProjectileFromThis<InvertedShadowBullet>(shadowCenter, (Main.MouseWorld - shadowCenter).SafeNormalize(Vector2.UnitX) * 15f, Projectile.damage, Projectile.knockBack);

            //Shadow.ResetEffects();    //<--由于不明原因可能会导致闪退，原因是什么初始化海盗船失败，总之很莫名其妙所以还是别用了吧
            Shadow.ResetVisibleAccessories();
            Shadow.PlayerFrame();

            Projectile.velocity *= 0;
            Projectile.rotation = (Main.MouseWorld - shadowCenter).ToRotation() + (Owner.direction > 0 ? 3.141f : 0);
        }

        public override void AI()
        {
            if (++Projectile.frameCounter > 1)
            {
                Projectile.frame++;
                Projectile.frameCounter = 0;
            }

            //同步这个影子玩家
            Shadow.itemTime = Shadow.itemAnimation = 2;
            Shadow.direction = -Owner.direction;
            Shadow.position = new Vector2(Owner.position.X + Owner.width, Owner.position.Y + (Owner.height * 2) + DrawPlayerOffsetY);

            Shadow.legFrame = Owner.legFrame;
            Shadow.bodyFrame = Owner.bodyFrame;
            Shadow.headFrame = Owner.headFrame;

            //控制透明度
            if (Projectile.timeLeft < 9)
            {
                float factor = 1 - (Projectile.timeLeft / 8f);
                shadow = Helper.BezierEase(factor);
                if (shadow > 1)
                    shadow = 1;

                if (shadow == 0)
                    shadow = 0.001f;    //<--这里始终设置为0.001是因为shadow为0的时候会绘制玩家头部，一旦它不为0瞬间就不绘制了，效果很诡异所以还是一直别绘制了吧
            }

            Shadow.UpdateDyes();
            //Shadow.DisplayDollUpdate();
            Shadow.UpdateSocialShadow();
        }

        public override bool PreDraw(ref Color lightColor)
        {
            SpriteBatch sb = Main.spriteBatch;
            //这里end begin是为了应用盔甲染料的shader
            sb.End();
            sb.Begin(SpriteSortMode.Immediate, BlendState.AlphaBlend, Main.DefaultSamplerState, DepthStencilState.None, Main.Rasterizer, null, Main.Transform);

            //Shadow.skinDyePacked = PlayerDrawHelper.PackShader(Shadow.hairDye, PlayerDrawHelper.ShaderConfiguration.HairShader);
            Main.PlayerRenderer.DrawPlayer(Main.Camera, Shadow, Shadow.position, MathHelper.Pi, Shadow.fullRotationOrigin, shadow);

            sb.End();
            sb.Begin(SpriteSortMode.Deferred, BlendState.AlphaBlend, Main.DefaultSamplerState, DepthStencilState.None, RasterizerState.CullNone, null, Main.GameViewMatrix.TransformationMatrix);

            Texture2D mainTex = Request<Texture2D>(Texture).Value;
            Vector2 shadowCenter = Shadow.position - new Vector2(Shadow.width / 2, Shadow.height / 2);
            SpriteEffects effects = Owner.direction > 0 ? SpriteEffects.FlipHorizontally : SpriteEffects.None;
            lightColor.A = (byte)((1 - shadow) * 255);

            sb.Draw(mainTex, shadowCenter - Main.screenPosition - (Projectile.rotation.ToRotationVector2() * Owner.direction * 18f), mainTex.Frame(), lightColor, Projectile.rotation, mainTex.Size() / 2, 1f, effects, 0);

            //绘制本体和影子的枪口焰
            DrawGunFlame();

            return false;
        }

        public void DrawGunFlame()
        {
            if (Projectile.frame > 4)
                return;

            Texture2D tex = InvertedShadowGunFlame.Value;

            Rectangle frameBox = tex.Frame(2, 5, 1, Projectile.frame);

            float r = Owner.itemRotation + (Owner.direction > 0 ? 0 : MathHelper.Pi);

            //绘制玩家身上的
            Main.spriteBatch.Draw(tex, Owner.MountedCenter - Main.screenPosition + r.ToRotationVector2() * 54, frameBox, Color.White, r, new Vector2(0, frameBox.Height / 2), 1, 0, 0);

            frameBox = tex.Frame(2, 5, 0, Projectile.frame);

            r = Projectile.rotation + (Owner.direction > 0 ? MathHelper.Pi : 0);
            //绘制影子
            Main.spriteBatch.Draw(tex, Shadow.position - new Vector2(Shadow.width / 2, Shadow.height / 2) - Main.screenPosition + r.ToRotationVector2() * 54, frameBox, Color.White, r, new Vector2(0, frameBox.Height / 2), 1, 0, 0);
        }
    }
}
