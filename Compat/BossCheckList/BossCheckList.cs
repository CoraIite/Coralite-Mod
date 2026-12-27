using Coralite.Content.Items.BossSummons;
using Coralite.Core.Systems.BossSystems;
using Coralite.Core.Systems.MagikeSystem;
using System.Collections.Generic;
using Terraria.Localization;
using static Terraria.ModLoader.ModContent;

namespace Coralite.Compat.BossCheckList
{
    public static class BossCheckListCalls
    {
        public static void CallBossCheckList()
        {
#pragma warning disable CS8974 // 将方法组转换为非委托类型

            if (ModLoader.TryGetMod("BossCheckList", out Mod bcl))
            {
                //赤玉灵
                AddRediancie(bcl);

                //冰龙宝宝
                AddBabyIceDragon(bcl);

                //史莱姆皇帝
                AddSlimeEmperor(bcl);

                //水银灯
                AddShadowBall(bcl);

                //赤血玉灵
                AddBloodiancie(bcl);

                //荒雷龙
                AddThunderveinDragon(bcl);

                //兹雷龙
                AddZacurrentDragon(bcl);

                //梦魇之花
                AddNightmarePlantera(bcl);
            }
        }

        public static void AddRediancie(Mod bcl)
        {
            List<int> RediancieCollection = new()
                {
                    //ItemType<Content.Items.RedJades.RedJade>(),
                    //ItemType<Content.Items.RedJades.RediancieBossBag>(),
                    ItemType<Content.Items.RedJades.RedJadePendant>(),
                    ItemType<Content.Items.RedJades.RediancieTrophy>(),
                    ItemType<Content.Items.RedJades.RediancieRelic>(),
                    ItemType<Content.Items.RedJades.RedianciePet>(),
                };

            string RediancieInfo = "一块奇异的巨石，通过不稳定的红色能量来驱动自身。";
            bcl.Call(
                "LogBoss",
                Coralite.Instance,
                "赤玉灵",
                0.9f,
                () => GetInstance<DownedRediancie>().Value,
                NPCType<Content.Bosses.Rediancie.Rediancie>(),
                new Dictionary<string, object>()
                {
                    ["spawnInfo"] = Language.GetOrRegister($"Mods.Coralite.Compat.BossChecklist.Rediancie.SpawnInfo", () => RediancieInfo),
                    ["despawnMessage"] = Language.GetOrRegister($"Mods.Coralite.Compat.BossChecklist.Rediancie.Despawn", () => "赤玉灵回归了地底"),
                    ["spawnItems"] = ItemType<RedBerry>(),
                    ["customPortrait"] = RedianciePortrait.DrawPortrait,
                    ["collectibles"] = RediancieCollection
                });
        }

        public static void AddBabyIceDragon(Mod bcl)
        {
            List<int> BabyIceDragonCollection = new()
                {
                    ItemType<Content.Items.Icicle.IcicleCrystal>(),
                    ItemType<Content.Items.Icicle.IcicleBreath>(),
                    ItemType<Content.Items.Icicle.IcicleScale>(),
                    //ItemType<Content.Items.Icicle.BabyIceDragonBossBag>(),
                    ItemType<Content.Items.Icicle.IcicleCoccyx>(),
                    ItemType<Content.Items.Icicle.BabyIceDragonTrophy>(),
                    ItemType<Content.Items.Icicle.BabyIceDragonRelic>(),
                    ItemType<Content.Items.Icicle.IcicleSoulStone>(),
                };

            string BabyIceDragonInfo = "刚刚破壳而出的小冰龙，还不能完全掌握冰魔法的力量";
            bcl.Call(
                "LogBoss",
                Coralite.Instance,
                "冰龙宝宝",
                3.1f,
                () => GetInstance<DownedBabyIceDragon>().Value,
                NPCType<Content.Bosses.BabyIceDragon.BabyIceDragon>(),
                new Dictionary<string, object>()
                {
                    ["spawnInfo"] = Language.GetOrRegister($"Mods.Coralite.Compat.BossChecklist.BabyIceDragon.SpawnInfo", () => BabyIceDragonInfo),
                    ["despawnMessage"] = Language.GetOrRegister($"Mods.Coralite.Compat.BossChecklist.BabyIceDragon.Despawn", () => "冰龙宝宝逃走了"),
                    ["spawnItems"] = ItemType<IcicleHeart>(),
                    ["customPortrait"] = BabyIceDragonPortrait.DrawPortrait,
                    ["collectibles"] = BabyIceDragonCollection
                });
        }

