using Coralite.Content.Bosses.VanillaReinforce.NightmarePlantera;
using Coralite.Content.ModPlayers;
using Coralite.Core;
using Coralite.Core.Loaders;
using Coralite.Core.Systems.FlyingShieldSystem;
using Coralite.Helpers;
using Microsoft.Xna.Framework.Graphics;
using System;
using Terraria;
using Terraria.DataStructures;

namespace Coralite.Content.Items.Nightmare
{
    public class TwistSpiranthes : BaseFlyingShieldItem<TwistSpiranthesGuard>, INightmareWeapon
    {
        public TwistSpiranthes() : base(Item.sellPrice(0, 30), ModContent.RarityType<NightmareRarity>(), AssetDirectory.NightmareItems)
        {
        }

        public override void SetDefaults2()
        {
            Item.useTime = Item.useAnimation = 20;
            Item.shoot = ModContent.ProjectileType<TwistSpiranthesProj>();
            Item.knockBack = 4;
            Item.shootSpeed = 20;
            Item.damage = 220;
        }

        public override bool Shoot(Player player, EntitySource_ItemUse_WithAmmo source, Vector2 position, Vector2 velocity, int type, int damage, float knockback)
        {
            PlayerNightmareEnergy.Spawn(player, Item);

            return base.Shoot(player, source, position, velocity, type, damage, knockback);
        }
    }

    public class TwistSpiranthesProj : BaseFlyingShield
    {
        public override string Texture => AssetDirectory.NightmareItems + nameof(TwistSpiranthes);

        public ref float TargetIndex => ref Projectile.ai[2];
        private float startAngle;
        public bool bonus;

        public override void SetDefaults()
        {
            base.SetDefaults();
            Projectile.width = Projectile.height = 48;
        }

        public override void SetOtherValues()
        {
            TargetIndex = -1;
            flyingTime = 20;
            backTime = 12;
            backSpeed = 20;
            trailWidth = 16;
            trailCachesLength = 8;
        }

        public override void OnHitNPC(NPC target, NPC.HitInfo hit, int damageDone)
        {
            if (firstShoot)
            {
                if (Owner.TryGetModPlayer(out CoralitePlayer cp))
                {
                    if (cp.nightmareEnergy == cp.nightmareEnergyMax)
                    {
                        cp.nightmareEnergy = 0;
                        bonus = true;
                    }
                    cp.GetNightmareEnergy(1);
                }

                if (TargetIndex == -1)
                    TargetIndex = target.whoAmI;
                startAngle = (Projectile.Center - target.Center).ToRotation();
                Timer = 0;
                Projectile.netUpdate = true;
                Projectile.NewProjectileFromThis<TwistSpiranthesEXProj>(Projectile.Center, Vector2.Zero, Projectile.damage, Projectile.knockBack, Projectile.whoAmI, bonus ? 1 : 0);
            }

            base.OnHitNPC(target, hit, damageDone);
        }

        public override void OnJustHited()
        {
            if (TargetIndex.GetNPCOwner(out NPC target))
            {
                Projectile.tileCollide = false;
                float radius = Math.Min(target.width, target.height);
                Vector2 aimPos = target.Center + (startAngle + Timer * 0.1f).ToRotationVector2() * radius;
                float speed = Math.Min(Projectile.Distance(aimPos), Math.Max(shootSpeed * 2, radius * 0.3f));
                Projectile.ChaseGradually(aimPos, speed, 2, 3);
                Projectile.rotation = Projectile.velocity.ToRotation();
                extraRotation += 0.3f;

                if (++Timer < (bonus ? (60 * 7) : (60 * 2)))
                    return;
            }

            if (TargetIndex > 0)
                Projectile.tileCollide = recordTileCollide;
            TargetIndex = -2;
            base.OnJustHited();
        }

        public override Color GetColor(float factor)
        {
            return NightmarePlantera.nightPurple * factor;
        }
    }

    public class TwistSpiranthesEXProj : ModProjectile
    {
        public int Duration => Bonused == 1 ? 60 * 7 : 60 * 2;
        private const int FadeTime = 30;
        private float alpha = 0.9f;

