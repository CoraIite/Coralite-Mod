using Coralite.Content.CoraliteNotes;
using Coralite.Content.CoraliteNotes.ShadowChapter1;
using Coralite.Core;
using Coralite.Core.Loaders;
using Coralite.Core.Systems.KeySystem;
using Coralite.Helpers;
using Microsoft.Xna.Framework.Graphics;
using System;
using Terraria;
using Terraria.Audio;
using Terraria.GameContent;
using Terraria.ID;

namespace Coralite.Content.Items.ShadowCastle
{
    public class Neutrino : ModItem, IConsultableItem
    {
        public override string Texture => AssetDirectory.ShadowCastleItems + Name;
        public Knowledge GetKnowledge => CoraliteContent.GetKnowledge<ShadowBallKnowledge>();
        public int GetPageIndex => CoraliteNoteUIState.BookPanel.GetPageIndex<ShadowPage1>();

        public override void SetStaticDefaults()
        {
            ItemID.Sets.ToolTipDamageMultiplier[Type] = 2f;
            ItemID.Sets.ShimmerTransformToItem[Type] = ItemID.BlueMoon;
            ItemID.Sets.ShimmerTransformToItem[ItemID.BlueMoon] = Type;
        }

        public override void SetDefaults()
        {
            Item.SetShopValues(Terraria.Enums.ItemRarityColor.Orange3, Item.sellPrice(0, 3));
            Item.SetWeaponValues(27, 7);
            Item.useStyle = ItemUseStyleID.Shoot;
            Item.DamageType = DamageClass.MeleeNoSpeed;
            Item.shoot = ModContent.ProjectileType<NeutrinoProj>();
            Item.UseSound = SoundID.Item1;
            Item.channel = true;
            Item.noUseGraphic = true;
            Item.noMelee = true;

            Item.shootSpeed = 14f;
        }
    }

    [VaultLoaden(AssetDirectory.ShadowCastleItems)]
    public class NeutrinoProj : ModProjectile
    {
        public override string Texture => AssetDirectory.ShadowCastleItems + Name;

        public enum FlailState
        {
            /// <summary> 旋转 </summary>
            Spinning,
            /// <summary> 射出 </summary>
            LaunchingForward,
            /// <summary> 收回 </summary>
            Retracting,
            /// <summary> 弹射 </summary>
            Ricochet,
            Dropping,
            ForcedRetracting
        }

        private const int LaunchTime = 15;
        private const int RicochetTime = LaunchTime + 5;

        public static ATex NeutrinoChain { get; private set; }
        public int WaveIndex { get; private set; } = -1;

        public float FlailLength => 800;
        public float LaunchSpeed => 14f;

        public FlailState State => (FlailState)Projectile.ai[0];
        private ref float StateTimer => ref Projectile.ai[1];
        private ref float CollisionCount => ref Projectile.ai[2];

        public override void SetStaticDefaults()
        {
            ProjectileID.Sets.HeldProjDoesNotUsePlayerGfxOffY[Type] = true;
            ProjectileID.Sets.TrailCacheLength[Type] = 6;
            ProjectileID.Sets.TrailingMode[Type] = 2;
        }

        public override void SetDefaults()
        {
            Projectile.width = Projectile.height = 26;
            Projectile.aiStyle = -1;
            Projectile.netImportant = true;
            Projectile.friendly = true;
            Projectile.penetrate = -1;
            Projectile.DamageType = DamageClass.Melee;
            Projectile.usesLocalNPCImmunity = true;
            Projectile.localNPCHitCooldown = 10;
        }

        private void ChangeState(FlailState next)
        {
            Projectile.ai[0] = (float)next;
            StateTimer = 0f;
            Projectile.netUpdate = true;
        }