        public static void AddSlimeEmperor(Mod bcl)
        {
            List<int> SlimeEmperorCollection = new()
                {
                    //ItemType<Content.Items.Icicle.IcicleCrystal>(),
                    //ItemType<Content.Items.Gels.SlimeEmperorSoulBox>(),
                    ItemType<Content.Items.Gels.EmperorSabre>(),
                    ItemType<Content.Items.Gels.SlimeEruption>(),
                    ItemType<Content.Items.Gels.GelWhip>(),
                    ItemType<Content.Items.Gels.RoyalClassics>(),
                    ItemType<Content.Items.Gels.SlimeSceptre>(),
                    ItemType<Content.Items.Gels.GelThrone>(),
                    //ItemType<Content.Items.Gels.RoyalGelCannon>(),
                    //ItemType<Content.Items.Icicle.RedianciePet>(),
                };

            string SlimeEmperorInfo = "一位伟大的凝胶领袖，在史莱姆中有着极高的地位，在记载中每100只史莱姆王中才会诞生一位皇帝，或许可以叫它“至高帝·史莱姆王”。";
            bcl.Call(
                "LogBoss",
                Coralite.Instance,
                "史莱姆皇帝",
                3.2f,
                () => GetInstance<DownedSlimeEmperor>().Value,
                NPCType<Content.Bosses.VanillaReinforce.SlimeEmperor.SlimeEmperor>(),
                new Dictionary<string, object>()
                {
                    ["spawnInfo"] = Language.GetOrRegister($"Mods.Coralite.Compat.BossChecklist.SlimeEmperor.SpawnInfo", () => SlimeEmperorInfo),
                    ["despawnMessage"] = Language.GetOrRegister($"Mods.Coralite.Compat.BossChecklist.SlimeEmperor.Despawn", () => "史莱姆皇帝回归了它的王国"),
                    ["spawnItems"] = ItemType<GelInvitation>(),
                    ["customPortrait"] = SlimeEmperorPortrait.DrawPortrait,
                    ["collectibles"] = SlimeEmperorCollection,
                    ["availability"] = () => GetInstance<LearnedMagikeBase>().Value
                });

        }

        public static void AddShadowBall(Mod bcl)
        {
            List<int> ShadowBallCollection = new()
                {
                    ItemType<Content.Items.Shadow.MercuryHardware>(),
                    ItemType<Content.Items.Shadow.ShadowLiquid>(),
                    ItemType<Content.Items.Shadow.AnimaMundi>(),
                    ItemType<Content.Items.Shadow.ShadowBallTrophy>(),
                    ItemType<Content.Items.Shadow.ShadowBallRelic>(),
                };

            string ShadowBallInfo = "在影之城的高耸城墙上游荡的守卫，同时轮换着在影之城的天空中划过用来提供照明。";
            bcl.Call(
                "LogBoss",
                Coralite.Instance,
                "水银灯",
                4.99f,
                () => GetInstance<DownedShadowBall>().Value,
                NPCType<Content.Bosses.ShadowBalls.ShadowBall>(),
                new Dictionary<string, object>()
                {
                    ["spawnInfo"] = Language.GetOrRegister($"Mods.Coralite.Compat.BossChecklist.ShadowBall.SpawnInfo", () => ShadowBallInfo),
                    ["despawnMessage"] = Language.GetOrRegister($"Mods.Coralite.Compat.BossChecklist.ShadowBall.Despawn", () => "水银灯回到了裂隙之中"),
                    ["spawnItems"] = ItemType<MercuryWick>(),
                    ["customPortrait"] = ShadowBallPortrait.DrawPortrait,
                    ["collectibles"] = ShadowBallCollection,
                });
        }

