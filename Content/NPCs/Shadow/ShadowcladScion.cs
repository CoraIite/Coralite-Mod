using Coralite.Content.Items.Shadow;
using Coralite.Content.Particles;
using Coralite.Core;
using Coralite.Core.Systems.BossSystems;
using Coralite.Helpers;
using InnoVault.PRT;
using Microsoft.Xna.Framework.Graphics;
using System;
using Terraria;
using Terraria.GameContent.ItemDropRules;
using Terraria.ID;

namespace Coralite.Content.NPCs.Shadow
{
    public class ShadowcladScion : ModNPC
    {
        public override string Texture => AssetDirectory.ShadowNPCs + Name;
        public Player Target => Main.player[NPC.target];

        public ref float State => ref NPC.ai[0];
        public ref float SkipFaceCheck => ref NPC.ai[1];
        public ref float Timer => ref NPC.localAI[1];
        public ref float JumpCount => ref NPC.ai[2];
        public ref float Hard => ref NPC.ai[3];

        public override void Load()
        {
            if (!Main.dedServ)
                this.LoadGore(3);
        }

        public override void SetStaticDefaults()
        {
            Main.npcFrameCount[NPC.type] = 15;
        }

        public override void SetDefaults()
        {
            NPC.width = 28;
            NPC.height = 48;
            NPC.lifeMax = 200;
            NPC.damage = 20;
            NPC.defense = 8;
            NPC.knockBackResist = 0.5f;
            NPC.aiStyle = -1;

            NPC.value = Item.buyPrice(0, 0, 3, 50);

            NPC.noGravity = false;
            NPC.noTileCollide = false;

            NPC.HitSound = CoraliteSoundID.ShadowflameApparition_NPCHit52;
            NPC.DeathSound = CoraliteSoundID.ShadowflameApparition_NPCDeath55;
        }

        public override float SpawnChance(NPCSpawnInfo spawnInfo)
        {
            if (spawnInfo.Player.ZoneDungeon
                && ModContent.GetInstance<DownedShadowBall>().Value)
            {
                if (NPC.downedPlantBoss)
                    return 0.06f;

                return 0.1f;
            }

            //if (spawnInfo.Player.InModBiome<ShadowCastleBiome>() && CoraliteSets.Tiles.ShadowCastle[spawnInfo.SpawnTileType])
            //    return 0.08f;
            return 0f;
        }

        public override void ModifyNPCLoot(NPCLoot npcLoot)
        {
            npcLoot.Add(ItemDropRule.Common(ModContent.ItemType<ShadowLiquid>(), 1, 1, 3));
        }

        public override bool? CanFallThroughPlatforms() => NPC.Center.Y < (Target.Center.Y - NPC.height);

        public override void ModifyIncomingHit(ref NPC.HitModifiers modifiers)
        {
            if (Hard == 1)
            {
                modifiers.FinalDamage *= 0.1f;
            }
        }

        public override void HitEffect(NPC.HitInfo hit)
        {
            if (Hard == 1)
            {
                Helper.PlayPitched(CoraliteSoundID.Metal_NPCHit4, NPC.Center, pitch: 0.3f);
            }
        }

        public override bool SpecialOnKill()
        {
            if (Helper.NotServer)
                this.SpawnGore(3);

            for (int i = 0; i < 12; i++)
            {
                Dust d = Dust.NewDustPerfect(Main.rand.NextVector2FromRectangle(NPC.getRect()), DustID.Shadowflame, Helper.NextVec2Dir(0.5f, 2f));
                d.noGravity = true;
            }

            return base.SpecialOnKill();
        }

        public override void AI()
        {
            //脱战后消失
            if (Target.dead || !Target.active || (Target.Center - NPC.Center).Length() > 2000f)
                NPC.EncourageDespawn(10);

            NPC.spriteDirection = NPC.direction;

            switch (State)
            {
                default:
                case 0://初始化
                    JumpCount = 0;
                    NPC.TargetClosest(true);
                    if (/*false &&*/ Main.rand.NextBool(3)
                        && Vector2.Distance(Target.Center, NPC.Center) < 16 * 15
                        && NPC.velocity.Y == 0)//距离玩家近概率使用硬化
                    {
                        State = 2;
                        Timer = 120;

                        Helper.PlayPitched(CoraliteSoundID.Metal_NPCHit4, NPC.Center, pitch: 0.2f);
                        var p = PRTLoader.NewParticle<CrossLightParticle>(NPC.Center + new Vector2(NPC.spriteDirection * 16, -16), Vector2.Zero, Coralite.ShadowPurple, 1.5f);
                        p.Rotation = MathHelper.PiOver4;
                    }
                    else//默认状态
                    {
                        State = 1;
                        Timer = Main.rand.Next(60, 180);
                    }
                    SkipFaceCheck = 0;
                    NPC.direction = MathF.Sign(Target.Center.X - NPC.Center.X);
                    //if (SkipFaceCheck==1)
                    {
                        //NPC.direction *= -1;
                    }
                    NPC.frameCounter = 0;
                    NPC.netUpdate = true;

                    break;
                case 1://随便走走
                    if (SkipFaceCheck == 0 && MathF.Abs(Target.Center.X - NPC.Center.X) > 32 && MathF.Sign(Target.Center.X - NPC.Center.X) != NPC.direction)
                    {
                        State = 0;
                        return;
                    }

                    Helper.Movement_SimpleOneLine(ref NPC.velocity.X, NPC.direction, 1.55f, 0.09f, 0.2f, 0.9f);

                    JumpAI();
                    //如果一直在跳那么就往回走
                    if (JumpCount > 3)
                    {
                        SkipFaceCheck = SkipFaceCheck == 1 ? 0 : 1;

                        NPC.direction *= -1;
                        JumpCount = 0;
                    }

                    Timer--;
                    if (Timer < 0)
                    {
                        State = 0;
                        Timer = 0;
                        Hard = 0;
                    }
                    break;
                case 2:
                    {
                        Hard = 1;

                        NPC.velocity.X *= 0;

                        if (Timer % 8 == 0)
                        {
                            var p = PRTLoader.NewParticle<CrossLightParticle>(Main.rand.NextVector2FromRectangle(NPC.getRect()), Vector2.Zero, Coralite.ShadowPurple, 0.5f);
                            p.Rotation = MathHelper.PiOver4;


                        }

                        Timer--;
                        if (Timer < 0)
                        {
                            State = 1;
                            Timer = Main.rand.Next(80, 120);
                            Hard = 0;
                        }
                    }
                    break;
            }
        }

