using Coralite.Core;
using Coralite.Helpers;
using Microsoft.Xna.Framework.Graphics;
using SteelSeries.GameSense;
using System;
using System.IO;
using Terraria;
using Terraria.DataStructures;
using Terraria.ID;

namespace Coralite.Content.Items.ShadowCastle
{
    public class ShadowPass : ModItem
    {
        private int ShootCount;

        public override string Texture => AssetDirectory.ShadowCastleItems + Name;

        public override void SetDefaults()
        {
            Item.SetWeaponValues(45, 4f);
            Item.SetShopValues(Terraria.Enums.ItemRarityColor.Orange3, Item.sellPrice(0, 2));
            Item.DefaultToMagicWeapon(ModContent.ProjectileType<ShadowPassProj>(), 14, 9, true);
            Item.useStyle = ItemUseStyleID.Swing;
            Item.noMelee = true;
            Item.autoReuse = true;
            Item.noUseGraphic = true;
            Item.UseSound = CoraliteSoundID.Swing_Item1;
            Item.mana = 4;
        }

        public override void NetSend(BinaryWriter writer) 
            => writer.Write(ShootCount);
        public override void NetReceive(BinaryReader reader) 
            => ShootCount = reader.ReadInt32();

        public override bool Shoot(Player player, EntitySource_ItemUse_WithAmmo source, Vector2 position, Vector2 velocity, int type, int damage, float knockback)
        {
            if (TryRecall(player))
                return false;

            Vector2 dir = (Main.MouseWorld - player.MountedCenter).SafeNormalize(Vector2.Zero);

            switch (ShootCount)
            {
                default:
                case 0:
                case 1:
                    ShadowPassProj.SpawnStarDust(player.MountedCenter + dir * 32f);

                    Projectile.NewProjectile(source, player.MountedCenter + dir * 32f, velocity,
                        type, damage, knockback, player.whoAmI);
                    break;
                case 2:
                    for (int i = -1; i < 2; i++)
                    {
                        float rotation = i * 0.2f;

                        Vector2 center = player.MountedCenter + dir.RotatedBy(rotation) * 32f;
                        ShadowPassProj.SpawnStarDust(center);

                        Projectile.NewProjectile(source, center, velocity.RotatedBy(rotation), type, damage, knockback, player.whoAmI);
                    }

                    break;
            }

            ShootCount++;
            if (ShootCount>2)
                ShootCount = 0;

            return false;
        }

        public static bool TryRecall(Player player)
        {
            int type = ModContent.ProjectileType<ShadowPassProj>();
            if (player.ownedProjectileCounts[type] <= 6)
                return false;

            bool recalled = false;
            foreach (Projectile projectile in Main.ActiveProjectiles)
            {
                if (projectile.owner != player.whoAmI || projectile.type != type || (projectile.ai[0] == 0 && projectile.ai[2]<60)
                    || projectile.ModProjectile is not ShadowPassProj pass || pass.IsReturning)
                    continue;

                pass.StartReturn();
                recalled = true;
            }

            return recalled;
        }
    }

    public class ShadowPassProj : ModProjectile
    {
        public override string Texture => AssetDirectory.ShadowCastleItems + Name;

        private enum PassState
        {
            Flying,
            StickToTile,
            StickToNPC,
            Returning
        }

        private ref float State => ref Projectile.ai[0];
        private ref float Target => ref Projectile.ai[1];
        private ref float Timer => ref Projectile.ai[2];

        public bool IsReturning => (PassState)State == PassState.Returning;


        public override void SetStaticDefaults()
        {
            Projectile.QuickTrailSets(Helper.TrailingMode.RecordAll, 20);
        }

        public override void SetDefaults()
        {
            Projectile.width = Projectile.height = 18;
            Projectile.aiStyle = -1;
            Projectile.friendly = true;
            Projectile.DamageType = DamageClass.Magic;
            Projectile.penetrate = -1;
            Projectile.tileCollide = true;
            Projectile.ignoreWater = true;
            Projectile.timeLeft = 60 * 30;
            Projectile.usesLocalNPCImmunity = true;
            Projectile.localNPCHitCooldown = -1;
            Projectile.extraUpdates = 1;
        }

        public override void OnSpawn(IEntitySource source)
        {
            Target = -1;
            if (Main.dedServ)
                return;

            Projectile.InitOldPosCache(20, useCenter: false);
            Projectile.InitOldRotCache(20);
        }

        public override void AI()
        {
            switch ((PassState)State)
            {
                case PassState.Flying:
                    Projectile.rotation += 0.2f * Math.Sign(Projectile.velocity.X == 0 ? 1f : Projectile.velocity.X);
                    Projectile.velocity = Projectile.velocity.RotatedBy(MathF.Sin(Timer * 0.1f) * 0.01f);
                    Timer++;
                    break;
                case PassState.StickToNPC:
                    UpdateNPCAttachment();
                    break;
                case PassState.Returning:
                    UpdateReturning();
                    break;
            }
        }

        private void UpdateNPCAttachment()
        {
            if (Target < 0 || Target >= Main.maxNPCs)
            {
                StartReturn();
                return;
            }

            NPC target = Main.npc[(int)Target];
            if (!target.active || target.life <= 0)
            {
                StartReturn();
                return;
            }
        }

