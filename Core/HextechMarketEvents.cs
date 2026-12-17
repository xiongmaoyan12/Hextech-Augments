using System;
using System.Collections.Generic;
using UnityEngine;

namespace DeepSpaceHextech
{
    public sealed class CraftRecipe
    {
        public readonly string Id;
        public readonly string NameZh;
        public readonly string NameEn;
        public readonly string InputItemA;
        public readonly string InputItemB;
        public readonly int CashCost;
        public readonly string OutputType; // "item" or "emblem"
        public readonly string OutputId;   // itemId or categoryKey
        public readonly string DescZh;
        public readonly string DescEn;

        public CraftRecipe(string id, string nameZh, string nameEn, string a, string b, int cost, string outType, string outId, string descZh, string descEn)
        {
            Id = id; NameZh = nameZh; NameEn = nameEn; InputItemA = a; InputItemB = b;
            CashCost = cost; OutputType = outType; OutputId = outId; DescZh = descZh; DescEn = descEn;
        }
    }

    /// <summary>
    /// v2.0.0 周期性空间站海克斯市场事件（行商 + 3日行情异动二合一）与 F8 固定配方一键合成。
    /// </summary>
    internal static class HextechMarketEvents
    {
        public const string StockPrismaticUpgrade = "stock_prismatic_upgrade";
        public const string StockRandomEmblem = "stock_random_emblem";

        public static readonly CraftRecipe[] Recipes =
        {
            new CraftRecipe("rec_reforge", "合成：时空重铸芯片", "Craft: Chrono Reforge Chip",
                HextechItems.RerollCoin, HextechItems.RerollCoin, 80, "item", HextechItems.ReforgeChip,
                "消耗 2 枚刷新币 + 80¢ → 1 枚时空重铸芯片",
                "2x Reroll Coin + 80¢ -> 1x Chrono Reforge Chip"),

            new CraftRecipe("rec_prism_cube", "合成：棱彩盲盒魔方", "Craft: Prismatic Mystery Cube",
                HextechItems.StatAnvil, HextechItems.RerollCoin, 120, "item", HextechItems.PrismCube,
                "消耗 1 个锻造器 + 1 枚刷新币 + 120¢ → 1 个棱彩盲盒魔方",
                "1x Stat Anvil + 1x Reroll Coin + 120¢ -> 1x Prismatic Cube"),

            new CraftRecipe("rec_emblem_appraisal", "纹章：鉴宝流 (+1 羁绊)", "Emblem: Appraisal (+1 Synergy)",
                HextechItems.AbacusChip, HextechItems.RerollCoin, 150, "emblem", "鉴宝流",
                "消耗黄金算盘芯片 + 刷新币 + 150¢ → 鉴宝流羁绊 +1（覆盖当前纹章）",
                "Abacus Chip + Reroll Coin + 150¢ -> Appraisal Synergy +1"),

            new CraftRecipe("rec_emblem_blackmarket", "纹章：黑市流 (+1 羁绊)", "Emblem: Black Market (+1 Synergy)",
                HextechItems.BlackLedger, HextechItems.PardonPass, 150, "emblem", "黑市流",
                "消耗黑市加密账本 + 豁免令 + 150¢ → 黑市流羁绊 +1（覆盖当前纹章）",
                "Black Ledger + Pardon Pass + 150¢ -> Black Market Synergy +1"),

            new CraftRecipe("rec_emblem_industry", "纹章：产线流 (+1 羁绊)", "Emblem: Industry (+1 Synergy)",
                HextechItems.PrecisionGear, HextechItems.CoreCrystal, 150, "emblem", "产线流",
                "消耗精密齿轮 + 核心晶体 + 150¢ → 工业枪匠流羁绊 +1（覆盖当前纹章）",
                "Precision Gear + Core Crystal + 150¢ -> Industry Synergy +1"),

            new CraftRecipe("rec_emblem_gambler", "纹章：经济赌狗流 (+1 羁绊)", "Emblem: Economy (+1 Synergy)",
                HextechItems.StationDeed, HextechItems.RerollCoin, 150, "emblem", "经济赌狗流",
                "消耗初代金契 + 刷新币 + 150¢ → 经济赌狗流羁绊 +1（覆盖当前纹章）",
                "Station Deed + Reroll Coin + 150¢ -> Economy Synergy +1")
        };