        public override void AI()
        {
            Player player = Main.player[Projectile.owner];
            Vector2 center = player.MountedCenter;
            if (!player.active || player.dead || player.noItems || player.CCed || Projectile.Distance(center) > 900f
                || (Projectile.owner == Main.myPlayer && Main.mapFullscreen))
            {
                Projectile.Kill();
                return;
            }

            float attackSpeed = player.GetTotalAttackSpeed(DamageClass.Melee);
            float launchSpeed = LaunchSpeed * attackSpeed;
            switch (State)
            {
                case FlailState.Spinning:
                    Spin(player, center, launchSpeed);
                    break;

                case FlailState.LaunchingForward:
                    if (player.controlUseItem)
                        Drop();
                    else if (StateTimer++ >= LaunchTime || Projectile.Distance(center) >= FlailLength)
                    {
                        Projectile.velocity *= 0.3f;
                        ChangeState(FlailState.Retracting);
                    }
                    break;

                case FlailState.Retracting:
                case FlailState.ForcedRetracting:
                    Retract(player, center, attackSpeed);
                    break;

                case FlailState.Ricochet:
                    if (StateTimer++ >= RicochetTime)
                        ChangeState(FlailState.Dropping);
                    else
                    {
                        Projectile.velocity.X *= 0.95f;
                        Projectile.velocity.Y += 0.6f;
                    }
                    break;

                case FlailState.Dropping:
                    if (!player.controlUseItem || Projectile.Distance(center) > launchSpeed * LaunchTime + 160f)
                        ChangeState(FlailState.ForcedRetracting);
                    else
                    {
                        Projectile.velocity.X *= 0.95f;
                        Projectile.velocity.Y += 0.8f;
                    }
                    break;
            }

            if (!Projectile.active)
                return;

            Projectile.tileCollide = State != FlailState.ForcedRetracting;
            Projectile.ownerHitCheck = State == FlailState.Spinning;
            Projectile.localNPCHitCooldown = State == FlailState.Spinning ? 20 : 10;
            UpdatePose(player, center);
        }

        private void Spin(Player player, Vector2 center, float launchSpeed)
        {
            if (Projectile.owner == Main.myPlayer)
            {
                Vector2 aim = (Main.MouseWorld - center).SafeNormalize(Vector2.UnitX * player.direction);
                player.ChangeDir(aim.X > 0f ? 1 : -1);
                if (!player.channel)
                {
                    Projectile.Center = center;
                    Projectile.velocity = aim * launchSpeed + player.velocity;
                    Projectile.ResetLocalNPCHitImmunity();
                    ChangeState(FlailState.LaunchingForward);
                    WaveIndex = Projectile.NewProjectile(Projectile.GetSource_FromThis(), Projectile.Center, Vector2.Zero, ModContent.ProjectileType<NeutrinoWave>(), (int)(Projectile.damage * 0.6f), 0f, Projectile.owner, Projectile.width, Projectile.whoAmI);
                    return;
                }
            }

            StateTimer++;
            Vector2 offset = new Vector2(player.direction).RotatedBy(MathHelper.TwoPi * StateTimer / 12f * player.direction);
            offset.Y *= 0.8f;
            if (offset.Y * player.gravDir > 0f)
                offset.Y *= 0.5f;

            Projectile.Center = center + offset * 30f + Vector2.UnitY * player.gfxOffY;
            Projectile.velocity = Vector2.Zero;
        }

        private void Drop()
        {
            // 投出或回收途中再次按住使用键，让球体落下。
            Projectile.velocity *= 0.2f;
            ChangeState(FlailState.Dropping);
        }

        private void Retract(Player player, Vector2 center, float attackSpeed)
        {
            bool forced = State == FlailState.ForcedRetracting;
            float speed = (forced ? 15f : 10f) * attackSpeed;
            float acceleration = (forced ? 6f : 3f) * attackSpeed;
            Vector2 toPlayer = center - Projectile.Center;
            if (toPlayer.LengthSquared() <= speed * speed)
            {
                Projectile.Kill();
                return;
            }

            if (!forced && player.controlUseItem)
            {
                Drop();
                return;
            }

            Vector2 targetVelocity = toPlayer.SafeNormalize(Vector2.Zero) * speed;
            Projectile.velocity = (Projectile.velocity * 0.98f).MoveTowards(targetVelocity, acceleration);
            if (forced && Vector2.Dot(toPlayer, toPlayer - Projectile.velocity) < 0f)
                Projectile.Kill();
        }

        private void UpdatePose(Player player, Vector2 center)
        {
            Vector2 offset = Projectile.Center - center;
            if (State != FlailState.Spinning && offset.X != 0f)
                player.ChangeDir(offset.X > 0f ? 1 : -1);

            Projectile.direction = Projectile.spriteDirection = Projectile.velocity.X > 0f ? 1 : -1;
            if (State is FlailState.Ricochet or FlailState.Dropping)
            {
                if (Projectile.velocity.LengthSquared() > 1f)
                    Projectile.rotation = Projectile.velocity.ToRotation();
                Projectile.rotation += Projectile.velocity.X * 0.1f;
            }
            else
                Projectile.rotation = (-offset).ToRotation() + MathHelper.PiOver2;

            Projectile.timeLeft = 2;
            player.heldProj = Projectile.whoAmI;
            player.SetDummyItemTime(2);
            player.itemRotation = MathHelper.WrapAngle(offset.ToRotation() + (offset.X < 0f ? MathHelper.Pi : 0f));
        }

