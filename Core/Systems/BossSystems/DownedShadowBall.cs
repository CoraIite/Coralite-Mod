using Coralite.Core.Systems.WorldValueSystem;
using Terraria;
using Terraria.ID;

namespace Coralite.Core.Systems.BossSystems
{
    public partial class DownedBossSystem : ModSystem
    {
        public static void DownShadowBall()
        {
            DownedShadowBall d = ModContent.GetInstance<DownedShadowBall>();

            NPC.SetEventFlagCleared(ref NPC.downedBoss3, GameEventClearedID.DefeatedSkeletron);
            NetMessage.SendData(MessageID.WorldData);

            if (!d.Value)
                d.SetAndSync(true);
        }
    }

    public class DownedShadowBall : WorldFlag { }
}