        public static void OnDayBegan(HextechState state, int day)
        {
            if (state == null || day < 1) return;

            // 过期清理
            if (state.ActiveMarketEvent != 0 && day > state.MarketEventEndDay)
            {
                state.ActiveMarketEvent = 0;
            }
            if (state.MerchantAvailable && day > state.MerchantExpireDay)
            {
                state.MerchantAvailable = false;
            }

            // 周期触发（每 7 天一次，避开选卡日）
            if (day >= state.NextMarketEventDay && day != state.NextOfferDay)
            {
                state.NextMarketEventDay = day + 7;
                if (UnityEngine.Random.value < 0.55f)
                {
                    SpawnMysteryMerchant(state, day);
                }
                else
                {
                    TriggerMarketWave(state, day);
                }
                state.Save();
            }
        }

        private static void SpawnMysteryMerchant(HextechState state, int day)
        {
            state.MerchantAvailable = true;
            state.MerchantExpireDay = day + 2;
            state.MerchantStockIds.Clear();
            state.MerchantStockPrices.Clear();
            state.MerchantStockBought.Clear();

            string[] poolIds =
            {
                HextechItems.RerollCoin,
                HextechItems.ReforgeChip,
                HextechItems.StatAnvil,
                HextechItems.PardonPass,
                HextechItems.PrismCube,
                StockRandomEmblem,
                StockPrismaticUpgrade
            };
            int[] poolPrices = { 90, 260, 220, 240, 380, 520, 1400 };

            List<int> picks = new List<int>();
            while (picks.Count < 3)
            {
                int idx = UnityEngine.Random.Range(0, poolIds.Length);
                if (!picks.Contains(idx)) picks.Add(idx);
            }

            float discount = HextechSynergy.IsTier4Active(state, "syn_gambler") ? 0.80f : 1f;
            for (int i = 0; i < picks.Count; i++)
            {
                int idx = picks[i];
                state.MerchantStockIds.Add(poolIds[idx]);
                state.MerchantStockPrices.Add(Mathf.RoundToInt(poolPrices[idx] * discount));
                state.MerchantStockBought.Add(false);
            }

            if (HextechUI.Instance != null)
                HextechUI.Instance.ShowToast(
                    HextechLoc.T("神秘海克斯行商抵达空间站！", "Mystery Hextech Merchant Arrived!"),
                    HextechLoc.T("停留 3 天，按 F8 →「市场与合成」查看限定货架。", "Stays 3 days. Open F8 -> Market & Forge to browse."),
                    new Color(0.95f, 0.78f, 0.35f));
        }

        private static void TriggerMarketWave(HextechState state, int day)
        {
            int evt = UnityEngine.Random.Range(1, 4);
            state.ActiveMarketEvent = evt;
            state.MarketEventEndDay = day + 2;
            string name = GetActiveEventTitle(evt);
            string desc = GetActiveEventDesc(evt);
            if (HextechUI.Instance != null)
                HextechUI.Instance.ShowToast(
                    HextechLoc.T($"空间站行情异动：{name}", $"Station Market Shift: {name}"),
                    desc,
                    new Color(0.28f, 0.78f, 0.96f));
        }

        public static string GetActiveEventTitle(int evt)
        {
            if (evt == 1) return HextechLoc.T("海盗围城（3天）", "Pirate Siege (3d)");
            if (evt == 2) return HextechLoc.T("能源危机（3天）", "Energy Crisis (3d)");
            if (evt == 3) return HextechLoc.T("古董鉴赏周（3天）", "Antique Fair (3d)");
            return HextechLoc.T("空间站行情平稳", "Calm Market");
        }

        public static string GetActiveEventDesc(int evt)
        {
            if (evt == 1) return HextechLoc.T("枪械与弹药售价 +30%，但夜间抢劫风险上升。", "Guns & ammo sell +30%, higher night robbery risk.");
            if (evt == 2) return HextechLoc.T("每日电费 +40%，但工业成品与净水售价 +35%。", "Power bill +40%, crafted/water items sell +35%.");
            if (evt == 3) return HextechLoc.T("高价值交易额外赏金 +15%，但顾客砍价更易离开。", "High-value trades +15% bonus, customers less patient.");
            return HextechLoc.T("暂无特殊行情波动。", "No active market anomalies.");
        }