        public override bool OnTileCollide(Vector2 oldVelocity)
        {
            Vector2 velocity = Projectile.velocity;
            float bounce = State switch
            {
                FlailState.LaunchingForward or FlailState.Ricochet => 0.4f,
                FlailState.Dropping => 0f,
                _ => 0.2f
            };

            bool impact = false;
            if (oldVelocity.X != velocity.X)
            {
                Projectile.velocity.X = -oldVelocity.X * bounce;
                impact = Math.Abs(oldVelocity.X) > 4f;
                CollisionCount++;
            }
            if (oldVelocity.Y != velocity.Y)
            {
                Projectile.velocity.Y = -oldVelocity.Y * bounce;
                impact |= Math.Abs(oldVelocity.Y) > 4f;
                CollisionCount++;
            }

            if (State == FlailState.LaunchingForward)
            {
                ChangeState(FlailState.Ricochet);
                impact = true;
                Point start = Projectile.TopLeft.ToTileCoordinates();
                Point end = Projectile.BottomRight.ToTileCoordinates();
                Projectile.CreateImpactExplosion(2, Projectile.Center, ref start, ref end, Projectile.width, out bool shockwaves);
                Projectile.CreateImpactExplosion2_FlailTileCollision(Projectile.Center, shockwaves, velocity);
                Projectile.position -= velocity;
            }
            else if (State == FlailState.Retracting && CollisionCount >= 10f)
            {
                // 被地形阻挡多次后穿墙收回。
                ChangeState(FlailState.ForcedRetracting);
            }

            if (impact)
            {
                Projectile.netUpdate = true;
                Collision.HitTiles(Projectile.position, velocity, Projectile.width, Projectile.height);
                SoundEngine.PlaySound(SoundID.Dig, Projectile.Center);
            }
            return false;
        }

        public override bool? CanDamage()
        {
            if (State == FlailState.Spinning && StateTimer <= 12f)
                return false;

            return null;
        }

        public override bool? Colliding(Rectangle projHitbox, Rectangle targetHitbox)
        {
            if (State != FlailState.Spinning)
                return null;

            // 旋转时用整圈椭圆判定，避免漏掉两帧之间的目标。
            Vector2 center = Main.player[Projectile.owner].MountedCenter;
            Vector2 offset = targetHitbox.ClosestPointInRect(center) - center;
            offset.Y /= 0.8f;
            return offset.LengthSquared() <= 55f * 55f;
        }

        public override void ModifyHitNPC(NPC target, ref NPC.HitModifiers modifiers)
        {
            modifiers.HitDirectionOverride = Main.player[Projectile.owner].Center.X < target.Center.X ? 1 : -1;
            switch (State)
            {
                case FlailState.Spinning:
                    modifiers.SourceDamage *= 1.2f;
                    modifiers.Knockback *= 0.25f;
                    break;
                case FlailState.LaunchingForward:
                case FlailState.Retracting:
                    modifiers.SourceDamage *= 2f;
                    break;
                case FlailState.Dropping:
                    modifiers.Knockback *= 0.5f;
                    break;
            }
        }

        public override bool PreDraw(ref Color lightColor)
        {
            DrawChain();
            if (WaveIndex.GetProjectileOwner<NeutrinoWave>(out Projectile waveP) && waveP.owner == Projectile.owner)
                DrawWave(waveP.ai[0]);

            if (State == FlailState.LaunchingForward)
            {
                Texture2D texture = TextureAssets.Projectile[Type].Value;
                Vector2 origin = texture.Size() * 0.5f;
                SpriteEffects effects = Projectile.spriteDirection == 1 ? SpriteEffects.None : SpriteEffects.FlipHorizontally;
                int count = Math.Min(Projectile.oldPos.Length - 1, (int)StateTimer);
                for (int i = count; i > 0; i--)
                {
                    float progress = i / (float)Projectile.oldPos.Length;
                    Vector2 position = Projectile.oldPos[i] + Projectile.Size * 0.5f - Main.screenPosition;
                    position.Y += Projectile.gfxOffY;
                    Main.EntitySpriteDraw(texture, position, null, Projectile.GetAlpha(lightColor) * (1f - progress),
                        Projectile.rotation, origin, Projectile.scale - progress / 3f, effects);
                }
            }
            return true;
        }

