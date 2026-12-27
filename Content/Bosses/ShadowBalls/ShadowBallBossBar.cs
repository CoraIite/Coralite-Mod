using Coralite.Core;
using Coralite.Core.Prefabs.Misc;
using Coralite.Core.Systems.BossSystems;
using Microsoft.Xna.Framework.Graphics;
using ReLogic.Graphics;
using Terraria;
using Terraria.DataStructures;
using Terraria.GameContent;
using Terraria.GameContent.UI.BigProgressBar;

namespace Coralite.Content.Bosses.ShadowBalls
{
    public class ShadowBallBossBar : BaseBossHealthBar
    {
        public override string Texture => AssetDirectory.ShadowBalls + Name;

        private static int lifeMax;
        private static int currentLife;
        private static int oldCurrentLife;

        public override Point BackgroundTopLeftOffset => new Point(66, 20);
        public override Point BarSize => new Point(408, 20);
        public override Vector2 IconOffset => new(45, 30);
        public override bool IconExtraAddHalfSize => false;

        public override void DrawBar(SpriteBatch spriteBatch, Texture2D barTexture, Vector2 barTopLeft, Rectangle barFrame, Color barColor, Vector2 stretchScale, NPC npc)
        {
            if (npc.ModNPC is ShadowBall ball)
            {
                barColor = GetShadowBallDontTakeDamage(npc, ball) ? DontTakeDamageColor : BarColor;

                var newFrame = new Rectangle(66, 192, (int)(stretchScale.X * barFrame.Width / BarSize.X * 414), 24);

                spriteBatch.Draw(barTexture, barTopLeft + offset + new Vector2(-2, -2), newFrame, barColor, 0f, Vector2.Zero, Vector2.One, SpriteEffects.None, 0f);

                if (ball.Phase == ShadowBall.AIPhases.P1_WithSmallBalls && ball.smallBalls.Count > 0)
                {
                    var r = barFrame;
                    r.Width = HealthBarFrameWidth;
                    r.Height = BarSize.Y;

                    int maxBall = ball.HowmanyPerSummon();
                    oldCurrentLife = currentLife;
                    lifeMax = maxBall * ball.smallBalls[0].lifeMax;
                    currentLife = 0;
                    foreach (var smallball in ball.smallBalls)
                        currentLife += smallball.life;

                    Vector2 scale = new(BarSize.X * (float)currentLife / lifeMax / barFrame.Width, 1f);
                    spriteBatch.Draw(barTexture, barTopLeft + offset, r, barColor, 0f, Vector2.Zero, scale, SpriteEffects.None, 0f);
                }
            }
        }

        public override void DrawTip(SpriteBatch spriteBatch, Texture2D barTexture, Vector2 barTopLeft, Rectangle tipFrame, Color barColor, float currentBarLength, NPC npc)
        {
            if (npc.ModNPC is ShadowBall ball && ball.Phase == ShadowBall.AIPhases.P1_WithSmallBalls && ball.smallBalls.Count > 0)
            {
                base.DrawTip(spriteBatch, barTexture, barTopLeft, tipFrame, barColor, BarSize.X * (float)currentLife / lifeMax, npc);
            }
        }

        public override void DrawBackground(SpriteBatch spriteBatch, Texture2D barTexture, Vector2 topLeft, Rectangle backFrame)
        {
        }

        public override void UpdateLostLifeData(SpriteBatch spriteBatch, Texture2D barTexture, Vector2 barTopLeft, Rectangle barFrame, NPC npc)
        {
            if (npc.ModNPC is ShadowBall ball)
            {
                if (ball.Phase == ShadowBall.AIPhases.P1_WithSmallBalls && ball.smallBalls.Count > 0)
                {
                    if (currentLife < oldCurrentLife && oldCurrentLife != -1)
                    {
                        int lostLife = oldCurrentLife - currentLife;
                        float lostLength = (float)BarSize.X * lostLife / lifeMax;
                        lostLength -= (BarSize.X * (float)currentLife / lifeMax) % 2;

                        _lifeLostDatas.Add(new LifeLostData(barTopLeft + new Vector2((float)BarSize.X * currentLife / lifeMax, 0)
                            , lostLength < 0.5f ? 0.5f : lostLength));

                        //设置随机移动
                        SetRandomOffset(lostLife, npc.lifeMax);
                    }

                    base.UpdateLostLifeData(spriteBatch, barTexture, barTopLeft, barFrame, npc);
                }
                else
                {
                    barFrame.X += 8;
                    barFrame.Y -= 2;
                    barFrame.Height += 4;
                    base.UpdateLostLifeData(spriteBatch, barTexture, barTopLeft + new Vector2(-2, 0), barFrame, npc);
                }
            }
        }

        public override void DrawNumber_Total(SpriteBatch spriteBatch, NPC npc, BossBarDrawParams drawParams, bool showText, float life, float lifeMax, Rectangle barPosition)
        {
            if (BigProgressBarSystem.ShowText && showText && npc.ModNPC is ShadowBall ball)
            {
                barPosition.Y += 2;

                if (GetShadowBallDontTakeDamage(npc, ball))
                {
                    DynamicSpriteFont font = FontAssets.ItemStack.Value;
                    Vector2 center = barPosition.Center.ToVector2() + drawParams.TextOffset;
                    center.Y += 1f;
                    string text = BossBarSystem.DontTakeDamage.Value;
                    Vector2 textSize = font.MeasureString(text);
                    Utils.DrawBorderStringFourWay(spriteBatch, font, text, center.X, center.Y, Color.White, Color.Black, textSize / 2);
                }
                else
                    DrawNumber(spriteBatch, drawParams, life, lifeMax, barPosition, npc);
            }
        }

        public override void DrawNumber(SpriteBatch spriteBatch, BossBarDrawParams drawParams, float life, float lifeMax, Rectangle barPosition, NPC npc)
        {
            if (npc.ModNPC is ShadowBall ball && ball.Phase == ShadowBall.AIPhases.P1_WithSmallBalls && ball.smallBalls.Count > 0)
            {
                int maxBall = ball.HowmanyPerSummon();
                int maxLife = maxBall * ball.smallBalls[0].lifeMax;
                int currLife = 0;
                foreach (var smallball in ball.smallBalls)
                    currLife += smallball.life;

                BigProgressBarHelper.DrawHealthText(spriteBatch, barPosition, drawParams.TextOffset, currLife, maxLife);
            }
            else
                base.DrawNumber(spriteBatch, drawParams, life, lifeMax, barPosition, npc);
        }

        public bool GetShadowBallDontTakeDamage(NPC npc, ShadowBall ball)
        {
            if (ball.Phase == ShadowBall.AIPhases.P1_WithSmallBalls)
                return false;

            return npc.dontTakeDamage;
        }
    }
}
