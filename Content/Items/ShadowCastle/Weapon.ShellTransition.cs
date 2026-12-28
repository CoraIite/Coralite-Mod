using Coralite.Content.Bosses.ShadowBalls;
using Coralite.Content.CoraliteNotes;
using Coralite.Content.CoraliteNotes.ShadowChapter1;
using Coralite.Core;
using Coralite.Core.Systems.KeySystem;
using Coralite.Helpers;
using InnoVault.GameContent.BaseEntity;
using InnoVault.PRT;
using Microsoft.Xna.Framework.Graphics;
using Terraria;
using Terraria.ID;

namespace Coralite.Content.Items.ShadowCastle
{
    public class ShellTransition : ModItem, IConsultableItem
    {
        public override string Texture => AssetDirectory.ShadowCastleItems + Name;

        public Knowledge GetKnowledge => CoraliteContent.GetKnowledge<ShadowBallKnowledge>();
        public int GetPageIndex => CoraliteNoteUIState.BookPanel.GetPageIndex<ShadowPage1>();

        public override void SetStaticDefaults()
        {
            ItemID.Sets.ShimmerTransformToItem[ItemID.MagicMissile] = Type;
            ItemID.Sets.ShimmerTransformToItem[Type] = ItemID.MagicMissile;
            Item.staff[Type] = true;
        }

        public override void SetDefaults()
        {
            Item.DefaultToMagicWeapon(ModContent.ProjectileType<ShellTransitionProj>(), 27, 10f, false);
            Item.SetWeaponValues(31, 5f);
            Item.SetShopValues(Terraria.Enums.ItemRarityColor.Orange3, Item.sellPrice(gold: 3));

            Item.useStyle = ItemUseStyleID.Shoot;
            Item.mana = 12;
            Item.channel = true;
            Item.useTurn = false;
            Item.UseSound = CoraliteSoundID.ThrowBottle_Item106 with { Pitch=0.3f};
        }
    }

    public class ShellTransitionProj : BaseHeldProj
    {
        public override string Texture => AssetDirectory.ShadowCastleItems + Name;

        public ref float State => ref Projectile.ai[0];
        private ref float Timer => ref Projectile.ai[1];
        private float drawScale = 1f;

        public override void SetDefaults()
        {
            Projectile.width = Projectile.height = 24;
            Projectile.aiStyle = -1;
            Projectile.timeLeft = 180;
            Projectile.penetrate = -1;
            Projectile.DamageType = DamageClass.Magic;
            Projectile.tileCollide = true;
            Projectile.ignoreWater = true;
            Projectile.netImportant = true;
        }

        public override bool? CanDamage() => false;

        public override bool OnTileCollide(Vector2 oldVelocity)
        {
            Projectile.TileReflect(oldVelocity, 1f);
            return false;
        }

        public override void OnKill(int timeLeft)
        {
            if (Helper.IsServer)
                return;

            for (int i = 0; i < 15; i++)
                Dust.NewDustPerfect(Projectile.Center, DustID.SilverCoin, Helper.NextVec2Dir(1f, 3f)).noGravity = true;
        }

        public override void Initialize()
        {
            if (Helper.IsServer)
                return;

            Projectile.InitOldPosCache(24);
            Projectile.InitOldRotCache(Projectile.oldPos.Length);
        }

