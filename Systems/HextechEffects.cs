using System;
using System.Collections.Generic;
using UnityEngine;

namespace DeepSpaceHextech
{
    internal static class HextechEffects
    {
        public static bool Has(string id) { return HextechState.Current != null && HextechState.Current.Has(id); }

        public static void OnCardChosen(HextechCard card, HextechState state, int day)
        {
            try
            {
                if (card == null || state == null) return;
                if (card.Id == "prismatic_all_in")
                {
                    PlayerStore store = PlayerStore.Instance;
                    if (store != null)
                    {
                        int grant = Mathf.Clamp(store.rentValue * 3 / 2, 500, 5000);
                        store.playerCash += grant;
                        state.AllInStartDay = day;
                        state.AllInDaysRemaining = 5;
                        state.LastAllInChargeDay = -1;
                        state.PandoraLog = "豪赌一把：获得 " + grant + " 信用点；未来 5 天强制支付保护费。";
                        CreateAllInBonuses();
                    }
                }
                else if (card.Id == "gold_landlord_bane")
                {
                    PlayerStore store = PlayerStore.Instance;
                    if (store != null)
                    {
                        int refund = Mathf.Max(0, store.rentValue * 40 / 100);
                        store.playerCash += refund;
                        state.HalveNextRentIncrease = true;
                        state.PandoraLog = "房东克星返还 " + refund + " 信用点；下次租金涨幅减半。";
                    }
                }
                else if (card.Id == "prismatic_pandora_pawn")
                {
                    state.PandoraLog = "潘多拉槽已解锁：每日打烊突变，次日开奖。";
                    // Instantiate the dedicated inventory now; never attach it to the player's backpack.
                    PandoraSystem.Storage.ToString();
                }
                else if (card.Id == "prismatic_devil_loan")
                {
                    PlayerStore store = PlayerStore.Instance;
                    if (store != null)
                    {
                        int loan = Mathf.Clamp(store.rentValue * 2, 600, 3200);
                        int totalDebt = Mathf.RoundToInt(loan * 1.15f);
                        store.playerCash += loan;
                        state.DevilLoanDebt += totalDebt;
                        state.DevilLoanCyclesLeft = 2;
                        state.DevilLoanEarlyBonusGiven = false;
                        state.RecordStat("prismatic_devil_loan", loan);
                        if (HextechUI.Instance != null)
                            HextechUI.Instance.ShowToast(
                                HextechLoc.T("★ 恶魔贷款到账！", "★ Devil's Loan Granted!"),
                                HextechLoc.T($"获 +{loan}¢（2 周期内归还 {totalDebt}¢；提前还清送三选一）",
                                    $"+{loan}¢ (repay {totalDebt}¢ in 2 cycles; early = bonus offer)"),
                                new Color(0.77f, 0.48f, 0.98f));
                    }
                }
                state.Save();
            }
            catch (Exception ex) { HextechLog.Error("Card acquisition effect failed: " + card.Id, ex); }
        }