        public static void AddBloodiancie(Mod bcl)
        {
            List<int> BloodiancieCollection = new()
            {
                //ItemType<Content.Items.RedJades.BloodiancieBossBag>(),
                //ItemType<Content.Items.Gels.EmperorSabre>(),
                //ItemType<Content.Items.Gels.SlimeEruption>(),
                //ItemType<Content.Items.Gels.GelWhip>(),
                //ItemType<Content.Items.Gels.RoyalClassics>(),
                //ItemType<Content.Items.Gels.SlimeSceptre>(),
                //ItemType<Content.Items.Gels.GelThrone>(),
                //ItemType<Content.Items.Gels.RoyalGelCannon>(),
                //ItemType<Content.Items.Icicle.RedianciePet>(),
            };

            string BloodiancieInfo = "吸收血月能量后能产生更大范围爆炸的赤玉灵，或者也可以叫它“血咒精·赤玉灵”。";
            bcl.Call(
                "LogBoss",
                Coralite.Instance,
                "赤血玉灵",
                8.2f,
                () => GetInstance<DownedBloodiancie>().Value,
                NPCType<Content.Bosses.ModReinforce.Bloodiancie.Bloodiancie>(),
                new Dictionary<string, object>()
                {
                    ["spawnInfo"] = Language.GetOrRegister($"Mods.Coralite.Compat.BossChecklist.Bloodiancie.SpawnInfo", () => BloodiancieInfo),
                    ["despawnMessage"] = Language.GetOrRegister($"Mods.Coralite.Compat.BossChecklist.Bloodiancie.Despawn", () => "赤血玉灵回归了地底"),
                    ["spawnItems"] = ItemType<BloodJadeCore>(),
                    ["customPortrait"] = BloodianciePortrait.DrawPortrait,
                    ["collectibles"] = BloodiancieCollection,
                    ["availability"] = () => GetInstance<LearnedMagikeAdvanced>().Value
                });
        }

        public static void AddThunderveinDragon(Mod bcl)
        {
            List<int> ThunderveinDragonCollection = new()
                {
                    ItemType<Content.Items.Thunder.ZapCrystal>(),
                    ItemType<Content.Items.Thunder.ThunderveinDragonBossBag>(),
                    ItemType<Content.Items.Thunder.ElectrificationWing>(),
                    ItemType<Content.Items.Thunder.InsulationCortex>(),
                    ItemType<Content.Items.Thunder.ThunderveinSoulStone>(),
                    ItemType<Content.Items.Thunder.ThunderveinDragonMask>(),
                    ItemType<Content.Items.Thunder.ThunderveinDragonTrophy>(),
                    ItemType<Content.Items.Thunder.ThunderveinDragonRelic>(),
                };

            string ThunderveinDragonInfo = "掌控雷电魔法的双足飞龙种，体内储存着十分庞大的电能。";
            bcl.Call(
                "LogBoss",
                Coralite.Instance,
                "荒雷龙",
                11.1f,
                () => GetInstance<DownedThunderveinDragon>().Value,
                NPCType<Content.Bosses.ThunderveinDragon.ThunderveinDragon>(),
                new Dictionary<string, object>()
                {
                    ["spawnInfo"] = Language.GetOrRegister($"Mods.Coralite.Compat.BossChecklist.ThunderveinDragon.SpawnInfo", () => ThunderveinDragonInfo),
                    ["despawnMessage"] = Language.GetOrRegister($"Mods.Coralite.Compat.BossChecklist.ThunderveinDragon.Despawn", () => "荒雷龙如闪电般离去"),
                    ["spawnItems"] = ItemType<Content.Items.Thunder.LightningRods>(),
                    ["customPortrait"] = ThunderveinDragonPortrait.DrawPortrait,
                    ["collectibles"] = ThunderveinDragonCollection
                });
        }

