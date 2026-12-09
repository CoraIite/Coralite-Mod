using Coralite.Content.Bosses.ModReinforce.Bloodiancie.Core;
using Coralite.Helpers;
using InnoVault.StateMachines;
using Terraria;
using Terraria.Graphics.Effects;

namespace Coralite.Content.Bosses.ModReinforce.Bloodiancie.States
{
    /// <summary>
    /// 出场动画：第 1 帧生成名牌弹幕并以 1.5 px/f 下沉，全程无敌；尘越撒越密；260 帧大爆炸并点亮血玉天空；
    /// 270 帧解除无敌、灌满一阶段选招表、固定首招多段爆炸。
    /// 节拍全部按 Timer 到点，两端各自推进；只有名牌弹幕与大爆炸在权威端生成，天空只在有画面的一端开。
    /// </summary>
    [VaultState((int)BloodiancieStateId.onSpawnAnim, typeof(BloodiancieContext))]
    internal sealed class BloodiancieOnSpawnAnimState : BloodiancieStateBase
    {
        public override BloodiancieStateId StateIndex => BloodiancieStateId.onSpawnAnim;

        protected override void SharedUpdate(VaultStateMachine<BloodiancieContext> machine, BloodiancieContext ctx)
        {
            // 第 1 帧起下沉（Direct 写一次），之后 Keep 保持匀速，120 帧后缓慢衰减
            if (Timer == 1)
            {
                ctx.Npc.velocity = new Vector2(0, 1.5f);
                ctx.DeclareDirect();
            }
            else if (Timer > 120)
            {
                ctx.DeclareDamp(0.998f);
            }
            else
            {
                ctx.DeclareKeep();
            }

            // 出生第 1 帧到解除帧之间无敌（旧代码首帧置位、270 帧解除）
            ctx.Invulnerable = Timer >= 1 && Timer < 270;

            if (Timer % 5 == 0)
            {
                ChargeDust(ctx, Timer / 25,
                    0.2f, 3f);
            }

            // 天空是纯表现，每个有画面的客户端各自开（旧代码在服务端也调，无意义）
            if (Timer == 260 && !Main.dedServ)
            {
                SkyManager.Instance.Activate("BloodJadeSky");
            }

            ctx.DeclareRotation(BloodiancieRotationMode.Normal);
            ctx.UpdateFollowersIdle(Timer);
        }

        protected override IVaultState<BloodiancieContext> AuthorityUpdate(VaultStateMachine<BloodiancieContext> machine, BloodiancieContext ctx)
        {
            if (Timer == 1)
            {
                ctx.Npc.NewProjectileDirectInAI_Server<Bloodiancie_OnSpawnAnim>(ctx.Npc.Center, Vector2.Zero, 0, 0);
            }

            if (Timer == 260)
            {
                SpawnBigBoom(ctx, ctx.Npc.Center, 80, 8f);
            }

            if (Timer == 270)
            {
                // 首招前先灌满一阶段的可枯竭列表（旧 AI.cs:194）
                BloodiancieHubState.RefillLists(ctx, 1);
                return BloodiancieHubState.CommitFixed(ctx, BloodiancieStateId.explosion);
            }

            return null;
        }
    }
}