        public static void OnMorning(HextechState state)
        {
            try
            {
                if (state == null) return;
                int day = StoreStation.GetDayCounter();
                if (state.LuckDay != day && (Has("silver_scavenger_1") || Has("gold_scavenger_2") || Has("prismatic_scavenger_3")))
                {
                    int min = Has("prismatic_scavenger_3") ? 15 : Has("gold_scavenger_2") ? 8 : 3;
                    int max = Has("prismatic_scavenger_3") ? 30 : Has("gold_scavenger_2") ? 18 : 8;
                    state.ScavengerLuck = UnityEngine.Random.Range(min, max + 1);
                    state.LuckDay = day;
                    TryMorningLog("今日拾荒运势：好货概率提升 " + state.ScavengerLuck + "%。");
                }
                else if (!Has("silver_scavenger_1") && !Has("gold_scavenger_2") && !Has("prismatic_scavenger_3"))
                {
                    state.ScavengerLuck = 0;
                    state.LuckDay = day;
                }

                if (Has("gold_informant_tip"))
                {
                    PlayerStore store = PlayerStore.Instance;
                    if (store != null && store.secData != null && store.secData.IsOfficerPending())
                    {
                        string key = "" + day;
                        if (state.LastOfficerWarningDay != key)
                        {
                            state.LastOfficerWarningDay = key;
                            state.PandoraLog = "线人预警：治安官即将到访。";
                            TryMorningLog("线人通风：治安部可能在今天搜查或派官。");
                            Notify("线人预警：治安官即将到访。");
                        }
                    }
                }

                if (Has("prismatic_black_friday") && day % 7 == 5 && state.LastBlackFridayDay != day)
                {
                    state.LastBlackFridayDay = day;
                    state.PandoraLog = "黑色星期五：今天顾客增加、贩卖机热卖，商品九折。";
                    TryMorningLog("黑色星期五开市：顾客涌入，所有商品九折！");
                    Notify("黑色星期五：今天是疯狂扫货日！");
                }
                state.Save();
            }
            catch (Exception ex) { HextechLog.Error("Morning card effects failed.", ex); }
        }

        public static void OnDayBegan(HextechState state, int day)
        {
            try
            {
                if (state == null || day < 1 || state.LastDailySettlementDay == day) return;
                PlayerStore store = PlayerStore.Instance;
                if (store == null) return;

                V23DailyHelper.OnDayBegan(state, store, day);

                if (Has("gold_compound_interest"))
                {
                    HextechBalanceConfig bal = HextechBalanceConfig.Current;
                    int mult = state.GetMultiplier("gold_compound_interest");
                    float rate = bal.InterestRate * (mult > 1 ? 1.5f : 1f);
                    int cap = Mathf.RoundToInt(bal.InterestCap * (mult > 1 ? 1.5f : 1f));
                    int netCash = Math.Max(0, store.playerCash - GetBaseProtectionCost(store));
                    int interest = Mathf.Clamp(Mathf.RoundToInt(netCash * rate), 0, cap);
                    store.playerCash += interest;
                    if (interest > 0)
                    {
                        state.RecordStat("gold_compound_interest", interest);
                        if (HextechUI.Instance != null)
                            HextechUI.Instance.ShowToast(HextechLoc.T("利滚利", "Compound Interest"),
                                HextechLoc.T($"今日净现金利息结算 +{interest}¢", $"Daily net cash interest +{interest}¢"),
                                new Color(0.96f, 0.71f, 0.23f));
                    }
                }
                if (Has("prismatic_all_seeing_eye"))
                {
                    int fee = Mathf.Clamp(30 + Mathf.RoundToInt(store.rentValue * 0.05f), 30, 250);
                    store.playerCash -= fee;
                    state.RecordStat("prismatic_all_seeing_eye", -fee);
                }
                if (Has("prismatic_tycoon"))
                {
                    int high = CountHighReputationFactions();
                    int dividend = Mathf.Clamp(high * 50, 0, 250);
                    store.playerCash += dividend;
                    if (dividend > 0)
                    {
                        state.RecordStat("prismatic_tycoon", dividend);
                        if (HextechUI.Instance != null)
                            HextechUI.Instance.ShowToast("商业奇才", $"高声望派系每日分红 +{dividend}¢", new Color(0.76f, 0.42f, 1f));
                    }
                }

                if (state.AllInDaysRemaining > 0 && day > state.AllInStartDay && state.LastAllInChargeDay != day)
                {
                    int normalProtection = GetBaseProtectionCost(store);
                    int charge = Mathf.Clamp(normalProtection * 2, 40, 600);
                    // When alert skips ordinary insurance handling, this guaranteed charge still runs.
                    store.playerCash -= charge;
                    state.LastAllInChargeDay = day;
                    state.AllInDaysRemaining = Mathf.Max(0, 5 - (day - state.AllInStartDay));
                    state.RecordStat("prismatic_all_in", -charge);
                    if (HextechUI.Instance != null)
                        HextechUI.Instance.ShowToast("豪赌安保费", $"强制扣款 -{charge}¢（剩余 {state.AllInDaysRemaining} 天）", new Color(0.95f, 0.35f, 0.35f));
                }

                state.LastDailySettlementDay = day;
                state.Save(store);
            }
            catch (Exception ex) { HextechLog.Error("Daily economy effect failed.", ex); }
        }

