using Coralite.Content.ModPlayers;
using Mono.Cecil.Cil;
using MonoMod.Cil;
using System;
using System.Linq;
using Terraria;

namespace Coralite.Content.CustomHooks
{
    public class PlayerCollide : HookGroup
    {
        public override void Load()
        {
            IL_Player.Update += IgnorePlayerTerrain;
        }

        public override void Unload()
        {
            IL_Player.Update -= IgnorePlayerTerrain;
        }

        private static bool IgnoresTiles(Player player)
            => player.TryGetModPlayer(out CoralitePlayer cp)
                && cp.HasEffect(MiscPlayerEffects.NoTileCollide);

        private static bool KeepTerrainResult(bool result, Player player)
            => result && !IgnoresTiles(player);

        private static bool MoveWithoutTiles(Player player)
        {
            if (!IgnoresTiles(player))
                return false;

            player.position += player.velocity;
            return true;
        }

        private static void IgnorePlayerTerrain(ILContext il)
        {
            Instruction slopeDown = FindCall(il, typeof(Player), nameof(Player.SlopeDownMovement));
            Instruction preMovement = FindCall(il, typeof(PlayerLoader), nameof(PlayerLoader.PreUpdateMovement));
            Instruction touching = FindCall(il, typeof(Player), nameof(Player.UpdateTouchingTiles));
            Instruction bounce = FindCall(il, typeof(Player), "TryBouncingBlocks");
            Instruction slope = FindCall(il, typeof(Player), nameof(Player.SlopingCollision));
            Instruction up = il.Body.Instructions.First(i => i.MatchLdsfld<Collision>(nameof(Collision.up)));
            Instruction down = il.Body.Instructions.First(i => i.MatchLdsfld<Collision>(nameof(Collision.down)));

            var beforeMove = FindShimmerSkip(il, slopeDown);
            var afterMove = FindShimmerSkip(il, slope);
            Instruction movementStart = preMovement.Next;
            Instruction touchingStart = touching.Previous;
            Instruction bounceStart = bounce.Previous.Previous;

            SkipStatement(il, beforeMove.Start, beforeMove.End.Target);
            SkipStatement(il, bounceStart, bounce.Next);
            SkipStatement(il, afterMove.Start, afterMove.End.Target);

            ILCursor cursor = new(il);
            cursor.Goto(movementStart, MoveType.Before).MoveAfterLabels();
            cursor.Emit(OpCodes.Ldarg_0);
            cursor.EmitDelegate<Func<Player, bool>>(MoveWithoutTiles);
            cursor.Emit(OpCodes.Brtrue, il.DefineLabel(touchingStart));

            FilterTerrainResult(il, up);
            FilterTerrainResult(il, down);
        }

        private static void FilterTerrainResult(ILContext il, Instruction read)
        {
            ILCursor cursor = new(il);
            cursor.Goto(read, MoveType.After);
            cursor.Emit(OpCodes.Ldarg_0);
            cursor.EmitDelegate<Func<bool, Player, bool>>(KeepTerrainResult);
        }

        private static void SkipStatement(ILContext il, Instruction start, Instruction end)
        {
            ILCursor cursor = new(il);
            cursor.Goto(start, MoveType.Before).MoveAfterLabels();
            cursor.Emit(OpCodes.Ldarg_0);
            cursor.EmitDelegate<Func<Player, bool>>(IgnoresTiles);
            cursor.Emit(OpCodes.Brtrue, il.DefineLabel(end));
        }

        private static (Instruction Start, ILLabel End) FindShimmerSkip(ILContext il, Instruction call)
        {
            ILCursor cursor = new(il);
            cursor.Goto(call, MoveType.Before);
            ILLabel end = null;
            cursor.GotoPrev(MoveType.Before,
                i => i.MatchLdarg(0),
                i => i.MatchLdfld<Player>(nameof(Player.shimmering)),
                i => i.MatchBrtrue(out end));
            return (cursor.Next, end);
        }

        private static Instruction FindCall(ILContext il, Type type, string name)
            => il.Body.Instructions.First(i => i.MatchCall(type, name));
    }
}
