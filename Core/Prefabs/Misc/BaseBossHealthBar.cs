using Coralite.Core.Systems.BossSystems;
using Coralite.Helpers;
using Microsoft.Xna.Framework.Graphics;
using ReLogic.Graphics;
using System.Collections.Generic;
using Terraria;
using Terraria.DataStructures;
using Terraria.GameContent;
using Terraria.GameContent.UI.BigProgressBar;

namespace Coralite.Core.Prefabs.Misc
{
    public abstract class BaseBossHealthBar : ModBossBar
    {
        private int bossHeadIndex = -1;
        protected Vector2 offset;
        private int oldLife;

        public virtual int FrameCount => 4;

        /// <summary> 血条背景的尺寸 </summary>
        public virtual Point BarSize => new(406, 20);

        public virtual int HealthBarFrameWidth => 2;

        /// <summary>
        /// 血条背景的左上角位置<br></br>
        /// 为血条背景这一帧对应的血条左上角到帧左上角的距离
        /// </summary>
        public virtual Point BackgroundTopLeftOffset => new(66, 20);

        /// <summary> 血条图标的偏移量 </summary>
        public virtual Vector2 IconOffset => new(34, 14);
        /// <summary>
        /// 实际上是个BUG，但是用到的东西太多了...
        /// 总之如果是单BOSS图标就不用管他直接调参上面的东西<br></br>
        /// 对于多BOSS图标的就要关闭这个了
        /// </summary>
        public virtual bool IconExtraAddHalfSize => true;

        /// <summary> 血条背景的框线宽度 </summary>
        public virtual int BackgroundEdgeWidth => 2;

        /// <summary> NPC处于无敌状态的血条颜色，通常是变暗 </summary>
        public virtual Color DontTakeDamageColor => Color.DarkGray * 0.5f;
        public virtual Color BarColor => Color.White;
        public virtual Color BackgroundColor => Color.White;

        public virtual int BarFrameY => 1;
        public virtual int BackFrameY => 2;

        /// <summary> 是否使用特殊的血条特效，包括掉血特效和震动效果 </summary>
        public virtual bool UseBarVisualEffect { get => true; }

        protected List<LifeLostData> _lifeLostDatas;

        /// <summary>
        /// 失去的生命多少
        /// </summary>
        protected class LifeLostData(Vector2 topLeft, float length)
        {
            public bool active = true;
            public Vector2 topLeft = topLeft;
            public readonly float length = length;

            private float _alpha = 1;
            private float _yExpand = 2f;
            private int _timer = 0;

            public void Update()
            {
                //先聚集之后上升
                const float expandTime = 8;
                const float fadeTime = 10;

                if (_timer < expandTime)
                {
                    _yExpand = Helper.Lerp(2f, 1, _timer / expandTime);
                }
                else
                {
                    _alpha -= 1 / fadeTime;
                    topLeft.Y -= 1f;
                    if (_alpha < 0.1f)
                        active = false;
                }

                _timer++;
            }

            public void Draw(SpriteBatch spriteBatch, Texture2D barTexture, Rectangle frame, Vector2 offset)
            {
                Color c = Color.White;
                c.A = 0;
                c *= _alpha;
                Vector2 stretchScale = new(length / frame.Width, 1f);
                Vector2 pos = topLeft + offset;
                Vector2 origin = new(0, frame.Height / 2);

                for (int i = 0; i < 3; i++)
                {
                    spriteBatch.Draw(barTexture, pos + origin, frame, c, 0f, origin, stretchScale, SpriteEffects.None, 0f);
                    c *= 0.8f;
                    stretchScale.Y *= _yExpand;
                }
            }
        }

        public override ATex GetIconTexture(ref Rectangle? iconFrame)
        {
            if (bossHeadIndex != -1)
                return TextureAssets.NpcHeadBoss[bossHeadIndex];
            return null;
        }

