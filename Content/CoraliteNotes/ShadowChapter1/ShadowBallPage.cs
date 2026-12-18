using Coralite.Core;
using Coralite.Helpers;
using Microsoft.Xna.Framework.Graphics;
using Terraria.Localization;

namespace Coralite.Content.CoraliteNotes.ShadowChapter1
{
    [VaultLoaden(AssetDirectory.NoteShadow1)]
    public class ShadowBallPage : KnowledgePage
    {
        public static LocalizedText Title { get; private set; }
        public static LocalizedText Description { get; private set; }

        //private ScaleController _scale1 = new ScaleController(1f, 0.2f);

        public static ATex MercuryLantern { get; private set; }

        public override void OnInitialize()
        {
            Title = this.GetLocalization(nameof(Title));
            Description = this.GetLocalization(nameof(Description));
        }

        //public override void Recalculate()
        //{
        //    _scale1.ResetScale();
        //    base.Recalculate();
        //}

        protected override void DrawSelf(SpriteBatch spriteBatch)
        {
            DrawTitleH1(spriteBatch, Title, Coralite.ShadowPurple);
            DrawParaNormal(spriteBatch, Description, Position.Y + TitleHeight, out _);

            Texture2D tex = MercuryLantern.Value;

            tex.QuickBottomDraw(spriteBatch, Bottom - new Vector2(0, 10));

            //#region 绘制噩梦竖琴

            //Vector2 picturePos = new Vector2(Center.X - 205, Center.Y - 170);
            //Helper.DrawMouseOverScaleTex<NightmareHarp>(spriteBatch, picturePos
            //    , ref _scale1, 1.5f, 5, fadeWithOriginScale: true);

            //#endregion
        }
    }
}