        public static void AddZacurrentDragon(Mod bcl)
        {
            List<int> ThunderveinDragonCollection = new()
                {
                    //ItemType<Content.Items.Thunder.ZapCrystal>(),
                    //ItemType<Content.Items.Thunder.ThunderveinDragonBossBag>(),
                    //ItemType<Content.Items.Thunder.ElectrificationWing>(),
                    //ItemType<Content.Items.Thunder.InsulationCortex>(),
                    //ItemType<Content.Items.Thunder.ThunderveinSoulStone>(),
                    //ItemType<Content.Items.Thunder.ThunderveinDragonMask>(),
                    //ItemType<Content.Items.Thunder.ThunderveinDragonTrophy>(),
                    ItemType<Content.Items.Thunder.ZacurrentRelic>(),
                };

            string ThunderveinDragonInfo = "长期生活在高能雷云中，能够掌控过载状态的的荒雷龙，或许可以叫它“紫伏闪·荒雷龙”。";
            bcl.Call(
                "LogBoss",
                Coralite.Instance,
                "兹雷龙",
                15.1f,
                () => GetInstance<DownedZacurrentDragon>().Value,
                NPCType<Content.Bosses.ModReinforce.PurpleVolt.ZacurrentDragon>(),
                new Dictionary<string, object>()
                {
                    ["spawnInfo"] = Language.GetOrRegister($"Mods.Coralite.Compat.BossChecklist.ZacurrentDragon.SpawnInfo", () => ThunderveinDragonInfo),
                    ["despawnMessage"] = Language.GetOrRegister($"Mods.Coralite.Compat.BossChecklist.ZacurrentDragon.Despawn", () => "兹雷龙如闪电般离去"),
                    ["spawnItems"] = ItemType<Content.Items.Thunder.ZacurrentRod>(),
                    ["customPortrait"] = ZacurrentDragonPortrait.DrawPortrait,
                    ["collectibles"] = ThunderveinDragonCollection,
                    ["availability"] = () => GetInstance<LearnedMagikeAdvanced>().Value
                });
        }

        public static void AddNightmarePlantera(Mod bcl)
        {
            List<int> NightmarePlanteraCollection = new()
                {
                    ItemType<Content.Items.Nightmare.GriefSeed>(),
                    ItemType<Content.Items.Nightmare.NightmareBed>(),
                    ItemType<Content.Items.Nightmare.NightmareHeart>(),

                    ItemType<Content.Items.Nightmare.LostSevensideHook>(),
                    ItemType<Content.Items.Nightmare.DreamShears>(),
                    ItemType<Content.Items.Nightmare.EuphorbiaMilii>(),
                    ItemType<Content.Items.Nightmare.TwistSpiranthes>(),

                    ItemType<Content.Items.Nightmare.Lycoris>(),
                    ItemType<Content.Items.Nightmare.BoneRing>(),
                    ItemType<Content.Items.Nightmare.QueensWreath>(),

                    ItemType<Content.Items.Nightmare.DevilsClaw>(),
                    ItemType<Content.Items.Nightmare.Lullaby>(),
                    ItemType<Content.Items.Nightmare.BarrenThornsStaff>(),

                    ItemType<Content.Items.Nightmare.PurpleToeStaff>(),
                    ItemType<Content.Items.Nightmare.Dreamcatcher>(),
                    ItemType<Content.Items.Nightmare.Eden>(),

                    //ItemType<Content.Items.Icicle.RedianciePet>(),
                };

            string NightmarePlanteraInfo = "噩梦占据了曾经被击败的世纪之花的躯体，变成了强大的梦魇之神，或者也可以叫她“梦界主·世纪之花”。";
            bcl.Call(
                "LogBoss",
                Coralite.Instance,
                "梦魇之花",
                18.1f,//18是月总
                () => GetInstance<DownedNightmarePlantera>().Value,
                NPCType<Content.Bosses.VanillaReinforce.NightmarePlantera.NightmarePlantera>(),
                new Dictionary<string, object>()
                {
                    ["spawnInfo"] = Language.GetOrRegister($"Mods.Coralite.Compat.BossChecklist.NightmarePlantera.SpawnInfo", () => NightmarePlanteraInfo),
                    ["despawnMessage"] = Language.GetOrRegister($"Mods.Coralite.Compat.BossChecklist.NightmarePlantera.Despawn", () => "梦境消散了"),
                    ["spawnItems"] = ItemType<NightmareHarp>(),
                    ["collectibles"] = NightmarePlanteraCollection,
                    ["availability"] = () => GetInstance<LearnedMagikeAdvanced>().Value
                });
        }

#pragma warning restore CS8974 // 将方法组转换为非委托类型
    }
}