        public static void OnNightEnded(HextechState state, int day)
        {
            try
            {
                if (state == null) return;
                PandoraSystem.MutateAtNight(state, day);
                if (Has("prismatic_automation_empire")) CollectCompletedProducts();
                state.Save();
            }
            catch (Exception ex) { HextechLog.Error("Night effect failed.", ex); }
        }

        public static int ModifyCrime(int amount)
        {
            if (amount <= 0) return amount;
            if (Has("silver_wipe_prints")) amount = Mathf.RoundToInt(amount * 0.75f);
            if (Has("prismatic_station_godfather")) amount = 0;
            return Mathf.Max(0, amount);
        }

        public static void ApplyGodfatherFine(ref int fine)
        {
            if (Has("prismatic_station_godfather")) fine = 0;
        }

        public static void ApplyCounterfeitPrice(GameItem item, ref long value)
        {
            if (item == null || !Has("gold_counterfeit_master")) return;
            try
            {
                if (HasFakeCondition(item)) value = Math.Max(0L, (long)Math.Round(value * 1.20));
            }
            catch (Exception ex) { HextechLog.Error("Counterfeit price modifier failed.", ex); }
        }

        public static void ApplyArmsDealerPrice(GameItem item, ref long value)
        {
            if (item == null || !Has("gold_arms_dealer")) return;
            try
            {
                if (item.IsGameItemType("GUN") || item.IsGameItemType("GUN_AMMO") || item.IsGameItemType("AMMO"))
                    value = Math.Max(0L, (long)Math.Round(value * 1.15));
            }
            catch (Exception ex) { HextechLog.Error("Arms-dealer price modifier failed.", ex); }
        }

        public static float ModifySaleChance(GameItem item, float chance)
        {
            if (Has("prismatic_black_friday"))
            {
                int day = StoreStation.GetDayCounter();
                if (day % 7 == 5) return 1f;
            }
            float bonus = 0f;
            if (Has("gold_super_shelf")) bonus += 0.25f;
            if (HextechState.Current != null) bonus += HextechState.Current.AnvilSaleBonus;
            if (HextechSynergy.IsComboActive("combo_lights_out")) bonus += 0.08f;
            return Mathf.Clamp01(chance + bonus);
        }

        public static int ModifyBargainSuccessChance(BargainType type, int percent, int chance)
        {
            if (!Has("gold_master_haggler")) return chance;
            if (type == BargainType.Markup || type == BargainType.BuyingDiscount)
                return Mathf.Clamp(chance + 25, 0, 100);
            return chance;
        }

        public static float ModifyScavengeChance(float chance)
        {
            HextechState state = HextechState.Current;
            if (state == null) return chance;
            return Mathf.Clamp(chance + state.ScavengerLuck, 0f, 100f);
        }

        private static int CountHighReputationFactions()
        {
            int count = 0;
            try
            {
                foreach (string id in new[] { "FACTION_LOWER_LEVEL", "FACTION_MIDDLE", "FACTION_UPPER_LEVEL", "FACTION_SECURITY", "FACTION_BLACK_MARKET", "FACTION_REVOLUTION", "FACTION_CARTEL" })
                {
                    StoreReputation rep = StoreReputation.GetStoreReputation(id);
                    if (rep != null && rep.GetReputation() >= 50) count++;
                }
            }
            catch (Exception ex) { HextechLog.Error("Faction dividend lookup failed.", ex); }
            return count;
        }

        private static int GetBaseProtectionCost(PlayerStore store)
        {
            try
            {
                StoreService insurance = StoreService.GetInsuranceService();
                if (insurance != null && insurance.unlocked && insurance.cost > 0) return insurance.cost;
            }
            catch (Exception) { }
            return Math.Max(1, store.rentValue * 15 / 100);
        }

