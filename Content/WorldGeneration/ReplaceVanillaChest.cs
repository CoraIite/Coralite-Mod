using Coralite.Content.Items.FairyCatcher.Accessories;
using Coralite.Content.Items.FlyingShields;
using Coralite.Content.Items.FlyingShields.Accessories;
using Coralite.Content.Items.Magike.Filters.DiffractionFilters;
using Coralite.Content.Items.Magike.Filters.ExcitedFilters;
using Coralite.Content.Items.Magike.Filters.InterferenceFilters;
using Coralite.Content.Items.Magike.Filters.PolarizedFilters;
using Coralite.Content.Items.Magike.Filters.PulseFilters;
using Coralite.Content.Items.MagikeSeries1;
using Coralite.Content.Items.MagikeSeries2;
using Coralite.Content.Items.ShadowCastle;
using Coralite.Content.Items.ThyphionSeries;
using Coralite.Content.Tiles.MagikeSeries1;
using Coralite.Content.Tiles.MagikeSeries2;
using Coralite.Helpers;
using Terraria;
using Terraria.ID;
using Terraria.IO;
using Terraria.Localization;
using Terraria.WorldBuilding;

namespace Coralite.Content.WorldGeneration;

public partial class CoraliteWorld
{
    public static LocalizedText ReplaceVanillaChestText { get; set; }

