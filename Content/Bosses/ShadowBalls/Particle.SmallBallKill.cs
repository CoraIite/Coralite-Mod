using Coralite.Core;
using Coralite.Core.Prefabs.Particles;

namespace Coralite.Content.Bosses.ShadowBalls
{
    public class SmallBallKill() : BaseFrameParticle(1, 5, 3)
    {
        public override string Texture => AssetDirectory.ShadowBalls + Name;

        public override void SetProperty()
        {
            PRTDrawMode = PRTDrawModeEnum.NonPremultiplied;
        }

        public override Color GetColor()
        {
            return Color;
        }
    }
}
