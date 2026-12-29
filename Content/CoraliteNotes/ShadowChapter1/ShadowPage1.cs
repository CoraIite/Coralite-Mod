using Coralite.Content.Items.Shadow;
using Coralite.Content.Items.ShadowCastle;
using Coralite.Core;
using Terraria;

namespace Coralite.Content.CoraliteNotes.ShadowChapter1
{
    public class ShadowPage1 : ItemShowPage
    {
        public override void AddImages()
        {
            //材料
            NewShadowImage<MercuryHardware>(new Vector2(-60, -30));
            NewShadowImage<ShadowLiquid>(new Vector2(60, 30));

            const int BallItems = 6;
            float rot = MathHelper.Pi;

            for (int i = 0; i < BallItems; i++)
            {
                Vector2 dir = rot.ToRotationVector2();
                dir.X *= 240;
                dir.Y *= 200;
                Vector2 pos = new Vector2(0, -40) + dir;
                switch (i)
                {
                    default:
                    case 0:
                        NewShadowImage<AnimaMundi>(pos);
                        break;
                    case 1:
                        NewShadowImage<InvertedShadow>(pos);
                        break;
                    case 2:
                        NewShadowImage<ShadowShield>(pos);
                        break;
                    case 3:
                        NewShadowImage<ShadowSword>(pos);
                        break;
                    case 4:
                        NewShadowImage<ShadowSickle>(pos);
                        break;
                    case 5:
                        NewShadowImage<ShadowChain>(pos);
                        break;
                }
                rot += MathHelper.Pi / (BallItems);
            }

            rot = 0;
            const int castleItems = 9;

            for (int i = 0; i < castleItems; i++)
            {
                Vector2 dir = rot.ToRotationVector2();
                dir.X *= 240;
                dir.Y *= 200;

                Vector2 pos = new Vector2(0, 40) + dir;
                switch (i)
                {
                    default:
                    case 0:
                        NewShadowImage<Shadura>(pos);
                        break;
                    case 1:
                        NewShadowImage<ShadowMask>(pos);
                        break;
                    case 2:
                        NewShadowImage<ShadowWave>(pos);
                        break;
                    case 3:
                        NewShadowImage<Neutrino>(pos);
                        break;
                    case 4:
                        NewShadowImage<ShadowSwordfish>(pos);
                        break;
                    case 5:
                        NewShadowImage<MercuryScepter>(pos);
                        break;
                    case 6:
                        NewShadowImage<ShadowDart>(pos);
                        break;
                    case 7:
                        NewShadowImage<ShellTransition>(pos);
                        break;
                    case 8:
                        NewShadowImage<TwinsYoyo>(pos);
                        break;
                }
                rot += MathHelper.Pi / (castleItems);
            }
        }

        public void NewShadowImage<T>(Vector2 pos) where T : ModItem
        {
            NewImage<T>(pos, Readfragment.KnowledgeButtonType.Rune, CoraliteConditions.DownedShadowBall)
                .SetColor(Coralite.ShadowPurple);
        }
    }
}