        public void JumpAI()
        {
            bool FaceSolidTile = false;
            bool playerOver = false;

            if (MathF.Abs(Target.Center.X - NPC.Center.X) < 16 * 7 && (Target.Bottom.Y - NPC.Bottom.Y) is (< -16 and > -16 * 20))
            {
                playerOver = true;
            }

            int Top2Tile_X = (int)NPC.Top.X / 16;
            int Top2Tile_Y = (int)(NPC.Top.Y / 16) - 1;
            int Position2Tile_X = (int)(NPC.Center.X + (NPC.width / 2) * NPC.direction) / 16;
            int Position2Tile_Y = (int)NPC.Center.Y / 16;

            //Position2Tile_X += ;
            Position2Tile_X += NPC.velocity.X >= 0 ? 1 : -1;

            if (WorldGen.SolidTile(Position2Tile_X, Position2Tile_Y))
                FaceSolidTile = true;
            if (Math.Abs(NPC.oldPosition.X - NPC.position.X) < 0.01f)
                FaceSolidTile = true;

            //如果面对的是实心物块以及头顶上有实心物块那么就跳不起来
            for (int i = -1; i < 2; i++)
                if (WorldGen.SolidTile(Top2Tile_X, Top2Tile_Y - i) && FaceSolidTile)
                {
                    JumpCount += 0.1f;
                    return;
                }

            Collision.StepUp(ref NPC.position, ref NPC.velocity, NPC.width, NPC.height, ref NPC.stepSpeed, ref NPC.gfxOffY);

            if (NPC.velocity.Y == 0f && (FaceSolidTile || playerOver))//面前有方块时起跳
            {
                int Bottom2Tile_Y = (int)NPC.Bottom.Y / 16;
                float jumpAccel = 0f;

                for (int i = 1; i < 6; i++)
                {
                    if (WorldGen.SolidTile(Position2Tile_X, Bottom2Tile_Y - i))
                        jumpAccel = (-MathF.Sqrt(i) * 3.3f) - 0.1f;
                }

                if (playerOver)
                {
                    jumpAccel = Helper.Clamp((Target.Bottom.Y - NPC.Bottom.Y) / 20, -8, -6);
                }

                NPC.velocity.Y = jumpAccel;
                JumpCount += 1f;
            }
        }

        public override void FindFrame(int frameHeight)
        {
            switch (State)
            {
                default:
                case 0:
                case 1:
                    if (NPC.velocity.Y != 0)
                    {
                        NPC.frame.Y = 0;
                        return;
                    }

                    if (++NPC.frameCounter > 2)
                    {
                        NPC.frameCounter = 0;
                        NPC.frame.Y++;
                        if (NPC.frame.Y > 14)
                        {
                            NPC.frame.Y = 1;
                        }
                    }
                    break;
                case 2:
                    NPC.frame.Y = 13;
                    break;
            }
        }

        public override bool PreDraw(SpriteBatch spriteBatch, Vector2 screenPos, Color drawColor)
        {
            Texture2D tex = NPC.GetTextureValue();
            var box = new Rectangle(0, NPC.frame.Y, 1, Main.npcFrameCount[NPC.type]);
            Vector2 pos = NPC.Center - screenPos;
            SpriteEffects effect = NPC.spriteDirection > 0 ? 0 : SpriteEffects.FlipHorizontally;

            if (Hard == 1)
            {
                Color highC = Coralite.ShadowPurple * 0.7f;
                highC.A = 0;

                for (int i = 0; i < 4; i++)
                {
                    tex.QuickCenteredDraw(spriteBatch, box, pos + (Main.GlobalTimeWrappedHourly + i * MathHelper.PiOver2).ToRotationVector2() * 5, highC, NPC.rotation, NPC.scale, effect);
                }
            }

            tex.QuickCenteredDraw(spriteBatch, box, pos, drawColor, NPC.rotation, NPC.scale, effect);

            return false;
        }
    }
}