        private void UpdateReturning()
        {
            Player owner = Main.player[Projectile.owner];
            if (!owner.active || owner.dead)
            {
                Projectile.Kill();
                return;
            }

            Vector2 toOwner = owner.Center - Projectile.Center;
            if (toOwner.LengthSquared() < 24f * 24f)
            {
                Projectile.Kill();
                return;
            }

            Timer++;
            float speed = MathHelper.Min(6f + Timer * 0.9f, 18f);
            Projectile.velocity = toOwner.SafeNormalize(Vector2.Zero) * speed;
            Projectile.rotation += 0.7f * Math.Sign(Projectile.velocity.X == 0 ? 1f : Projectile.velocity.X);
        }

        public void StartReturn()
        {
            if (IsReturning)
                return;

            DetachFromNPC();
            State = (float)PassState.Returning;
            Timer = 0;
            Projectile.velocity = Vector2.Zero;
            Projectile.tileCollide = false;
            Projectile.timeLeft = 300;
            Projectile.ResetLocalNPCHitImmunity();
            Projectile.netUpdate = true;
        }

        private void DetachFromNPC()
        {
            if ((PassState)State != PassState.StickToNPC || Target < 0 || Target >= Main.maxNPCs)
                return;

            NPC target = Main.npc[(int)Target];
            if (target.active)
                Projectile.DeattachToTarget(target);

            Target = -1;
        }

        public override bool? CanDamage()
        {
            return (PassState)State is PassState.StickToTile or PassState.StickToNPC ? false : null;
        }

        public override void OnHitNPC(NPC target, NPC.HitInfo hit, int damageDone)
        {
            if ((PassState)State != PassState.Flying)
                return;

            if (!Projectile.AttachToTarget(target))
                return;

            Target = target.whoAmI;
            State = (float)PassState.StickToNPC;
            Timer = 0;
            Projectile.velocity = Vector2.Zero;
            Projectile.tileCollide = false;
            Projectile.netUpdate = true;
        }

        public override bool OnTileCollide(Vector2 oldVelocity)
        {
            if ((PassState)State != PassState.Flying)
                return false;

            Projectile.position += oldVelocity.SafeNormalize(Vector2.Zero) * 8f;
            Projectile.velocity = Vector2.Zero;
            Projectile.tileCollide = false;
            State = (float)PassState.StickToTile;
            Timer = 0;
            Projectile.netUpdate = true;
            return false;
        }

        public override void OnKill(int timeLeft)
        {
            DetachFromNPC();
        }

        public static void SpawnStarDust(Vector2 center)
        {
            if (Helper.IsServer)
                return;

            const float X = 5;
            const float Y = 7;

            for (int i = 0; i < 20; i++)
            {
                float rotation = MathHelper.TwoPi * i / 20f;
                float x = MathF.Cos(rotation);
                float y = MathF.Sin(rotation);
                Vector2 offset = new(x * x * x * X, y * y * y * Y);
                Dust dust = Dust.NewDustPerfect(center + offset, DustID.UnusedWhiteBluePurple,
                    offset.SafeNormalize(Vector2.Zero) * Main.rand.NextFloat(0.3f, 1.2f),newColor:new Color(150,0,200),
                    Scale: Main.rand.NextFloat(0.8f, 1.2f));
                dust.noGravity = true;
            }

            Vector2[] endpoints =
            [
                new Vector2(X, 0f),
                new Vector2(-X, 0f),
                new Vector2(0f, Y),
                new Vector2(0f, -Y)
            ];
            foreach (Vector2 endpoint in endpoints)
            {
                Dust dust = Dust.NewDustPerfect(center + endpoint, DustID.SilverFlame,
                    endpoint.SafeNormalize(Vector2.Zero) * Main.rand.NextFloat(1f, 2.5f),
                    Scale: Main.rand.NextFloat(1f, 1.4f));
                dust.noGravity = true;
            }
        }

        public override bool PreDraw(ref Color lightColor)
        {
            if ((PassState)State is PassState.Flying or PassState.Returning)
            {
                CoraliteSystem.InitBars();
                var bars = CoraliteSystem.Vertexes;
                int count = Projectile.oldPos.Length;
                for (int i = 0; i < count; i++)
                {
                    float factor = (float)i / count;
                    int index = count - 1 - i;
                    Vector2 center = Projectile.oldPos[index] + Projectile.Size / 2f;
                    Vector2 offset = (Projectile.oldRot[index] + MathHelper.PiOver2).ToRotationVector2() * (10f * factor);
                    Color color = Color.Lerp(new Color(111, 38, 170, 0), new Color(214, 132, 255, 150), factor);
                    bars.Add(new(center + offset, color, new Vector2(factor, 0)));
                    bars.Add(new(center - offset, color, new Vector2(factor, 1)));
                }

                Helper.DrawBasicTrail(bars, CoraliteAssets.Trail.EdgeSPA2.Value);
                Projectile.DrawShadowTrails(Coralite.ShadowPurple, 0.48f, 0.08f, 1, 6, 1, scaleStep: 0.025f);
            }

            Texture2D texture = Projectile.GetTextureValue();
            Vector2 position = Projectile.Center - Main.screenPosition;

            Main.spriteBatch.Draw(texture, position, null, lightColor, Projectile.rotation,
                texture.Size() / 2f, Projectile.scale, SpriteEffects.None, 0f);
            return false;
        }
    }
}
