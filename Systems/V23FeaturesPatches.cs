using System;
using System.Collections.Generic;
using HarmonyLib;
using UnityEngine;

namespace DeepSpaceHextech
{
    /// <summary>
    /// v2.3.0 原生空白系统补丁：刮刮乐幸运联动、老窖陈酿、黄金育种师、拆机能手、压片大亨、银行 VIP、黑市磁带总台 + 商店评级流水统计。
    /// 全部使用 Priority.Low 非破坏性 Postfix，并严格接入 TradeBonusGuard 防刷铁锁。
    /// </summary>
    [HarmonyPatch(typeof(LotteryHelper), "GetCarriedLuckBonus")]
    [HarmonyPriority(Priority.Low)]
    internal static class ScratcherProLuckPatch
    {
        private static void Postfix(ref int __result)
        {
            try
            {
                HextechState st = HextechState.Current;
                if (st != null && st.Has("silver_scratcher_pro"))
                {
                    __result += 15;
                }
            }
            catch (Exception ex) { HextechLog.Error("ScratcherProLuckPatch failed.", ex); }
        }
    }

    [HarmonyPatch(typeof(LotteryHelper), "OnScratcherFinished")]
    [HarmonyPriority(Priority.Low)]
    internal static class ScratcherProCashbackPatch
    {
        private static void Postfix(GameItem ticket, int reward)
        {
            try
            {
                if (!PlayerStore.HasInstance || ticket == null) return;
                HextechState st = HextechState.Current;
                if (st == null || !st.Has("silver_scratcher_pro")) return;

                int today = StoreStation.Instance == null ? 0 : Mathf.Max(0, StoreStation.Instance.dayCounter);
                if (st.ScratcherBonusDay != today)
                {
                    st.ScratcherBonusDay = today;
                    st.ScratcherBonusCashToday = 0;
                }

                if (st.ScratcherBonusCashToday < 120)
                {
                    int cashback = Mathf.Clamp(UnityEngine.Random.Range(5, 26), 1, 120 - st.ScratcherBonusCashToday);
                    st.ScratcherBonusCashToday += cashback;
                    PlayerStore.Instance.playerCash += cashback;
                    st.RecordStat("silver_scratcher_pro", cashback);
                    if (UnityEngine.Random.value < 0.08f)
                    {
                        HextechItems.SpawnToShop(HextechItems.RerollCoin);
                        if (HextechUI.Instance != null)
                            HextechUI.Instance.ShowToast(
                                HextechLoc.T("刮刮乐达人 · 隐藏大奖！", "Scratcher Pro · Bonus Drop!"),
                                HextechLoc.T($"安慰金 +{cashback}¢，还刮出 1 枚海克斯刷新币！", $"+{cashback}¢ cashback + 1 Reroll Coin!"),
                                new Color(0.92f, 0.78f, 0.45f));
                    }
                    else if (HextechUI.Instance != null)
                    {
                        HextechUI.Instance.ShowToast(
                            HextechLoc.T("刮刮乐达人返现", "Scratcher Pro Cashback"),
                            HextechLoc.T($"本次返还 +{cashback}¢（今日 {st.ScratcherBonusCashToday}/120¢）", $"+{cashback}¢ ({st.ScratcherBonusCashToday}/120¢ today)"),
                            new Color(0.70f, 0.84f, 0.93f));
                    }
                    st.Save();
                }
            }
            catch (Exception ex) { HextechLog.Error("ScratcherProCashbackPatch failed.", ex); }
        }
    }