        public static string GetStockDisplayName(string stockId)
        {
            if (stockId == StockPrismaticUpgrade) return HextechLoc.T("【超稀有】棱彩升阶券（金→彩）", "[Ultra] Prismatic Upgrade Scroll");
            if (stockId == StockRandomEmblem) return HextechLoc.T("随机流派纹章（羁绊 +1）", "Random Trait Emblem (+1 Synergy)");
            if (stockId == HextechItems.RerollCoin) return HextechLoc.T("海克斯刷新币", "Hextech Reroll Coin");
            if (stockId == HextechItems.ReforgeChip) return HextechLoc.T("时空重铸芯片", "Chrono Reforge Chip");
            if (stockId == HextechItems.StatAnvil) return HextechLoc.T("海克斯属性锻造器", "Hextech Stat Anvil");
            if (stockId == HextechItems.PardonPass) return HextechLoc.T("黑市豁免令", "Black Market Pardon Pass");
            if (stockId == HextechItems.PrismCube) return HextechLoc.T("棱彩盲盒魔方", "Prismatic Mystery Cube");
            return stockId;
        }

        public static bool BuyMerchantStock(int index)
        {
            HextechState state = HextechState.Current;
            if (state == null || !PlayerStore.HasInstance || !state.MerchantAvailable) return false;
            if (index < 0 || index >= state.MerchantStockIds.Count || state.MerchantStockBought[index]) return false;

            PlayerStore store = PlayerStore.Instance;
            int price = state.MerchantStockPrices[index];
            if (store.playerCash < price)
            {
                if (HextechUI.Instance != null)
                    HextechUI.Instance.ShowToast(HextechLoc.T("资金不足", "Not Enough Cash"),
                        HextechLoc.T($"需要 {price}¢ 净现金（不可赊账购买行商货品）。", $"Need {price}¢ cash (no overdraft)."),
                        new Color(0.95f, 0.35f, 0.35f));
                return false;
            }

            string stockId = state.MerchantStockIds[index];
            if (stockId == StockPrismaticUpgrade)
            {
                // 找一张玩家手里的黄金海克斯升级成随机棱彩海克斯
                List<string> golds = new List<string>();
                foreach (string id in state.SelectedIds)
                {
                    HextechCard c = AugmentCatalog.Get(id);
                    if (c != null && c.Quality == HextechQuality.Gold) golds.Add(id);
                }
                List<HextechCard> prismPool = new List<HextechCard>();
                foreach (HextechCard c in AugmentCatalog.All)
                    if (c.Quality == HextechQuality.Prismatic && !state.Has(c.Id)) prismPool.Add(c);

                if (golds.Count == 0 || prismPool.Count == 0)
                {
                    if (HextechUI.Instance != null)
                        HextechUI.Instance.ShowToast(HextechLoc.T("无法使用", "Cannot Use"),
                            HextechLoc.T("需要至少持有 1 张黄金海克斯且棱彩池未空。", "Need at least 1 Gold augment and available Prismatic card."),
                            new Color(0.95f, 0.45f, 0.35f));
                    return false;
                }

                string oldGold = golds[UnityEngine.Random.Range(0, golds.Count)];
                HextechCard newPrism = prismPool[UnityEngine.Random.Range(0, prismPool.Count)];
                store.playerCash -= price;
                state.SelectedIds.Remove(oldGold);
                state.SelectedIds.Add(newPrism.Id);
                HextechCodexStore.MarkDiscovered(newPrism.Id);
                HextechEffects.OnCardChosen(newPrism, state, StoreStation.GetDayCounter());
                HextechSynergy.CheckNewCombosAndTier4(state);
                state.MerchantStockBought[index] = true;
                HextechAudio.Play(HextechSfx.PandoraJackpot);
                if (HextechUI.Instance != null)
                    HextechUI.Instance.ShowToast(HextechLoc.T("★ 棱彩升阶成功！", "★ Prismatic Upgrade!"),
                        HextechLoc.T($"已将 1 张金卡进化为棱彩：{HextechLoc.CardName(newPrism)}", $"Upgraded Gold to Prismatic: {HextechLoc.CardName(newPrism)}"),
                        new Color(0.84f, 0.50f, 1f));
                state.Save(store);
                return true;
            }

            if (stockId == StockRandomEmblem)
            {
                string[] cats = { "鉴宝流", "黑市流", "产线流", "拾荒流", "经济赌狗流" };
                string pick = cats[UnityEngine.Random.Range(0, cats.Length)];
                store.playerCash -= price;
                state.ActiveEmblemCategory = pick;
                state.MerchantStockBought[index] = true;
                HextechSynergy.CheckNewCombosAndTier4(state);
                HextechAudio.Play(HextechSfx.CardSelect);
                if (HextechUI.Instance != null)
                    HextechUI.Instance.ShowToast(HextechLoc.T("装备流派纹章", "Trait Emblem Equipped"),
                        HextechLoc.T($"当前纹章：{pick}（该流派羁绊计数 +1）", $"Active Emblem: {pick} (+1 Synergy)"),
                        new Color(0.95f, 0.78f, 0.35f));
                state.Save(store);
                return true;
            }

            store.playerCash -= price;
            HextechItems.SpawnToShop(stockId);
            state.MerchantStockBought[index] = true;
            HextechAudio.Play(HextechSfx.CardSelect);
            if (HextechUI.Instance != null)
                HextechUI.Instance.ShowToast(HextechLoc.T("行商交易成功", "Merchant Purchase"),
                    HextechLoc.T($"已购入 {GetStockDisplayName(stockId)} 并送至柜台！", $"Bought {GetStockDisplayName(stockId)}!"),
                    new Color(0.32f, 0.88f, 0.72f));
            HextechWeeklyContracts.OnWorkshopAction();
            state.Save(store);
            return true;
        }