        public override void AI()
        {
            if (!Owner.active || Owner.dead)
            {
                Projectile.Kill();
                return;
            }

            switch (State)
            {
                case 0://引导
                    Projectile.timeLeft = 180;
                    if (!Projectile.IsOwnedByLocalPlayer())
                        break;

                    Owner.itemTime = Owner.itemAnimation = Owner.itemTimeMax;

                    if (!Owner.channel)
                    {
                        State = 1;
                        Projectile.velocity = Projectile.velocity.SafeNormalize(Projectile.rotation.ToRotationVector2()) * 10f;
                        Projectile.netUpdate = true;
                        break;
                    }

                    float speed = MathHelper.Min(24, Projectile.Distance(Main.MouseWorld) * 0.2f);
                    Projectile.ChaseGradually(InMousePos, speed, 10, 11);
                    if (Projectile.velocity != Projectile.oldVelocity)
                        Projectile.netUpdate = true;

                    if (Timer % 5 == 0 && Projectile.IsOwnedByLocalPlayer())
                        TryAttack();

                    break;
                case 1://松手后直飞
                    float speed2 = MathHelper.Min(24, Projectile.Distance(Main.MouseWorld) * 0.2f);
                    Projectile.ChaseGradually(InMousePos, speed2, 50, 51);

                    Timer++;
                    if (Timer % 5 == 0 && Projectile.IsOwnedByLocalPlayer())
                        TryAttack();
                    break;
                case 2://静止
                    UpdateBurst();
                    break;
            }

            bool moving = Projectile.velocity.LengthSquared() > 0.01f;
            if (moving)
                Projectile.rotation = Projectile.velocity.ToRotation();

            if (Helper.IsServer)
                return;

            Projectile.UpdateOldPosCache(addVelocity: true);
            Projectile.UpdateOldRotCache();

            if (moving)
            {
                int d = Main.rand.NextFromList(1, 1, 1,1,2,3);
                int id = DustID.SilverCoin;
                float scale = Main.rand.NextFloat(0.6f, 0.8f);
                Color c = Color.White;
                if (d==2)
                {
                    id = DustID.AncientLight;
                    scale = Main.rand.NextFloat(0.8f, 1.5f);
                    c = new Color(70, 200, 255);
                }
                else if (d==3)
                {
                    id = DustID.Shadowflame;
                    scale = Main.rand.NextFloat(0.7f, 1.2f);
                }

                Projectile.SpawnTrailDust(6f, id, -Main.rand.NextFloat(0.1f, 0.4f), newColor: c, Scale: scale);
            }
        }

        private void TryAttack()
        {
            const float range = 16 * 14;
            if (!Helper.TryFindClosestEnemy(Projectile.Center, range,
                n => n.CanBeChasedBy() && Collision.CanHit(Projectile, n), out NPC first))
                return;

            State = 2;
            Timer = 0;
            UpdateBurst();
            Projectile.netUpdate = true;
            ShadowBall.MurcuryLaserSound(Projectile.Center);

            SpawnBurst(first);
            if (Helper.TryFindClosestEnemy(Projectile.Center, range,
                n => n.whoAmI != first.whoAmI && n.CanBeChasedBy() && Collision.CanHit(Projectile, n), out NPC second))
                SpawnBurst(second);
        }

        private void UpdateBurst()
        {
            Projectile.velocity = Vector2.Zero;
            Projectile.timeLeft = 2;
            Timer++;

            const int shrinkStart = ShellTransitionBurst.Duration - 20;
            if (Timer <= 14)
                drawScale = Helper.Lerp(1f, 1.2f, Helper.BezierEase(Timer / 14f));
            else if (Timer <= shrinkStart)
                drawScale = Helper.Lerp(1.2f, 1f, Helper.BezierEase((Timer - 14f) / (shrinkStart - 14f)));
            else
                drawScale = Helper.Lerp(1f, 0.0001f, Helper.BezierEase((Timer - shrinkStart) / 20f));

            if (Timer >= ShellTransitionBurst.Duration)
                Projectile.Kill();
        }

        private void SpawnBurst(NPC target)
        {
            Vector2 offset = target.Center - Projectile.Center;
            Projectile.NewProjectileFromThis<ShellTransitionBurst>(Projectile.Center, offset.SafeNormalize(Vector2.UnitX),
                Projectile.damage, Projectile.knockBack, ai0: offset.Length() + 16 * 8, ai1: target.whoAmI);
        }

