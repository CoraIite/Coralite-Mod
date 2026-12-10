using Coralite.Core.Attributes;

namespace Coralite.Content.ModPlayers
{
    [PlayerEffect(IgnoreSelfName = true
    , ExtraEffectNames = [
        NoTileCollide,
        ])]
    public class MiscPlayerEffects
    {
        public const string NoTileCollide = "NoTileCollide";
    }
}