        private void DrawWave(float width)
        {
            Texture2D texture = CoraliteAssets.Halo.CircleSPA.Value;
            Texture2D texture2 = CoraliteAssets.LightBall.TwistBallSPA.Value;
            Effect effect = ShaderLoader.GetShader("RandomContour");

            effect.Parameters["uTime"].SetValue(Main.GlobalTimeWrappedHourly * 1.3f);
            effect.Parameters["uExpandSpeed"].SetValue(0.4f);
            effect.Parameters["uWarpStrength"].SetValue(0.4f);
            effect.Parameters["uDistortStrength"].SetValue(0.3f);
            effect.Parameters["uDistortSpeed"].SetValue(0.30f);
            effect.Parameters["uContourColorCenter"].SetValue(new Vector3(1.7f));
            effect.Parameters["uContourColorEdge"].SetValue(new Color(110, 180, 140).ToVector3());
            effect.Parameters["uContourOpacity"].SetValue(1f);
            effect.Parameters["uNoiseScale"].SetValue(0.7f);
            effect.Parameters["uContourLevels"].SetValue(6f);
            effect.Parameters["uLineWidth"].SetValue(2f);

            SpriteBatch spriteBatch = Main.spriteBatch;
            spriteBatch.End();
            spriteBatch.Begin(SpriteSortMode.Immediate, BlendState.AlphaBlend, SamplerState.LinearClamp,
                DepthStencilState.None, RasterizerState.CullNone, effect, Main.GameViewMatrix.TransformationMatrix);

            Vector2 center = Projectile.Center - Main.screenPosition + Vector2.UnitY * Projectile.gfxOffY;

            spriteBatch.Draw(texture, center, null, Color.Silver * 0.5f, 0f, texture.Size() * 0.5f,
                width * 1.2f / texture.Width, SpriteEffects.None, 0f);

            spriteBatch.Draw(texture2, center, null, Color.Silver * 0.7f, 0f, texture2.Size() * 0.5f,
                width * 0.7f / texture2.Width, SpriteEffects.None, 0f);

            spriteBatch.End();
            spriteBatch.Begin(SpriteSortMode.Deferred, BlendState.AlphaBlend, Main.DefaultSamplerState,
                DepthStencilState.None, Main.Rasterizer, null, Main.GameViewMatrix.TransformationMatrix);
        }

        private void DrawChain()
        {
            Texture2D texture = NeutrinoChain.Value;
            Vector2 hand = Main.GetPlayerArmPosition(Projectile);
            hand.Y -= Main.player[Projectile.owner].gfxOffY;
            Vector2 toHand = hand - Projectile.Center;
            Vector2 direction = toHand.SafeNormalize(Vector2.Zero);
            float rotation = direction.ToRotation();
            Vector2 origin = new Vector2(0f, texture.Height * 0.5f);
            float length = toHand.Length();

            for (int distance = 0; distance < length; distance += texture.Width)
            {
                Vector2 position = Projectile.Center + direction * distance;
                int width = Math.Min(texture.Width, (int)Math.Ceiling(length - distance));
                Rectangle source = new Rectangle(0, 0, width, texture.Height);
                Main.EntitySpriteDraw(texture, position - Main.screenPosition, source, Lighting.GetColor(position.ToTileCoordinates()),
                    rotation, origin, 1f, SpriteEffects.None);
            }
        }
    }

    public class NeutrinoWave : ModProjectile
    {
        public override string Texture => AssetDirectory.Blank;
        public ref float Width => ref Projectile.ai[0];

        public override void SetDefaults()
        {
            Projectile.width = Projectile.height = 2;
            Projectile.aiStyle = -1;
            Projectile.tileCollide = false;
            Projectile.ignoreWater = true;
            Projectile.hide = true;
            Projectile.friendly = true;
            Projectile.timeLeft = 30;
            Projectile.penetrate = -1;
            Projectile.usesLocalNPCImmunity = true;
            Projectile.localNPCHitCooldown = 25;
        }

        public override bool ShouldUpdatePosition() => false;

        public override void AI()
        {
            if (!Projectile.ai[1].GetProjectileOwner<NeutrinoProj>(out Projectile owner)
                || owner.owner != Projectile.owner || owner.whoAmI != Projectile.ai[1])
            {
                Projectile.Kill();
                return;
            }

            Projectile.Center = owner.Center;

            if (owner.ModProjectile is NeutrinoProj proj)
            {
                Projectile.timeLeft = 2;
                if (proj.State == NeutrinoProj.FlailState.ForcedRetracting || proj.State == NeutrinoProj.FlailState.Retracting)
                    Width = MathHelper.Lerp(Width, 2, 0.15f);
                else
                    Width = MathHelper.Lerp(Width, 144f, 0.15f);

                if (Projectile.width != (int)Width)
                    Projectile.Resize((int)Width, (int)Width);

                Lighting.AddLight(Projectile.Center, new Vector3(0.8f, 1f, 0.9f) * Width / 144f);
            }
        }
    }
}
