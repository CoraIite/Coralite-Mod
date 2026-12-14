using Coralite.Content.CoraliteNotes.Readfragment;
using Coralite.Content.UI.UILib;
using Coralite.Core;
using Coralite.Core.Systems.KeySystem;

namespace Coralite.Content.CoraliteNotes.ShadowChapter1
{
    public class ShadowBallKnowledge : Knowledge
    {
        public override string Texture => AssetDirectory.ShadowBalls + "ShadowBall_Head_Boss";
        public override int FirstPageInCoraliteNote => CoraliteNoteUIState.BookPanel.GetPageIndex<ShadowBallPage>();

        public override KnowledgeButtonType ButtonStyle => KnowledgeButtonType.Rune;

        public override UIPage[] GetUIPages()
        {
            return [
                    new ShadowBallPage(),
                    new ShadowPage1(),
                ];
        }
    }
}
