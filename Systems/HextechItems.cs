using System;
using System.Collections.Generic;
using UnityEngine;

namespace DeepSpaceHextech
{
    public sealed class RelicBonusSummary
    {
        public float PowerCostReduction;
        public int ScavLuckBonus;
        public int DailyAllowance;
        public int BargainBonus;
        public float CrimeReduction;
        public float OverclockDoubleBonus;
    }

    /// <summary>
    /// 11 件海克斯专属像素物品（5 种功能消耗品 + 6 件展示光环稀世藏品），
    /// 通过官方 ModHook.OnModItemDirectoryInit 与 SetSpriteAndShapeFromMod 注册，零敏感权限、卸载不炸档。
    /// </summary>
    internal static class HextechItems
    {
        public const string RerollCoin = "hextech_reroll_coin";
        public const string ReforgeChip = "hextech_reforge_chip";
        public const string PardonPass = "hextech_pardon_pass";
        public const string StatAnvil = "hextech_stat_anvil";
        public const string PrismCube = "hextech_prism_cube";

        public const string CoreCrystal = "hextech_core_crystal";
        public const string StarCompass = "hextech_star_compass";
        public const string StationDeed = "hextech_station_deed";
        public const string AbacusChip = "hextech_abacus_chip";
        public const string BlackLedger = "hextech_black_ledger";
        public const string PrecisionGear = "hextech_precision_gear";

        public static readonly string[] AllRelics =
        {
            CoreCrystal, StarCompass, StationDeed, AbacusChip, BlackLedger, PrecisionGear
        };

        private static bool hooked;

        public static void RegisterHooks()
        {
            if (hooked) return;
            hooked = true;
            ModHook.OnModItemDirectoryInit += OnInitDirectory;
        }

        public static void UnregisterHooks()
        {
            if (!hooked) return;
            hooked = false;
            ModHook.OnModItemDirectoryInit -= OnInitDirectory;
        }

        private static void OnInitDirectory(ModItemDirectory dir)
        {
            try
            {
                if (dir == null) return;
                // 5 种功能消耗品
                RegisterOne(dir, RerollCoin, "海克斯刷新币", "Hextech Reroll Coin", 65,
                    "留在仓库即可自动抵扣一次海克斯付费刷新，也可高价出售。",
                    "Auto-consumed to waive a paid Hextech reroll, or sell for cash.");
                RegisterOne(dir, ReforgeChip, "时空重铸芯片", "Chrono Reforge Chip", 180,
                    "在 F8 面板使用，可免费重铸 1 张已选海克斯符文。",
                    "Use in the F8 panel to reforge 1 owned Hextech augment for free.");
                RegisterOne(dir, PardonPass, "黑市豁免令", "Black Market Pardon Pass", 220,
                    "在 F8 面板使用，立即清除 50% 当前犯罪证据并缓解治安搜查压力。",
                    "Use in the F8 panel to erase 50% of current crime evidence.");
                RegisterOne(dir, StatAnvil, "海克斯属性锻造器", "Hextech Stat Anvil", 150,
                    "在 F8 面板使用，为店铺永久随机叠加一条海克斯小属性（最多叠 10 次）。",
                    "Use in the F8 panel to permanently forge a random shop stat buff (max 10).");
                RegisterOne(dir, PrismCube, "棱彩盲盒魔方", "Prismatic Mystery Cube", 260,
                    "潘多拉大爆稀有掉落！在 F8 面板开启，随机爆出巨额现金或稀世藏品。",
                    "Rare Pandora drop! Open in the F8 panel for cash or a rare Hextech relic.");

                // 6 件稀世藏品（持有/展示生效轻量被动光环，亦可高价出售）
                RegisterOne(dir, CoreCrystal, "海克斯核心晶体", "Hextech Core Crystal", 450,
                    "【稀世藏品】留在店中时，每日水电维护费额外 -5%（亦可直接出售）。",
                    "[Relic] While kept in shop, daily power/upkeep cost -5%.");
                RegisterOne(dir, StarCompass, "星际走私者罗盘", "Smuggler's Star Compass", 380,
                    "【稀世藏品】留在店中时，每日拾荒运势额外 +3%（亦可直接出售）。",
                    "[Relic] While kept in shop, daily scavenging luck +3%.");
                RegisterOne(dir, StationDeed, "初代空间站金契", "First Station Gold Deed", 600,
                    "【稀世藏品】留在店中时，每日结算额外发放 +25¢ 荣誉津贴（亦可直接出售）。",
                    "[Relic] While kept in shop, grants +25¢ daily allowance.");
                RegisterOne(dir, AbacusChip, "黄金算盘芯片", "Golden Abacus Chip", 320,
                    "【稀世藏品】留在店中时，砍价成功率额外 +5%（亦可直接出售）。",
                    "[Relic] While kept in shop, bargain success chance +5%.");
                RegisterOne(dir, BlackLedger, "黑市加密账本", "Encrypted Black Ledger", 420,
                    "【稀世藏品】留在店中时，犯罪证据积累额外 -12%（亦可直接出售）。",
                    "[Relic] While kept in shop, crime evidence gain -12%.");
                RegisterOne(dir, PrecisionGear, "机械师精密齿轮", "Master Precision Gear", 350,
                    "【稀世藏品】留在店中时，机器双倍产出概率额外 +5%（亦可直接出售）。",
                    "[Relic] While kept in shop, machine double-output chance +5%.");

                HextechLog.Info("Registered 11 custom Hextech items via ModItemDirectory.");
            }
            catch (Exception ex)
            {
                HextechLog.Error("Failed registering custom Hextech items.", ex);
            }
        }