        public static bool CanCraft(CraftRecipe rec)
        {
            if (rec == null || !PlayerStore.HasInstance) return false;
            if (PlayerStore.Instance.playerCash < rec.CashCost) return false;
            if (rec.InputItemA == rec.InputItemB)
                return HextechItems.CountOwnedItem(rec.InputItemA) >= 2;
            return HextechItems.CountOwnedItem(rec.InputItemA) >= 1 && HextechItems.CountOwnedItem(rec.InputItemB) >= 1;
        }

        public static bool TryCraft(CraftRecipe rec)
        {
            if (!CanCraft(rec)) return false;
            HextechState state = HextechState.Current;
            PlayerStore store = PlayerStore.Instance;
            if (state == null || store == null) return false;

            if (!HextechItems.ConsumeOwnedItem(rec.InputItemA)) return false;
            if (!HextechItems.ConsumeOwnedItem(rec.InputItemB)) return false;
            store.playerCash -= rec.CashCost;

            if (rec.OutputType == "emblem")
            {
                state.ActiveEmblemCategory = rec.OutputId;
                HextechSynergy.CheckNewCombosAndTier4(state);
                HextechAudio.Play(HextechSfx.PandoraJackpot);
                if (HextechUI.Instance != null)
                    HextechUI.Instance.ShowToast(HextechLoc.T("★ 纹章锻造成功！", "★ Emblem Forged!"),
                        HextechLoc.T($"已装备 {rec.OutputId} 纹章（羁绊计数 +1）", $"Equipped {rec.OutputId} Emblem (+1 Synergy)"),
                        new Color(0.95f, 0.80f, 0.35f));
            }
            else
            {
                HextechItems.SpawnToShop(rec.OutputId);
                HextechAudio.Play(HextechSfx.PandoraGain);
                if (HextechUI.Instance != null)
                    HextechUI.Instance.ShowToast(HextechLoc.T("★ 海克斯合成成功！", "★ Hextech Crafted!"),
                        HextechLoc.T($"已合成 {rec.NameZh} 并送至柜台！", $"Crafted {rec.NameEn}!"),
                        new Color(0.28f, 0.82f, 0.96f));
            }
            HextechWeeklyContracts.OnWorkshopAction();
            state.Save(store);
            return true;
        }
    }
}