        public override bool PreDraw(SpriteBatch spriteBatch, NPC npc, ref BossBarDrawParams drawParams)
        {
            bossHeadIndex = npc.GetBossHeadTextureIndex();
            Texture2D barTexture = drawParams.BarTexture;
            Texture2D iconTexture = drawParams.IconTexture;
            Vector2 barCenter = drawParams.BarCenter;
            Rectangle iconFrame = drawParams.IconFrame;
            Color iconColor = drawParams.IconColor;
            float iconScale = drawParams.IconScale;
            bool showText = drawParams.ShowText;
            float life = drawParams.Life;
            float lifeMax = drawParams.LifeMax;

            int currentBarLength = (int)(BarSize.X * (float)npc.life / npc.lifeMax);
            currentBarLength -= currentBarLength % 2;

            Rectangle barPosition = Utils.CenteredRectangle(barCenter, (BarSize + new Point(4, 0)).ToVector2());
            Vector2 barTopLeft = barPosition.TopLeft();
            Vector2 topLeft = barTopLeft - BackgroundTopLeftOffset.ToVector2();

            #region 背景
            DrawBackground(spriteBatch, barTexture, topLeft, barTexture.Frame(verticalFrames: FrameCount, frameY: 3));
            #endregion

            Point topLeftOffset = BackgroundTopLeftOffset + new Point(BackgroundEdgeWidth, 0);

            barPosition = Utils.CenteredRectangle(barCenter, BarSize.ToVector2());
            barTopLeft = barPosition.TopLeft();
            topLeft = barTopLeft - topLeftOffset.ToVector2();

            #region 条条
            Rectangle barFrame = barTexture.Frame(verticalFrames: FrameCount, frameY: BarFrameY);   //这里和原版的不一样 抄的时候注意点
            barFrame.X += topLeftOffset.X;
            barFrame.Y += topLeftOffset.Y;
            barFrame.Width = HealthBarFrameWidth;
            barFrame.Height = BarSize.Y;
            Vector2 stretchScale = new(currentBarLength / (float)barFrame.Width, 1f);
            Color barColor = npc.dontTakeDamage ? DontTakeDamageColor : BarColor;

            DrawBar(spriteBatch, barTexture, barTopLeft, barFrame, barColor, stretchScale, npc);
            #endregion

            #region 顶端的绘制
            Rectangle tipFrame = barTexture.Frame(verticalFrames: FrameCount, frameY: BackFrameY);  //这里和原版的不一样 抄的时候注意点
            tipFrame.X += topLeftOffset.X;
            tipFrame.Y += topLeftOffset.Y;
            tipFrame.Width = BackgroundEdgeWidth;
            tipFrame.Height = BarSize.Y;

            DrawTip(spriteBatch, barTexture, barTopLeft, tipFrame, Color.White, currentBarLength, npc);
            #endregion

            #region 框框的绘制
            Rectangle frameFrame = barTexture.Frame(verticalFrames: FrameCount, frameY: 0);
            DrawFrame(spriteBatch, barTexture, topLeft, frameFrame);
            #endregion

            #region 绘制额外失去的血量

            if (UseBarVisualEffect)
            {
                _lifeLostDatas ??= new List<LifeLostData>();

                if (npc.life < oldLife && oldLife != -1)
                {
                    int lostLife = oldLife - npc.life;
                    float lostLength = (float)BarSize.X * lostLife / npc.lifeMax;
                    lostLength -= currentBarLength % 2;

                    _lifeLostDatas.Add(new LifeLostData(barTopLeft + new Vector2(barFrame.Width * stretchScale.X, 0)
                        , lostLength < 0.5f ? 0.5f : lostLength));

                    //设置随机移动
                    SetRandomOffset(lostLife, npc.lifeMax);
                }

                _lifeLostDatas.RemoveAll(d => !d.active);

                UpdateLostLifeData(spriteBatch, barTexture, barTopLeft, barFrame, npc);
            }

            #endregion

            #region 图标的绘制
            Vector2 iconOffset = IconOffset;     //应该在哪绘制图标
            Vector2 iconSize = iconTexture.Size();   //这个要跟着贴图变化
            Vector2 iconPos = iconOffset + (IconExtraAddHalfSize ? iconSize / 2f : Vector2.Zero);
            DrawIcon(spriteBatch, iconTexture, topLeft + iconPos, iconFrame, iconColor, iconScale);
            #endregion

            DrawNumber_Total(spriteBatch, npc, drawParams, showText, life, lifeMax, barPosition);

            oldLife = npc.life;
            offset = Vector2.SmoothStep(offset, Vector2.Zero, 0.2f);

            return false;
        }