        private static void RegisterOne(ModItemDirectory dir, string id, string zhName, string enName, long value, string zhDesc, string enDesc)
        {
            dir.factoryDictionary[id] = delegate
            {
                GameItem item = ItemDirectory.CreateEmptyItem(id)
                    .SetSpriteAndShapeFromMod(DeepSpaceHextechMod.ModId, id);
                item.name = HextechLoc.T(zhName, enName);
                item.shortDescription = HextechLoc.T(zhDesc, enDesc);
                item.SetValue(value);
                ModHelper.SetSource(item, DeepSpaceHextechMod.ModId, "Hextech Augments");
                return item;
            };
        }

        /// <summary>
        /// v2.1.1 多级安全投递（永不丢件）：
        /// 外出拾荒时优先放入外出背包；在店里依次放入主仓库 -> 后柜台 -> 前柜台；
        /// 若全部满格或场景未就绪，自动存入 F8「待领空投箱」并清晰提示，绝不销毁丢失！
        /// </summary>
        public static GameItem SpawnToShop(string id)
        {
            return SpawnToShop(id, true);
        }

        public static GameItem SpawnToShop(string id, bool queueIfFull)
        {
            try
            {
                if (!PlayerStore.HasInstance || string.IsNullOrEmpty(id)) return null;
                GameItem item = DirectoryMaster.Item(id);
                if (item == null) return null;

                if (TryDeliverExistingItem(item, out string whereZh, out string whereEn))
                {
                    HextechWeeklyContracts.OnAirdropDelivered();
                    if (HextechUI.Instance != null)
                        HextechUI.Instance.ShowToast(
                            HextechLoc.T($"空投送达：{item.GetDisplayName(true)}", $"Delivered: {item.GetDisplayName(true)}"),
                            HextechLoc.T($"已自动放入您的「{whereZh}」", $"Placed into your {whereEn}"),
                            new Color(0.32f, 0.88f, 0.72f));
                    return item;
                }

                // 没地方放：绝不静默销毁！写入 F8 待领空投箱
                string itemName = item.GetDisplayName(true);
                item.Destroy();
                if (queueIfFull && HextechState.Current != null)
                {
                    HextechState.Current.PendingDeliveryIds.Add(id);
                    HextechState.Current.Save();
                    if (HextechUI.Instance != null)
                        HextechUI.Instance.ShowToast(
                            HextechLoc.T("仓库已满 · 已存入待领空投箱", "Inventory Full · Stored in Airdrop Box"),
                            HextechLoc.T($"「{itemName}」已安全暂存，清理空位后按 F8 点击顶部「领取空投」即可领取！",
                                $"{itemName} saved safely! Open F8 to claim when you have space."),
                            new Color(0.95f, 0.78f, 0.35f));
                }
                return null;
            }
            catch (Exception ex)
            {
                HextechLog.Error("SpawnToShop failed for " + id, ex);
                return null;
            }
        }

        public static bool TryDeliverExistingItem(GameItem item, out string whereZh, out string whereEn)
        {
            whereZh = string.Empty;
            whereEn = string.Empty;
            if (item == null || EmporiumEntry.Instance == null) return false;

            GeneralHelper.SetItemOwned(item, true);
            bool isOutside = MapUIManager.Instance != null && MapUIManager.Instance.isOutside;
            if (isOutside)
            {
                if (TryPlaceIn(EmporiumEntry.Instance.afterhourInventory, item))
                {
                    whereZh = "外出背包"; whereEn = "Scavenge Bag"; return true;
                }
            }
            else
            {
                if (TryPlaceIn(EmporiumEntry.Instance.invElement, item))
                {
                    whereZh = "主仓库"; whereEn = "Main Storage"; return true;
                }
                if (TryPlaceIn(EmporiumEntry.Instance.backInvinvElement, item))
                {
                    whereZh = "后柜台"; whereEn = "Back Counter"; return true;
                }
                if (TryPlaceIn(EmporiumEntry.Instance.frontInvinvElement, item))
                {
                    whereZh = "前柜台"; whereEn = "Front Counter"; return true;
                }
            }
            return false;
        }

        private static bool TryPlaceIn(GameGridInventory inv, GameItem item)
        {
            if (inv == null || item == null) return false;
            try
            {
                if (inv.TryFindOneValidInventorySlot(item) == null) return false;
                if (GraphUtils.TryAcceptAll(inv, item) > 0) return true;
            }
            catch { }
            return false;
        }