        public override string Texture => AssetDirectory.Blank;
        public ref float OwnerIndex => ref Projectile.ai[0];
        public ref float Bonused => ref Projectile.ai[1];
        public ref float Timer => ref Projectile.ai[2];

        public override void SetDefaults()
        {
            Projectile.width = Projectile.height = 20;
            Projectile.tileCollide = false;
            Projectile.ignoreWater = true;
            Projectile.timeLeft = 60 * 7;
            Projectile.friendly = true;
            Projectile.usesLocalNPCImmunity = true;
            Projectile.localNPCHitCooldown = 40;
            Projectile.penetrate = -1;
        }

        public override bool ShouldUpdatePosition() => false;

        public override void AI()
        {
            if (!OwnerIndex.GetProjectileOwner<TwistSpiranthesProj>(out Projectile shield))
            {
                Projectile.Kill();
                return;
            }

            Timer++;
            int size = (int)MathHelper.Lerp(20, Bonused == 1 ? 360 : 220, Timer / Duration);
            Projectile.Resize(size, size);
            Projectile.Center = shield.Center;
            Projectile.rotation -= 0.3f;

            if (Timer > Duration - FadeTime)
                alpha = MathHelper.Clamp((Duration - Timer) / FadeTime, 0f, 0.9f);
            else
                alpha = 0.9f;

            if (Timer > Duration)
            {
                Projectile.Kill();
            }
        }

        public override void OnHitNPC(NPC target, NPC.HitInfo hit, int damageDone)
        {
            Projectile.damage = (int)(Projectile.damage * (Bonused == 1 ? 0.95f : 0.9f));
        }

        public override bool PreDraw(ref Color lightColor)
        {
            float length = Helper.Clamp(Helper.SqrtEase(Timer / (Duration / 2)), 0, 1);

            Effect effect = ShaderLoader.GetShader("DreamTwist");
            effect.Parameters["uTime"].SetValue(Main.GlobalTimeWrappedHourly + Timer / (Duration / 2));
            effect.Parameters["uLength"].SetValue(Helper.SqrtEase(length));
            effect.Parameters["uColor"].SetValue(NightmarePlantera.nightmareRed.ToVector3());
            effect.Parameters["uSecondaryColor"].SetValue(NightmarePlantera.nightPurple.ToVector3());

            SpriteBatch spriteBatch = Main.spriteBatch;
            spriteBatch.End();
            spriteBatch.Begin(SpriteSortMode.Immediate, BlendState.AlphaBlend, SamplerState.LinearClamp,
                DepthStencilState.None, RasterizerState.CullNone, effect, Main.GameViewMatrix.TransformationMatrix);

            Texture2D texture = Projectile.GetTextureValue();
            // 着色器将两种颜色和透明度一起乘以顶点色。
            spriteBatch.Draw(texture, Projectile.Center - Main.screenPosition, null, Color.White * alpha,
                Projectile.rotation, texture.Size() * 0.5f, Projectile.Size / texture.Size(), SpriteEffects.None, 0f);

            spriteBatch.End();
            spriteBatch.Begin(SpriteSortMode.Deferred, BlendState.AlphaBlend, Main.DefaultSamplerState,
                DepthStencilState.None, Main.Rasterizer, null, Main.GameViewMatrix.TransformationMatrix);
            spriteBatch.End();
            spriteBatch.Begin(SpriteSortMode.Deferred, BlendState.AlphaBlend, Main.DefaultSamplerState,
                DepthStencilState.None, Main.Rasterizer, null, Main.GameViewMatrix.TransformationMatrix);
            return false;
        }
    }

    public class TwistSpiranthesGuard : BaseFlyingShieldGuard
    {
        public override string Texture => AssetDirectory.NightmareItems + nameof(TwistSpiranthes);

        public override void SetDefaults()
        {
            base.SetDefaults();
            Projectile.width = 46;
            Projectile.height = 48;
        }

        public override void SetOtherValues()
        {
            damageReduce = 0.2f;
        }
    }
}