        public virtual void UpdateLostLifeData(SpriteBatch spriteBatch, Texture2D barTexture, Vector2 barTopLeft, Rectangle barFrame, NPC npc)
        {
            for (int i = 0; i < _lifeLostDatas.Count; i++)
            {
                _lifeLostDatas[i].Update();
                _lifeLostDatas[i].Draw(spriteBatch, barTexture, barFrame, offset);
            }
        }

        /// <summary>
        /// 里面会调用drawnumber，但是这个里面包含了更多内容
        /// </summary>
        /// <param name="spriteBatch"></param>
        /// <param name="npc"></param>
        /// <param name="drawParams"></param>
        /// <param name="showText"></param>
        /// <param name="life"></param>
        /// <param name="lifeMax"></param>
        /// <param name="barPosition"></param>
        public virtual void DrawNumber_Total(SpriteBatch spriteBatch, NPC npc, BossBarDrawParams drawParams, bool showText, float life, float lifeMax, Rectangle barPosition)
        {
            if (BigProgressBarSystem.ShowText && showText)
            {
                barPosition.Y += 2;
                if (npc.dontTakeDamage)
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

        public virtual void DrawNumber(SpriteBatch spriteBatch, BossBarDrawParams drawParams, float life, float lifeMax, Rectangle barPosition, NPC npc)
        {
            BigProgressBarHelper.DrawHealthText(spriteBatch, barPosition, drawParams.TextOffset, life, lifeMax);
        }

        public virtual void DrawBackground(SpriteBatch spriteBatch, Texture2D barTexture, Vector2 topLeft, Rectangle backFrame)
        {
            spriteBatch.Draw(barTexture, topLeft + offset, backFrame, BackgroundColor, 0f, Vector2.Zero, 1f, SpriteEffects.None, 0f);
        }

        public virtual void DrawBar(SpriteBatch spriteBatch, Texture2D barTexture, Vector2 barTopLeft, Rectangle barFrame, Color barColor, Vector2 stretchScale, NPC npc)
        {
            spriteBatch.Draw(barTexture, barTopLeft + offset, barFrame, barColor, 0f, Vector2.Zero, stretchScale, SpriteEffects.None, 0f);
        }

        public virtual void DrawTip(SpriteBatch spriteBatch, Texture2D barTexture, Vector2 barTopLeft, Rectangle tipFrame, Color barColor, float currentBarLength, NPC npc)
        {
            spriteBatch.Draw(barTexture, barTopLeft + offset + new Vector2(currentBarLength - 2, 0f), tipFrame, barColor, 0f, Vector2.Zero, new Vector2(1, 1), SpriteEffects.None, 0f);
        }

        public virtual void DrawFrame(SpriteBatch spriteBatch, Texture2D barTexture, Vector2 topLeft, Rectangle frameFrame)
        {
            spriteBatch.Draw(barTexture, topLeft + offset, frameFrame, Color.White, 0f, Vector2.Zero, 1f, SpriteEffects.None, 0f);
        }

        public virtual void DrawIcon(SpriteBatch spriteBatch, Texture2D iconTexture, Vector2 iconCenter, Rectangle iconFrame, Color iconColor, float iconScale)
        {
            spriteBatch.Draw(iconTexture, iconCenter + offset, iconFrame, iconColor, 0f, iconFrame.Size() / 2f, iconScale, SpriteEffects.None, 0f);
        }

        public virtual void SetRandomOffset(int lostLife, int lifeMax)
        {
            float lengthMax = 10;

            float length = lostLife / (float)lifeMax * 550;
            if (length > lengthMax)
                length = lengthMax;
            offset = Helper.NextVec2Dir(length, length * 1.1f);
        }

        public virtual void Reset(NPC npc)
        {
            _lifeLostDatas?.Clear();
            offset = Vector2.Zero;
            oldLife = -1;
        }
    }
}