    [HarmonyPatch(typeof(StoreReputation), "OnItemTraded")]
    [HarmonyPriority(Priority.Low)]
    internal static class V23TradeHooksPatch
    {
        private static void Postfix(string factionId, int value, int originalValue, bool isPlayerSold, GameItem gameItem)
        {
            try
            {
                if (!PlayerStore.HasInstance || !isPlayerSold || value <= 0) return;
                PlayerStore store = PlayerStore.Instance;
                HextechState state = HextechState.Current;
                if (state == null) return;

                // 统计商店评级晋升（累计成交笔数与卖出流水）
                state.TotalTradesLifetime++;
                state.TotalRevenueLifetime += Math.Max(0, value);
                HextechShopRankSystem.TryPromote(state);

                if (gameItem == null) return;
                if (!TradeBonusGuard.BeginOrContinueTrade(gameItem, isPlayerSold, value)) return;

                // [银] 老窖陈酿：出售成品酒额外 +15%
                if (state.Has("silver_vintage_cellar") && (WineHelper.IsFinishedWine(gameItem) || AgableHelper.HasAged(gameItem)))
                {
                    int req = Mathf.Clamp(Mathf.RoundToInt(value * 0.15f), 1, 180);
                    TradeBonusGuard.GrantCappedBonus(store, "silver_vintage_cellar", req);
                }

                // [金] 黄金育种师：活体动物/育种农产品额外 +20%
                if (state.Has("gold_golden_breeder")
                    && (gameItem.IsTag("ANIMAL_ITEM_TAG") || gameItem.IsGameItemType("FOOD") || gameItem.IsGameItemType("FISH") || gameItem.IsGameItemType("PLANT")))
                {
                    int req = Mathf.Clamp(Mathf.RoundToInt(value * 0.20f), 1, 200);
                    TradeBonusGuard.GrantCappedBonus(store, "gold_golden_breeder", req);
                }

                // [金] 压片大亨：沟流压片/化学制品额外 +25%
                if (state.Has("gold_pellet_tycoon")
                    && (GutterflowPelletHelper.IsPellet(gameItem) || gameItem.IsGameItemType("CHEMICAL") || gameItem.IsGameItemType("MEDICAL")))
                {
                    int req = Mathf.Clamp(Mathf.RoundToInt(value * 0.25f), 1, 220);
                    TradeBonusGuard.GrantCappedBonus(store, "gold_pellet_tycoon", req);
                }

                // [彩] 黑市磁带总台：交易黑市录音带每日触发随机全店 Buff
                if (state.Has("prismatic_cassette_hub") && gameItem.IsTag("CASSETTE_TAG"))
                {
                    V23DailyHelper.TryTriggerCassetteBuff(state, store, StoreStation.Instance == null ? 0 : StoreStation.Instance.dayCounter);
                }
            }
            catch (Exception ex) { HextechLog.Error("V23TradeHooksPatch failed.", ex); }
        }
    }

    internal static class V23DailyHelper
    {
        public static void OnDayBegan(HextechState state, PlayerStore store, int day)
        {
            if (state == null || store == null) return;

            // 玩法 A：检查每日黑市盲拍刷新与过期
            HextechAuctionSystem.CheckDailyAuction(state, day);

            // 玩法 B：深空财阀最高评级每周分红（每 7 天发放一次）
            if (state.ShopRankTier >= 3 && day > 0 && day % 7 == 0)
            {
                store.playerCash += 120;
                if (HextechUI.Instance != null)
                    HextechUI.Instance.ShowToast(
                        HextechLoc.T("深空财阀 · 周期分红", "Orbital Tycoon Dividend"),
                        HextechLoc.T("商店最高评级分红 +120¢", "Max Shop Rank dividend +120¢"),
                        new Color(0.92f, 0.78f, 0.45f));
            }

            // [彩] 黑市磁带总台：只要店里有录音带，每日自动触发 1 次全店随机 Buff
            if (state.Has("prismatic_cassette_hub") && HasAnyCassetteInStore())
            {
                TryTriggerCassetteBuff(state, store, day);
            }
        }

        public static void OnNightEnded(HextechState state, PlayerStore store, int day)
        {
            if (state == null || store == null) return;

            // [银] 老窖陈酿：每夜给仓库陈化物品额外推进 1 天陈化
            if (state.Has("silver_vintage_cellar") && state.AgingBoostDay != day)
            {
                state.AgingBoostDay = day;
                int agedCount = 0;
                foreach (GameItem item in EnumerateStoreItems())
                {
                    if (item != null && AgableHelper.IsAgable(item) && agedCount < 8)
                    {
                        AgableHelper.OnAge(item);
                        agedCount++;
                    }
                }
                if (agedCount > 0) state.RecordStat("silver_vintage_cellar", 0);
            }

            // [金] 拆机能手：每日夜间 25% 概率额外保住 1 份废料（每日上限 2 次）
            if (state.Has("gold_deconstructor_ace"))
            {
                if (state.DeconstructorDropDay != day)
                {
                    state.DeconstructorDropDay = day;
                    state.DeconstructorDropsToday = 0;
                }
                if (state.DeconstructorDropsToday < 2 && UnityEngine.Random.value < 0.25f)
                {
                    GameItem loot = ScavHelper.SpawnDumpingGroundLoot();
                    if (loot != null)
                    {
                        state.DeconstructorDropsToday++;
                        HextechItems.DeliverExistingOrQueue(loot, true, true);
                        state.RecordStat("gold_deconstructor_ace", 0);
                    }
                }
            }
        }

