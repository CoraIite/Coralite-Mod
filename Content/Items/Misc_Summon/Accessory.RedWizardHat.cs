using Coralite.Core;
using Coralite.Core.Prefabs.Items;
using Coralite.Core.Prefabs.Projectiles;
using Coralite.Helpers;
using Microsoft.Xna.Framework.Graphics;
using System;
using Terraria;
using Terraria.ID;

namespace Coralite.Content.Items.Misc_Summon
{
    public class RedWizardHat() : BaseAccessory(ItemRarityID.Pink, Item.sellPrice(0, 3))
    {
        public override string Texture => AssetDirectory.Misc_Summon + Name;

        public override void SetDefaults()
        {
            base.SetDefaults();
            Item.DamageType = DamageClass.Summon;
            Item.damage = 80;
        }

        public override void UpdateAccessory(Player player, bool hideVisual)
        {
            if (player.dead)
                return;

            player.magmaStone = true;

            player.AddBuff(ModContent.BuffType<ForenaBuff>(), 2);

            int projType = ModContent.ProjectileType<Forena>();
            if (player.whoAmI == Main.myPlayer && player.ownedProjectileCounts[projType] == 0)
                Projectile.NewProjectile(player.GetSource_Accessory(Item), player.Center, Vector2.Zero, projType, 0, 0f, player.whoAmI);
        }
    }

    public class ForenaBuff : ModBuff
    {
        public override string Texture => AssetDirectory.Buffs + Name;

        public override void SetStaticDefaults()
        {
            Main.buffNoTimeDisplay[Type] = true;
            Main.buffNoSave[Type] = true;
        }
    }

    public class Forena : BasePetProj
    {
        public override string Texture => AssetDirectory.Misc_Summon + Name;
        protected override int PetBuffType => ModContent.BuffType<ForenaBuff>();

        private enum AIState
        {
            Idle,
            Walking,
            Flying,
            GroundAttack,
            FlyingAttack,
            HeadPat
        }

        private AIState State => (AIState)Projectile.ai[0];
        private float FollowOffsetX => 56f * Owner.direction;

        protected override void SetPetStaticDefaults()
        {
            Main.projFrames[Type] = 7;
        }

        protected override void SetPetDefaults()
        {
            Projectile.width = 24;
            Projectile.height = 56;
            Projectile.aiStyle = -1;
            Projectile.friendly = false;
            Projectile.decidesManualFallThrough = true;
        }

        public override bool OnTileCollide(Vector2 oldVelocity) => false;

        public override void AI()
        {
            if (!CheckActive(Owner))
                return;

            if (TeleportToOwner(Owner))
            {
                Projectile.velocity = Vector2.Zero;
                Projectile.netUpdate = true;
            }

            Projectile.shouldFallThrough = Owner.Bottom.Y - 12f > Projectile.Bottom.Y;

            switch (State)
            {
                case AIState.Idle:
                case AIState.Walking:
                    GroundAI();
                    break;
                case AIState.Flying:
                    FlyingAI();
                    break;
                case AIState.GroundAttack:
                    break;
                case AIState.FlyingAttack:
                    break;
                case AIState.HeadPat:
                    break;
            }
        }

        private void GroundAI()
        {
            Vector2 toOwner = Owner.Center - Projectile.Center;
            if (toOwner.Length() > 500f || Math.Abs(toOwner.Y) > 300f)
            {
                if (Projectile.velocity.Y * toOwner.Y < 0f)
                    Projectile.velocity.Y = 0f;

                ChangeState(AIState.Flying);
                FlyingAI();
                return;
            }

            GroundMovement(Owner.Center, maxSpeed: 7f, acceleration: 0.25f,
                followOffset: new Vector2(FollowOffsetX + Projectile.width * 0.5f, 0f));

            if (Projectile.velocity.X == 0f)
            {
                ChangeState(AIState.Idle);
                Projectile.UpdateFrameNormally(9, 3);
            }
            else
            {
                ChangeState(AIState.Walking);
                Projectile.frameCounter += (int)(Math.Abs(Projectile.velocity.X) * 0.5f);
                Projectile.UpdateFrameNormally(7, 7);
            }
        }

        private void FlyingAI()
        {
            // 玩家在空中悬停时竖直速度也可能为零，落地前确认脚下有地面或平台。
            if (Owner.velocity.Y == 0f && Projectile.Distance(Owner.Center) < 140f
                && Projectile.Bottom.Y <= Owner.Bottom.Y
                && Collision.SolidCollision(Owner.BottomLeft, Owner.width, 2, acceptTopSurfaces: true)
                && !Collision.SolidCollision(Projectile.position, Projectile.width, Projectile.height))
            {
                Projectile.velocity.Y = Math.Max(Projectile.velocity.Y, -6f);
                Projectile.rotation = 0f;
                ChangeState(AIState.Idle);
                return;
            }

            Projectile.tileCollide = false;
            float bob = MathF.Sin(++Projectile.localAI[0] * 0.06f) * 4f;
            Vector2 hoverPos = Owner.Center + new Vector2(FollowOffsetX, -20f + bob);
            Vector2 correction = Vector2.Zero.MoveTowards((hoverPos - Projectile.Center) * 0.1f, 12f);
            Projectile.velocity = Vector2.Lerp(Projectile.velocity, Owner.velocity + correction, 0.1f);

            if (CanTurnHorizontally)
                Projectile.spriteDirection = Math.Sign(Projectile.velocity.X);
            Projectile.rotation = MathHelper.Clamp(Projectile.velocity.X * 0.03f, -0.25f, 0.25f);
            Projectile.UpdateFrameNormally(5, 3);

            if (!Main.dedServ)
            {
                Vector2 tail = new Vector2(-22f * Projectile.spriteDirection, 20f).RotatedBy(Projectile.rotation) * Projectile.scale;
                for (int i = 0; i < 2; i++)
                {
                    Dust fire = Dust.NewDustPerfect(Projectile.Center + tail + Main.rand.NextVector2Circular(8f, 8f),
                        DustID.Torch, -Projectile.velocity * Main.rand.NextFloat(0.3f, 0.6f) + new Vector2(-Projectile.spriteDirection * Main.rand.NextFloat(1, 2), 0), Scale: Main.rand.NextFloat(1.1f, 1.5f));
                    fire.noGravity = true;
                }
            }
        }

        private void ChangeState(AIState state)
        {
            if (State == state)
                return;

            Projectile.ai[0] = (int)state;
            Projectile.frame = 0;
            Projectile.frameCounter = 0;
            Projectile.tileCollide = state != AIState.Flying;
            Projectile.netUpdate = true;
        }

        public override bool PreDraw(ref Color lightColor)
        {
            int column = State == AIState.Walking ? Projectile.frame : Projectile.frame % 4;
            Rectangle frame = new Rectangle(column, (int)State, 8, 7);
            SpriteEffects effects = Projectile.spriteDirection < 0 ? SpriteEffects.FlipHorizontally : SpriteEffects.None;
            Projectile.QuickFrameDraw(frame, lightColor, 0f, effects);
            return false;
        }
    }
}
