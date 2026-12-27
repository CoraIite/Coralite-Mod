using Coralite.Core;
using Coralite.Core.Prefabs.Particles;

namespace Coralite.Content.Bosses.ShadowBalls
{
    public class MercuryExplosion() : BaseFrameParticle(1, 10, 2, randRot: true)
    {
        public override string Texture => AssetDirectory.ShadowBalls + Name;

        public override void SetProperty()
        {
            base.SetProperty();
            PRTDrawMode = PRTDrawModeEnum.AlphaBlend;
        }
    }
}