        public static void OnRentPaid(HextechState state, PlayerStore store)
        {
            if (state == null || store == null) return;

            // [金] 银行 VIP：交租后返还周租金 8% 信用回馈 + 上层声望 +3
            if (state.Has("gold_bank_vip"))
            {
                int rebate = Mathf.Clamp(Mathf.RoundToInt(store.rentValue * 0.08f), 10, 220);
                store.playerCash += rebate;
                StoreReputation.ModReputation("UL", 3, false);
                state.RecordStat("gold_bank_vip", rebate);
                if (HextechUI.Instance != null)
                    HextechUI.Instance.ShowToast(
                        HextechLoc.T("银行 VIP 信用回馈", "Bank VIP Rebate"),
                        HextechLoc.T($"交租返现 +{rebate}¢ & 上层声望 +3", $"+{rebate}¢ rebate & +3 UL rep"),
                        new Color(0.92f, 0.78f, 0.45f));
            }

            // [彩] 恶魔贷款：分期扣除本息
            if (state.DevilLoanDebt > 0 && state.DevilLoanCyclesLeft > 0)
            {
                int installment = Mathf.CeilToInt((float)state.DevilLoanDebt / state.DevilLoanCyclesLeft);
                store.playerCash -= installment;
                state.DevilLoanDebt = Mathf.Max(0, state.DevilLoanDebt - installment);
                state.DevilLoanCyclesLeft--;
                if (HextechUI.Instance != null)
                    HextechUI.Instance.ShowToast(
                        HextechLoc.T("恶魔贷款分期扣款", "Devil's Loan Installment"),
                        HextechLoc.T($"本期扣除 -{installment}¢，剩余待还 {state.DevilLoanDebt}¢", $"Deducted -{installment}¢, {state.DevilLoanDebt}¢ left"),
                        new Color(0.95f, 0.45f, 0.35f));
            }
        }

        public static void TryRepayDevilLoanEarly(HextechState state)
        {
            if (state == null || !PlayerStore.HasInstance || state.DevilLoanDebt <= 0) return;
            PlayerStore store = PlayerStore.Instance;
            if (store.playerCash < state.DevilLoanDebt)
            {
                if (HextechUI.Instance != null)
                    HextechUI.Instance.ShowToast(HextechLoc.T("信用点不足", "Insufficient Credits"),
                        HextechLoc.T($"提前还清需要 {state.DevilLoanDebt}¢", $"Early payoff requires {state.DevilLoanDebt}¢"),
                        new Color(0.95f, 0.45f, 0.35f));
                return;
            }
            store.playerCash -= state.DevilLoanDebt;
            state.DevilLoanDebt = 0;
            state.DevilLoanCyclesLeft = 0;
            if (!state.DevilLoanEarlyBonusGiven)
            {
                state.DevilLoanEarlyBonusGiven = true;
                state.ExtraOffersRemaining++;
                if (HextechUI.Instance != null)
                    HextechUI.Instance.ShowToast(
                        HextechLoc.T("★ 恶魔贷款提前清偿！", "★ Devil's Loan Paid Early!"),
                        HextechLoc.T("奖励：次日晨间将额外弹出 1 次海克斯三选一！", "Bonus: +1 extra Hextech Augment offer next morning!"),
                        new Color(0.77f, 0.48f, 0.98f));
            }
            state.Save(store);
        }

        public static void TryTriggerCassetteBuff(HextechState state, PlayerStore store, int day)
        {
            if (state == null || store == null || state.CassetteBuffDay == day) return;
            state.CassetteBuffDay = day;
            int roll = UnityEngine.Random.Range(0, 3);
            state.CassetteBuffType = roll;
            string msg;
            if (roll == 0)
            {
                store.QueueFuturClient("bm_regular", day);
                msg = HextechLoc.T("电台吸引额外 1 名黑市顾客到访！", "Radio lured +1 Black-Market customer!");
            }
            else if (roll == 1)
            {
                int bonus = UnityEngine.Random.Range(45, 95);
                store.playerCash += bonus;
                state.RecordStat("prismatic_cassette_hub", bonus);
                msg = HextechLoc.T($"广告电波收益 +{bonus}¢！", $"Pirate broadcast ad revenue +{bonus}¢!");
            }
            else
            {
                if (store.secData != null && store.secData.crimeAmount != null)
                {
                    for (int i = 0; i < store.secData.crimeAmount.Count; i++)
                        store.secData.crimeAmount[i] = Mathf.Max(0, store.secData.crimeAmount[i] - 50);
                }
                msg = HextechLoc.T("干扰电波成功，抹除部分治安证据！", "Signal jammer reduced crime evidence!");
            }
            if (HextechUI.Instance != null)
                HextechUI.Instance.ShowToast(HextechLoc.T("★ 黑市磁带总台播放中", "★ Cassette Hub On-Air"), msg, new Color(0.77f, 0.48f, 0.98f));
            state.Save(store);
        }

        private static bool HasAnyCassetteInStore()
        {
            foreach (GameItem item in EnumerateStoreItems())
                if (item != null && item.IsTag("CASSETTE_TAG")) return true;
            return false;
        }

        private static IEnumerable<GameItem> EnumerateStoreItems()
        {
            if (EmporiumEntry.Instance == null) yield break;
            if (EmporiumEntry.Instance.invElement != null && EmporiumEntry.Instance.invElement.childItems != null)
                foreach (GameItem item in EmporiumEntry.Instance.invElement.childItems) yield return item;
            if (EmporiumEntry.Instance.backInvinvElement != null && EmporiumEntry.Instance.backInvinvElement.childItems != null)
                foreach (GameItem item in EmporiumEntry.Instance.backInvinvElement.childItems) yield return item;
        }
    }
}