    public void ReplaceVanillaChest(GenerationProgress progress, GameConfiguration configuration)
    {
        progress.Message = ReplaceVanillaChestText.Value;// "正在将额外的战利品塞入箱子";

        bool spawnedBrithOfIce = false;//是否生成过冰雪的新生，用于放置运气太差导致的一个都没生成的情况

        foreach (var chest in Main.chest)
        {
            if (chest == null)
                continue;

            Tile tile = Framing.GetTileSafely(chest.x, chest.y);
            switch (tile.TileType)
            {
                case TileID.Containers:
                    switch (tile.TileFrameX)
                    {
                        default:
                        case 0://木箱子
                            {
                                //判断不是地牢里的木箱子
                                if (!Main.wallDungeon[tile.WallType])
                                {
                                    //if (WorldGen.genRand.NextBool(10, 100))
                                    //    foreach (var item in chest.item)
                                    //        if (item.IsAir)
                                    //        {
                                    //            item.SetDefaults(ModContent.ItemType<MaintenanceFluid>());
                                    //            break;
                                    //        }
                                    if (WorldGen.genRand.NextBool(15, 100))
                                        chest.RandAddItem<FlyingShieldVarnish>();
                                    if (WorldGen.genRand.NextBool(15, 100))
                                        chest.RandAddItem<HeavyWedges>();
                                }
                            }
                            break;
                        case 1 * 18 * 2://金箱子
                            {
                                if (chest.y > Main.rockLayer)  //必须要是地下金箱子才行
                                {
                                    if (WorldGen.genRand.NextBool(25, 100))
                                        chest.RandAddItem<Items.RedJades.HiddenRed>();
                                    if (WorldGen.genRand.NextBool(10, 100))
                                        chest.RandAddItem<FlyingShieldMaintenanceGuide>();
                                    if (WorldGen.genRand.NextBool(10, 100))
                                        chest.RandAddItem<FlyingShieldBattleGuide>();
                                }
                            }
                            break;
                        case 2 * 18 * 2://上锁的金箱子
                            {
                                if (Main.wallDungeon[tile.WallType])//必须是地牢上锁金箱子
                                {
                                    switch (chest.item[0].type)//根据第一个物品类型添加额外影子版本
                                    {
                                        default:
                                            break;
                                        case ItemID.Muramasa://村正添加影煌
                                            chest.RandAddItem<Shadura>();
                                            chest.RandAddItem<CelebratingMoment>();//画作
                                            break;
                                        case ItemID.BlueMoon://蓝月添加中子球
                                            chest.RandAddItem<Neutrino>();
                                            chest.RandAddItem<FinalTrial>();//画作
                                            break;
                                        case ItemID.CobaltShield://钴盾添加影面
                                            chest.RandAddItem<ShadowMask>();
                                            break;
                                        case ItemID.AquaScepter://海蓝权杖添加水银权杖
                                            chest.RandAddItem<MercuryScepter>();
                                            break;
                                        case ItemID.Handgun://手枪添加剑影鱼
                                            chest.RandAddItem<ShadowSwordfish>();
                                            break;
                                        case ItemID.MagicMissile://魔法导弹添加壳层跃迁
                                            chest.RandAddItem<ShellTransition>();
                                            break;
                                        case ItemID.Valor://英勇球添加双子球
                                            chest.RandAddItem<TwinsYoyo>();
                                            break;
                                    }
                                }
                            }
                            break;
                        case 8 * 18 * 2://红木箱
                        case 10 * 18 * 2://常春藤箱
                            {
                                if (chest.y > Main.worldSurface)  //必须要是地下箱子才行
                                {
                                    if (WorldGen.genRand.NextBool(10, 100))//放置丛林龟壳
                                        chest.RandAddItem<JungleTurtleShell>();
                                }
                            }
                            break;
                        case 11 * 18 * 2:  //冰冻箱
                            {
                                if (!spawnedBrithOfIce)
                                {
                                    chest.RandAddItem<Items.Icicle.ANewBirthOfIce>();
                                    spawnedBrithOfIce = true;
                                    break;
                                }

                                if (Main.rand.NextBool(25, 100))
                                    chest.RandAddItem<Items.Icicle.ANewBirthOfIce>();
                            }
                            break;
                        case 12 * 18 * 2:  //生命木箱
                            {
                                if (WorldGen.genRand.NextBool(5, 7))//放置生命大叶子
                                    chest.RandAddItem<LeafShield>();
                            }
                            break;
                        case 17 * 18 * 2://水中箱
                            {
                                if (WorldGen.genRand.NextBool(5, 7))//放置能量饮料
                                    chest.RandAddItem<EnergyDrink>();
                            }
                            break;
                    }
                    break;
                case TileID.Containers2:
                    switch (tile.TileFrameX)
                    {
                        default:
                            break;
                        case 10 * 18 * 2://沙漠
                            if (WorldGen.genRand.NextBool(20, 100))
                                chest.RandAddItem<TremblingBow>();

                            break;
                    }
                    break;
                default:
                    if (tile.TileType == ModContent.TileType<BasaltChestTile>())
                    {
                        if (WorldGen.genRand.NextBool(3))
                            chest.RandAddItem<WarpMirror>();

                        for (int i = 0; i < 2; i++)//添加偏振滤镜
                            chest.RandAddItem<MagicCrystalPolarizedFilter>(WorldGen.genRand.Next(1, 2));

                        if (WorldGen.genRand.NextBool(3))//添加其他滤镜
                            chest.RandAddItem<MagicCrystalDiffractionFilter>();
                        if (WorldGen.genRand.NextBool(3))//添加其他滤镜
                            chest.RandAddItem<MagicCrystalExcitedFilter>();
                        if (WorldGen.genRand.NextBool(3))//添加其他滤镜
                            chest.RandAddItem<MagicCrystalInterferenceFilter>();
                        if (WorldGen.genRand.NextBool(3))//添加其他滤镜
                            chest.RandAddItem<MagicCrystalPulseFilter>();
                    }
                    else if (tile.TileType == ModContent.TileType<SkarnChestTile>())
                    {
                        for (int i = 0; i < 3; i++)//放隐身药水
                            chest.RandAddItem(ItemID.InvisibilityPotion, WorldGen.genRand.Next(1, 5));

                        //放偏振滤镜
                        chest.RandAddItem<CrystallineMagikePolarizedFilter>(WorldGen.genRand.Next(1, 2));
                        //放染料
                        if (WorldGen.genRand.NextBool(3))
                            chest.RandAddItem<LuminDye>();
                    }
                    break;
            }

            //考虑到有些地图的 空岛箱子会被替换，所以单独特判
            if (chest.Contains(ItemID.Starfury))
                chest.RandAddItem<MeteorFireball>();

            if (chest.Contains(ItemID.ShinyRedBalloon))
                chest.RandAddItem<SpaceFloatingBall>();
        }
    }
}
