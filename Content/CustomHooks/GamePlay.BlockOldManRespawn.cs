using Coralite.Content.Bosses.ShadowBalls;
using Mono.Cecil.Cil;
using MonoMod.Cil;
using System;
using Terraria;

namespace Coralite.Content.CustomHooks
{
    public sealed class BlockOldManRespawn : HookGroup
    {
        public override void Load()
        {
            IL_Main.UpdateTime_SpawnTownNPCs += EditOldManSpawn;
        }

        public override void Unload()
        {
            IL_Main.UpdateTime_SpawnTownNPCs -= EditOldManSpawn;
        }

        private static void EditOldManSpawn(ILContext il)
        {
            ILCursor c = new ILCursor(il);

            ILLabel vanillaSkipLabel = null;

            if (!c.TryGotoNext(
                MoveType.Before,
                i => i.MatchLdsfld<NPC>(nameof(NPC.downedBoss3)),
                i => i.MatchBrtrue(out vanillaSkipLabel)))
            {
                throw new Exception("你干集贸呢，给我地牢老人生成检测改了干什么？");
            }

            c.EmitDelegate(ShouldBlockOldManSpawn);
            c.Emit(OpCodes.Brtrue, vanillaSkipLabel);
        }

        private static bool ShouldBlockOldManSpawn()
        {
            if (NPC.AnyNPCs(ModContent.NPCType<ShadowBall>()))
                return true;

            int t = ModContent.ProjectileType<SpawnProj>();

            foreach (var proj in Main.ActiveProjectiles)
                if (proj.type == t)
                    return true;

            return false;
        }
    }
}