        /// <summary>
        /// 逐件安全领取待领空投箱物品（支持部分成功：放成功一件才移除一件，绝不重复领取也不丢失）。
        /// </summary>
        public static int ClaimPendingDeliveries(bool silentIfNone = false)
        {
            HextechState state = HextechState.Current;
            if (state == null || state.PendingDeliveryIds == null || state.PendingDeliveryIds.Count == 0) return 0;

            int claimed = 0;
            string lastWhereZh = "主仓库";
            string lastWhereEn = "Main Storage";
            for (int i = 0; i < state.PendingDeliveryIds.Count; )
            {
                string id = state.PendingDeliveryIds[i];
                GameItem item = DirectoryMaster.Item(id);
                if (item == null)
                {
                    state.PendingDeliveryIds.RemoveAt(i);
                    continue;
                }
                if (TryDeliverExistingItem(item, out string wZh, out string wEn))
                {
                    state.PendingDeliveryIds.RemoveAt(i);
                    claimed++;
                    lastWhereZh = wZh;
                    lastWhereEn = wEn;
                }
                else
                {
                    item.Destroy();
                    i++;
                }
            }

            if (claimed > 0)
            {
                state.Save();
                HextechAudio.Play(HextechSfx.PandoraGain);
                if (HextechUI.Instance != null)
                {
                    int left = state.PendingDeliveryIds.Count;
                    string extraZh = left > 0 ? $"（仓库已满，还剩 {left} 件待领）" : "（空投箱已全部领完）";
                    string extraEn = left > 0 ? $" ({left} still pending)" : " (All claimed)";
                    HextechUI.Instance.ShowToast(
                        HextechLoc.T($"已领取 {claimed} 件空投物品", $"Claimed {claimed} Airdrop Item(s)"),
                        HextechLoc.T($"已放入「{lastWhereZh}」{extraZh}", $"Placed in {lastWhereEn}{extraEn}"),
                        new Color(0.32f, 0.88f, 0.72f));
                }
            }
            else if (!silentIfNone && HextechUI.Instance != null)
            {
                HextechUI.Instance.ShowToast(
                    HextechLoc.T("空间不足，无法领取", "Not Enough Space"),
                    HextechLoc.T("请先在仓库或背包中腾出空位后再点击领取。", "Please free up inventory space and try again."),
                    new Color(0.95f, 0.45f, 0.35f));
            }
            return claimed;
        }

        public static GameItem SpawnRandomRelicToShop()
        {
            string pick = AllRelics[UnityEngine.Random.Range(0, AllRelics.Length)];
            return SpawnToShop(pick);
        }

        public static GameItem FindOwnedItem(string id)
        {
            try
            {
                if (!PlayerStore.HasInstance) return null;
                List<GameItem> all = PlayerStore.Instance.FindAllItem();
                if (all == null) return null;
                for (int i = 0; i < all.Count; i++)
                {
                    if (all[i] != null && all[i].identifier == id) return all[i];
                }
            }
            catch { }
            return null;
        }

        public static int CountOwnedItem(string id)
        {
            int count = 0;
            try
            {
                if (!PlayerStore.HasInstance) return 0;
                List<GameItem> all = PlayerStore.Instance.FindAllItem();
                if (all == null) return 0;
                for (int i = 0; i < all.Count; i++)
                    if (all[i] != null && all[i].identifier == id) count++;
            }
            catch { }
            return count;
        }

        public static bool ConsumeOwnedItem(string id)
        {
            try
            {
                GameItem item = FindOwnedItem(id);
                if (item == null) return false;
                item.Destroy();
                return true;
            }
            catch (Exception ex)
            {
                HextechLog.Error("ConsumeOwnedItem failed for " + id, ex);
                return false;
            }
        }

        /// <summary>
        /// 汇总当前店中持有的海克斯稀世藏品光环（同类不叠加，防膨胀）。
        /// </summary>
        public static RelicBonusSummary GetActiveRelicBonuses()
        {
            RelicBonusSummary s = new RelicBonusSummary();
            try
            {
                if (!PlayerStore.HasInstance) return s;
                List<GameItem> all = PlayerStore.Instance.FindAllItem();
                if (all == null) return s;
                HashSet<string> seen = new HashSet<string>();
                for (int i = 0; i < all.Count; i++)
                {
                    GameItem it = all[i];
                    if (it == null || string.IsNullOrEmpty(it.identifier)) continue;
                    if (!seen.Add(it.identifier)) continue;
                    switch (it.identifier)
                    {
                        case CoreCrystal: s.PowerCostReduction += 0.05f; break;
                        case StarCompass: s.ScavLuckBonus += 3; break;
                        case StationDeed: s.DailyAllowance += 25; break;
                        case AbacusChip: s.BargainBonus += 5; break;
                        case BlackLedger: s.CrimeReduction += 0.12f; break;
                        case PrecisionGear: s.OverclockDoubleBonus += 0.05f; break;
                    }
                }
            }
            catch { }
            return s;
        }
    }
}