        private static void CreateAllInBonuses()
        {
            try
            {
                List<string> ids = DirectoryMaster.GetIdentifierList<GameItem>();
                List<Tuple<string, long>> candidates = new List<Tuple<string, long>>();
                foreach (string id in ids)
                {
                    if (string.IsNullOrEmpty(id) || !(id.IndexOf("luxury", StringComparison.OrdinalIgnoreCase) >= 0 ||
                        id.IndexOf("jewel", StringComparison.OrdinalIgnoreCase) >= 0 ||
                        id.IndexOf("gem", StringComparison.OrdinalIgnoreCase) >= 0 ||
                        id.IndexOf("artifact", StringComparison.OrdinalIgnoreCase) >= 0 ||
                        id.IndexOf("antique", StringComparison.OrdinalIgnoreCase) >= 0)) continue;
                    GameItem prototype = DirectoryMaster.Create<GameItem>(id);
                    if (prototype == null) continue;
                    long value = prototype.unitValue;
                    prototype.Destroy();
                    if (value >= 250) candidates.Add(Tuple.Create(id, value));
                }
                candidates.Sort(delegate(Tuple<string, long> a, Tuple<string, long> b) { return b.Item2.CompareTo(a.Item2); });
                PlayerStore store = PlayerStore.Instance;
                if (store == null) return;
                for (int i = 0; i < 2 && candidates.Count > i; i++)
                {
                    GameItem item = DirectoryMaster.Item(candidates[UnityEngine.Random.Range(0, Math.Min(30, candidates.Count))].Item1);
                    if (item != null) HextechItems.DeliverExistingOrQueue(item, true, true);
                }
            }
            catch (Exception ex) { HextechLog.Error("All-in reward generation failed.", ex); }
        }

        private static bool HasFakeCondition(GameItem item)
        {
            if (item == null) return false;
            return VendingMachineHelper.IsMislabelled(item);
        }

        private static void CollectCompletedProducts()
        {
            try
            {
                PlayerStore store = PlayerStore.Instance;
                EmporiumEntry entry = EmporiumEntry.Instance;
                if (store == null || entry == null || entry.backInvinvElement == null) return;
                List<GameItem> machines = store.FindAllItem();
                foreach (GameItem machine in machines)
                {
                    if (machine == null || !machine.IsTag("PROGRESS_TYPE_MACHINE_TAG") ||
                        MachineProgressHelper.GetMachineState(machine) != "STATE_READY") continue;
                    GraphNodeWindow child = machine.contentWindow;
                    GameGridInventory input = child as GameGridInventory;
                    if (input == null) continue;
                    // Move only known completed products that are already materialized in a child grid.
                    foreach (GameItem product in input.childItems.ToArray())
                    {
                        if (product == null) continue;
                        GameGridInventory target = entry.backInvinvElement;
                        if (target.TryFindOneValidInventorySlot(product) == null) continue;
                        GraphUtils.TryAccept(target, product);
                    }
                }
            }
            catch (Exception ex) { HextechLog.Error("Automation collection failed without destroying items.", ex); }
        }

        private static void TryMorningLog(string text)
        {
            try
            {
                StartOfDayUIManager manager = StartOfDayUIManager.Instance;
                if (manager != null && manager.contentGroupObject != null && manager.startOfDayTMPPrefab != null)
                {
                    GameObject row = UnityEngine.Object.Instantiate(manager.startOfDayTMPPrefab, manager.contentGroupObject.transform);
                    TMPro.TextMeshProUGUI label = row == null ? null : row.GetComponent<TMPro.TextMeshProUGUI>();
                    if (label != null) label.text = "-" + text;
                }
            }
            catch (Exception ex) { HextechLog.Error("Could not append a morning notice.", ex); }
        }

        private static void Notify(string text)
        {
            try { if (StoreUIManager.Instance != null) StoreUIManager.Instance.Notify(text); }
            catch (Exception ex) { HextechLog.Error("Could not display notification.", ex); }
        }
    }
}