        public override bool PreDraw(ref Color lightColor)
        {
            CoraliteSystem.InitBars();
            var bars = CoraliteSystem.Vertexes;
            int count = Projectile.oldPos.Length;
            for (int i = 0; i < count; i++)
            {
                float factor = (float)i / count;
                Vector2 center = Projectile.oldPos[i];
                Vector2 offset = (Projectile.oldRot[i] + MathHelper.PiOver2).ToRotationVector2() * (12f * factor);
                Color color = new Color(220, 230, 245, 80) * factor;
                bars.Add(new(center + offset, color, new Vector2(factor, 0)));
                bars.Add(new(center - offset, color, new Vector2(factor, 1)));
            }

            Helper.DrawBasicTrail(bars, CoraliteAssets.Trail.CircleSPA.Value);

            Texture2D mainTex = Projectile.GetTextureValue();
            Vector2 pos = Projectile.Center - Main.screenPosition;
            float scale = Projectile.scale * drawScale*0.8f;
            Color highlight = new(220, 230, 255, 50);

            for (int i = 0; i < 4; i++)
            {
                Vector2 offset = (Main.GlobalTimeWrappedHourly + i * MathHelper.PiOver2).ToRotationVector2() * (4f * scale);
                mainTex.QuickCenteredDraw(Main.spriteBatch, pos + offset, highlight, Projectile.rotation, scale);
            }

            mainTex.QuickCenteredDraw(Main.spriteBatch, pos, lightColor, Projectile.rotation, scale);
            return false;
        }
    }

    [VaultLoaden(AssetDirectory.ShadowCastleItems)]
    public class ShellTransitionBurst : ModProjectile
    {
        internal const int Duration = 40;

        public override string Texture => AssetDirectory.Trails + "LightShotSPA";
        public static ATex ShellTransitionGradient { get; private set; }

        private Vector2 Beam => Projectile.velocity * Projectile.ai[0];
        private ref float Target => ref Projectile.ai[1];
        private ref float Timer => ref Projectile.localAI[0];
        private ref float LaserWidth => ref Projectile.localAI[1];

        public override void SetDefaults()
        {
            Projectile.width = Projectile.height = 16;
            Projectile.timeLeft = Duration;
            Projectile.penetrate = -1;
            Projectile.DamageType = DamageClass.Magic;
            Projectile.friendly = true;
            Projectile.tileCollide = false;
            Projectile.ignoreWater = true;
            Projectile.usesLocalNPCImmunity = true;
            Projectile.localNPCHitCooldown = 20;
        }

        public override bool ShouldUpdatePosition() => false;
        public override bool? CanCutTiles() => false;

        public override bool? Colliding(Rectangle projHitbox, Rectangle targetHitbox)
        {
            float point = 0;
            return Collision.CheckAABBvLineCollision(targetHitbox.TopLeft(), targetHitbox.Size(),
                Projectile.Center, Projectile.Center + Projectile.velocity * (Projectile.ai[0] - 16 * 3), 10, ref point);
        }

        public override void ModifyHitNPC(NPC target, ref NPC.HitModifiers modifiers)
        {
            if (target.whoAmI != (int)Target)
                modifiers.FinalDamage *= 0.1f;
        }

        public override void OnHitNPC(NPC target, NPC.HitInfo hit, int damageDone)
        {
            if (target.whoAmI == (int)Target)
                Projectile.damage = (int)(Projectile.damage * 0.7f);
        }

        public override void AI()
        {
            if (Helper.IsServer)
                return;

            Timer++;
            if (Timer < 8 && Timer % 2 == 0)
            {
                Projectile.rotation = Projectile.velocity.ToRotation();
                float rot = Projectile.rotation + Main.rand.NextFloat(-0.7f, 0.7f);
                Vector2 pos = Projectile.Center + rot.ToRotationVector2() * Main.rand.NextFloat(0, 20);
                Particle p = PRTLoader.NewParticle<MercuryBurstParticle>(pos, Vector2.Zero,Scale:0.8f);
                p.Rotation = rot;
            }

            if (Timer <= 8)
                LaserWidth = 40f * Timer / 8f;
            else if (Projectile.timeLeft > 18)
                LaserWidth = Helper.Lerp(LaserWidth, 25f, 0.5f);
            else
                LaserWidth = 25f * Projectile.timeLeft / 18f;
        }

        public override bool PreDraw(ref Color lightColor)
        {
            MercuryBurst.DrawBeam(Projectile, Beam, LaserWidth, MathHelper.Min(Timer / 8f, 1f), ShellTransitionGradient.Value);
            return false;
        }
    }
}
