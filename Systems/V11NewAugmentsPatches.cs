using System;
using System.Collections.Generic;
using HarmonyLib;
using UnityEngine;

namespace DeepSpaceHextech
{
    /// <summary>
    /// v1.1.0 & v2.0.0 全部机制挂钩：
    /// - 全部交易收益接入 TradeBonusGuard（彻底封死法爆手套/各类交易卡拖上拖下刷钱 + 单笔总额外现金硬封顶）；
    /// - 房租倍率改为线性基准计算（修复恶魔当票/黄金年代复利爆炸），支持浮动租约（延期手续费 60¢）；
    /// - 战争之王限定成交价 >=100¢ 且每日最多 2 次；
    /// - 5 张觉醒海克斯 + 4 级棱彩羁绊 + 6 组双卡隐藏联动 + 3 张灵魂卡 + 周期市场事件。
    /// </summary>

    // 1. [银] 巧手翻新：枪械翻新成功率 +25%
    [HarmonyPatch(typeof(GunHelper), "GetRefurbishChance")]
    [HarmonyPriority(Priority.Low)]
    internal static class HandyRefurbishPatch
    {
        private static void Postfix(ref int __result)
        {
            try
            {
                if (!HextechEffects.Has("silver_handy_refurbish")) return;
                int mult = HextechState.Current != null ? Math.Max(1, HextechState.Current.GetMultiplier("silver_handy_refurbish")) : 1;
                __result = Mathf.Clamp(__result + (mult > 1 ? 40 : 25), 0, 100);
                if (HextechState.Current != null) HextechState.Current.RecordStat("silver_handy_refurbish", 0);
            }
            catch (Exception ex) { HextechLog.Error("HandyRefurbishPatch failed.", ex); }
        }
    }

    // 2. [金] 弹盒魔术师：顾客识破混装/少装弹药盒概率 -35%
    [HarmonyPatch(typeof(AmmoBoxHelper), "ClientCanExposeAmmoBox")]
    [HarmonyPriority(Priority.Low)]
    internal static class AmmoMagicianExposePatch
    {
        private static void Postfix(ref bool __result)
        {
            try
            {
                if (!__result || !HextechEffects.Has("gold_ammo_magician")) return;
                int mult = HextechState.Current != null ? Math.Max(1, HextechState.Current.GetMultiplier("gold_ammo_magician")) : 1;
                float evade = mult > 1 ? 0.55f : 0.35f;
                if (UnityEngine.Random.value < evade)
                {
                    __result = false;
                    if (HextechState.Current != null) HextechState.Current.RecordStat("gold_ammo_magician", 0);
                    if (HextechUI.Instance != null)
                        HextechUI.Instance.ShowToast(HextechLoc.T("弹盒魔术师", "Ammo Magician"),
                            HextechLoc.T("完美蒙混过关，顾客未识破弹药盒！", "Customer didn't notice the mixed ammo box!"),
                            new Color(0.92f, 0.78f, 0.45f));
                }
            }
            catch (Exception ex) { HextechLog.Error("AmmoMagicianExposePatch failed.", ex); }
        }
    }

    // 3. 统一交易后置补丁（全部走 TradeBonusGuard 防拖上拖下刷钱 + 单笔总封顶）
    [HarmonyPatch(typeof(StoreReputation), "OnItemTraded")]
    [HarmonyPriority(Priority.Low)]
    internal static class V11TradeEffectsPatch
    {
        private static void Postfix(string factionId, int value, int originalValue, StoreClient storeClient, bool isPlayerSold, GameItem gameItem)
        {
            try
            {
                if (!PlayerStore.HasInstance || value <= 0) return;
                PlayerStore store = PlayerStore.Instance;
                HextechState state = HextechState.Current;
                if (state == null) return;

                // 核心防刷闸门：同一件物品拖上拖下绝不二次触发！
                if (!TradeBonusGuard.BeginOrContinueTrade(gameItem, isPlayerSold, value)) return;

                int today = StoreStation.GetDayCounter();
                bool isBlackMarket = !string.IsNullOrEmpty(factionId) && factionId.IndexOf("BM", StringComparison.OrdinalIgnoreCase) >= 0;

                // [彩] 珠光护手（商业暴击）+ 4 级彩绊【真理之眼】+ 隐藏联动【洞察弱点】
                if (isPlayerSold)
                {
                    bool hasGauntlet = state.Has("prismatic_jeweled_gauntlet");
                    bool hasTruthEye = HextechSynergy.IsTier4Active(state, "syn_appraisal");
                    if (hasGauntlet || hasTruthEye)
                    {
                        float critChance = hasGauntlet ? 0.25f : 0.20f;
                        if (hasGauntlet && hasTruthEye) critChance += 0.15f;
                        if (HextechSynergy.IsComboActive(state, "combo_weak_spot")) critChance += 0.15f;
                        if (UnityEngine.Random.value < Mathf.Clamp(critChance, 0f, 0.65f))
                        {
                            float mult = hasGauntlet ? 0.50f : 0.30f;
                            int req = Mathf.Clamp(Mathf.RoundToInt(value * mult), 1, 400);
                            int critBonus = TradeBonusGuard.GrantCappedBonus(store, hasGauntlet ? "prismatic_jeweled_gauntlet" : "syn_appraisal", req);
                            if (critBonus > 0)
                            {
                                HextechWeeklyContracts.OnCritTriggered();
                                HextechAudio.Play(HextechSfx.PandoraGain);
                                if (HextechUI.Instance != null)
                                    HextechUI.Instance.ShowToast(
                                        HextechLoc.T("★ 珠光护手 · 商业暴击！", "★ Jeweled Gauntlet CRIT!"),
                                        HextechLoc.T($"本笔交易触发商业暴击，额外 +{critBonus}¢", $"Trade Crit: +{critBonus}¢"),
                                        new Color(0.77f, 0.48f, 0.98f));
                            }
                        }
                    }
                }

                // [彩] 不祥契约：现金越少（含透支），卖货利润越高（最高 +35%，受单笔封顶）
                if (isPlayerSold && state.Has("prismatic_ominous_pact"))
                {
                    float poverty = Mathf.Clamp01((800f - store.playerCash) / 1000f);
                    if (poverty > 0.05f)
                    {
                        int req = Mathf.Clamp(Mathf.RoundToInt(value * 0.35f * poverty), 1, 300);
                        TradeBonusGuard.GrantCappedBonus(store, "prismatic_ominous_pact", req);
                    }
                }

                // [金] 契约杀手：每日随机悬赏派系卖出交易额外 +25% 赏金（强锁仅卖出）
                if (isPlayerSold && state.Has("gold_contract_killer") && !string.IsNullOrEmpty(state.BountyFactionId)
                    && !string.IsNullOrEmpty(factionId)
                    && factionId.Equals(state.BountyFactionId, StringComparison.OrdinalIgnoreCase))
                {
                    int mult = state.GetMultiplier("gold_contract_killer");
                    int req = Mathf.Clamp(Mathf.RoundToInt(value * 0.25f * (mult > 1 ? 1.5f : 1f)), 1, 200);
                    int bonus = TradeBonusGuard.GrantCappedBonus(store, "gold_contract_killer", req);
                    if (bonus > 0 && HextechUI.Instance != null)
                        HextechUI.Instance.ShowToast(HextechLoc.T("契约杀手赏金", "Contract Killer Bounty"),
                            HextechLoc.T($"今日悬赏派系交易达成 +{bonus}¢", $"Marked faction deal +{bonus}¢"),
                            new Color(0.92f, 0.78f, 0.45f));
                }

                // [奇遇] 黑市自由港：黑市交易额外 +10%
                if (isPlayerSold && state.PortalId == "portal_free_port" && isBlackMarket)
                {
                    TradeBonusGuard.GrantCappedBonus(store, "portal_free_port", Mathf.Clamp(Mathf.RoundToInt(value * 0.10f), 1, 150));
                }

                // [觉醒] 黑市新兵觉醒后：黑市/改标额外 +20%
                if (isPlayerSold && state.IsAwakened("quest_blackmarket_broker") && gameItem != null
                    && (isBlackMarket || VendingMachineHelper.IsMislabelled(gameItem)))
                {
                    TradeBonusGuard.GrantCappedBonus(store, "quest_blackmarket_broker", Mathf.Clamp(Mathf.RoundToInt(value * 0.20f), 1, 220));
                }

                // [金] 灰色仓储：黑市/违禁交易自动存入 20% 价值到暗格洗白（上限 2 * 周租金）
                if (isPlayerSold && state.Has("gold_gray_vault") && gameItem != null
                    && (isBlackMarket || VendingMachineHelper.IsMislabelled(gameItem)))
                {
                    int vaultCap = Mathf.Clamp(store.rentValue * 2, 300, 1600);
                    int deposit = Mathf.Clamp(Mathf.RoundToInt(value * 0.20f), 1, 180);
                    if (state.GrayVaultStoredValue < vaultCap)
                    {
                        int add = Math.Min(deposit, vaultCap - state.GrayVaultStoredValue);
                        state.GrayVaultStoredValue += add;
                        state.RecordStat("gold_gray_vault", 0);
                    }
                }

                // [事件] 周期性 3 日行情异动加成
                if (isPlayerSold && state.ActiveMarketEvent != 0 && gameItem != null)
                {
                    bool isGunOrAmmo = gameItem.IsGameItemType("GUN") || GunHelper.HasGunInside(gameItem) || AmmoBoxHelper.IsAmmoBox(gameItem);
                    if (state.ActiveMarketEvent == 1 && isGunOrAmmo) // 海盗围城
                        TradeBonusGuard.GrantCappedBonus(store, "market_pirate", Mathf.Clamp(Mathf.RoundToInt(value * 0.30f), 1, 250));
                    else if (state.ActiveMarketEvent == 2 && (gameItem.IsGameItemType("DRINK") || gameItem.IsGameItemType("MATERIAL") || gameItem.IsTag("CRAFTED_TAG"))) // 能源危机
                        TradeBonusGuard.GrantCappedBonus(store, "market_energy", Mathf.Clamp(Mathf.RoundToInt(value * 0.35f), 1, 250));
                    else if (state.ActiveMarketEvent == 3 && value >= 180) // 古董鉴赏周
                        TradeBonusGuard.GrantCappedBonus(store, "market_antique", Mathf.Clamp(Mathf.RoundToInt(value * 0.15f), 1, 200));
                }

                if (isPlayerSold && gameItem != null)
                {
                    bool isGun = gameItem.IsGameItemType("GUN") || GunHelper.HasGunInside(gameItem);
                    bool isAmmoBox = AmmoBoxHelper.IsAmmoBox(gameItem);

                    // [奇遇] 废土淘金热：废料出售额外 +15%
                    if (state.PortalId == "portal_gold_rush" && (gameItem.IsGameItemType("SCRAP") || gameItem.IsGameItemType("JUNK")))
                    {
                        TradeBonusGuard.GrantCappedBonus(store, "portal_gold_rush", Mathf.Clamp(Mathf.RoundToInt(value * 0.15f), 1, 120));
                    }

                    // [觉醒] 拾荒学徒觉醒后：废料出售额外 +30%
                    if (state.IsAwakened("quest_wasteland_king") && (gameItem.IsGameItemType("SCRAP") || gameItem.IsGameItemType("JUNK")))
                    {
                        TradeBonusGuard.GrantCappedBonus(store, "quest_wasteland_king", Mathf.Clamp(Mathf.RoundToInt(value * 0.30f), 1, 180));
                    }

                    // [觉醒] 弹药匠人：初始枪械/弹盒 +10%，觉醒后 +20%，并推进计数
                    if ((isGun || isAmmoBox) && state.Has("quest_arms_tycoon"))
                    {
                        float rate = state.IsAwakened("quest_arms_tycoon") ? 0.20f : 0.10f;
                        TradeBonusGuard.GrantCappedBonus(store, "quest_arms_tycoon", Mathf.Clamp(Mathf.RoundToInt(value * rate), 1, 240));
                        HextechQuests.Advance("quest_arms_tycoon", 1);
                    }

                    // [金] 军工匠人：枪械售出/定制交付额外 +20%
                    if (isGun && state.Has("gold_gunsmith_artisan"))
                    {
                        int mult = state.GetMultiplier("gold_gunsmith_artisan");
                        int req = Mathf.Clamp(Mathf.RoundToInt(value * 0.20f * (mult > 1 ? 1.5f : 1f)), 1, 350);
                        TradeBonusGuard.GrantCappedBonus(store, "gold_gunsmith_artisan", req);
                    }

                    // [金] 弹盒魔术师：合规满装弹药盒额外 +15% 售价
                    bool accurateAmmo = isAmmoBox && AmmoBoxHelper.IsPackageAccurate(gameItem);
                    if (accurateAmmo && state.Has("gold_ammo_magician"))
                    {
                        TradeBonusGuard.GrantCappedBonus(store, "gold_ammo_magician", Mathf.Clamp(Mathf.RoundToInt(value * 0.15f), 1, 180));
                    }

                    // [彩] 战争之王：卖出 >=100¢ 枪械或弹盒时 25%（军火教父联动满装 40%）掉战利品，每日上限 2 次！
                    if ((isGun || isAmmoBox) && value >= 100 && state.Has("prismatic_lord_of_war"))
                    {
                        if (state.LordOfWarDropDay != today)
                        {
                            state.LordOfWarDropDay = today;
                            state.LordOfWarDropsToday = 0;
                        }
                        float dropChance = (accurateAmmo && HextechSynergy.IsComboActive(state, "combo_arms_godfather")) ? 0.40f : 0.25f;
                        if (state.LordOfWarDropsToday < 2 && UnityEngine.Random.value < dropChance)
                        {
                            GameItem bonusDrop = ScavHelper.SpawnDumpingGroundLoot();
                            if (bonusDrop != null)
                            {
                                state.LordOfWarDropsToday++;
                                HextechItems.DeliverExistingOrQueue(bonusDrop, true, true);
                                state.RecordStat("prismatic_lord_of_war", 0);
                                if (HextechUI.Instance != null)
                                    HextechUI.Instance.ShowToast(HextechLoc.T("战争之王补给", "Lord of War Drop"),
                                        HextechLoc.T($"额外掉落：{bonusDrop.GetDisplayName(true)}（今日 {state.LordOfWarDropsToday}/2）",
                                            $"Bonus drop: {bonusDrop.GetDisplayName(true)} ({state.LordOfWarDropsToday}/2 today)"),
                                        new Color(0.77f, 0.48f, 0.98f));
                            }
                        }
                    }
                }

                // v2.2.0 通知每周租约与势力委托推进进度
                bool accurate = originalValue > 0 && (Mathf.Abs(value - originalValue) / (float)originalValue) <= 0.12f;
                HextechWeeklyContracts.OnTradeCompleted(value, TradeBonusGuard.GetCurrentPaid(), accurate, isBlackMarket, isPlayerSold);
            }
            catch (Exception ex) { HextechLog.Error("V11TradeEffectsPatch failed.", ex); }
        }
    }

    // 4. [奇遇] 黄金年代 (+10% 线性房租) + [彩] 恶魔当票 (+15% 线性房租，彻底修复指数复利爆炸) + [彩] 浮动租约
    [HarmonyPatch(typeof(PlayerStore), "RentIncrease")]
    [HarmonyPriority(Priority.Low)]
    internal static class V11RentModifiersPatch
    {
        private static void Prefix(PlayerStore __instance, out int __state)
        {
            __state = __instance == null ? 0 : __instance.rentValue;
        }

        private static void Postfix(PlayerStore __instance, int __state)
        {
            try
            {
                HextechState state = HextechState.Current;
                if (__instance == null || state == null) return;

                int rawDelta = Math.Max(0, __instance.rentValue - __state);
                if (state.BaseRentWithoutMod <= 0) state.BaseRentWithoutMod = Math.Max(__state, __instance.rentValue);

                // [彩] 浮动租约：选项 1 锁定本周不涨租
                if (state.LeaseContractType == 1)
                {
                    __instance.rentValue = __state;
                    state.LeaseContractType = 0;
                    if (HextechUI.Instance != null)
                        HextechUI.Instance.ShowToast(HextechLoc.T("浮动租约生效", "Floating Lease Triggered"),
                            HextechLoc.T("已锁定本周房租不上涨！", "Weekly rent increase frozen!"),
                            new Color(0.32f, 0.88f, 0.72f));
                    return;
                }

                state.BaseRentWithoutMod += rawDelta;

                // 线性倍率（不再每周滚乘复利！）
                float linearMult = 1f;
                if (state.PortalId == "portal_golden_age") linearMult += 0.10f;
                if (state.DevilPawnStacks > 0) linearMult += 0.15f * state.DevilPawnStacks;
                if (state.LeaseContractType == 2) // 减租 20%
                {
                    linearMult = Math.Max(0.70f, linearMult - 0.20f);
                    state.LeaseContractType = 0;
                }
                if (state.SlotRentDiscountPending) // 老虎机 777 头奖减租 30%
                {
                    linearMult = Math.Max(0.55f, linearMult - 0.30f);
                    state.SlotRentDiscountPending = false;
                }

                int finalRent = Mathf.RoundToInt(state.BaseRentWithoutMod * linearMult);
                if (HextechLandlord.IsActive(state, "ll_actuary"))
                {
                    int cap = state.LandlordDowngraded ? 60 : 150;
                    float r = state.LandlordDowngraded ? 0.05f : 0.10f;
                    finalRent += Math.Min(cap, Mathf.RoundToInt(finalRent * r));
                }
                __instance.rentValue = finalRent;
                // v2.2.0 交租周期结束：自动封档本周海克斯财报并开启下一周租约
                HextechWeeklyContracts.SettleWeekAndBuildReport(state, StoreStation.GetDayCounter());
            }
            catch (Exception ex) { HextechLog.Error("V11RentModifiersPatch failed.", ex); }
        }
    }

    // 5. 水电服务费修正（含能源危机 +40%、藏品/锻造器减免、总减免底线 50%，不祥契约 <200¢ 免电费）
    [HarmonyPatch(typeof(PlayerStore), "UpdateServiceCost")]
    [HarmonyPriority(Priority.Low)]
    internal static class V11ServiceCostPatch
    {
        private static void Postfix(PlayerStore __instance)
        {
            try
            {
                HextechState state = HextechState.Current;
                if (__instance == null || __instance.storeService == null || state == null) return;
                RelicBonusSummary relics = HextechItems.GetActiveRelicBonuses();
                bool freePower = state.Has("prismatic_ominous_pact") && __instance.playerCash < 200;

                foreach (StoreService service in __instance.storeService)
                {
                    if (service == null || service.id != "POWER_SERVICE") continue;
                    if (freePower)
                    {
                        service.cost = 0;
                        continue;
                    }
                    float factor = 1f - relics.PowerCostReduction - state.AnvilPowerReduction;
                    if (state.PortalId == "portal_gold_rush") factor += 0.10f;
                    if (state.ActiveMarketEvent == 2) factor += 0.40f; // 能源危机
                    if (HextechLandlord.IsActive(state, "ll_power_cap")) factor += state.LandlordDowngraded ? 0.10f : 0.25f;
                    int today = StoreStation.GetDayCounter();
                    if (state.OverloadPowerEndDay >= today)
                        service.cost = Math.Max(0, Mathf.RoundToInt(service.cost * 2.0f)); // 海克斯核心过载：2 天电费翻倍
                    else
                        service.cost = Math.Max(0, Mathf.RoundToInt(service.cost * Mathf.Clamp(factor, 0.50f, 1.50f)));
                }
            }
            catch (Exception ex) { HextechLog.Error("V11ServiceCostPatch failed.", ex); }
        }
    }

    // 6. [奇遇] 废土淘金热 (+1 拾荒次数) + [觉醒] 拾荒学徒推进
    [HarmonyPatch(typeof(ScavHelper), "GetMaxScavAttempts")]
    [HarmonyPriority(Priority.Low)]
    internal static class V11PortalScavAttemptsPatch
    {
        private static void Postfix(ref int __result)
        {
            try
            {
                if (HextechState.Current != null && HextechState.Current.PortalId == "portal_gold_rush")
                    __result += 1;
            }
            catch { }
        }
    }

    // 仅在玩家真正外出拾荒并消耗拾荒次数时（RunStats.OnScavengeAttempt）推进进度与收取房东拾荒税，绝不误触！
    [HarmonyPatch(typeof(RunStats), "OnScavengeAttempt")]
    [HarmonyPriority(Priority.Low)]
    internal static class QuestWastelandScavProgressPatch
    {
        private static int lastFrame = -1;
        private static void Postfix()
        {
            try
            {
                if (Time.frameCount == lastFrame) return;
                lastFrame = Time.frameCount;
                HextechState state = HextechState.Current;
                HextechWeeklyContracts.OnScavengeRun();
                if (HextechLandlord.IsActive(state, "ll_scav_tax") && PlayerStore.HasInstance)
                {
                    int toll = state.LandlordDowngraded ? 10 : 25;
                    PlayerStore.Instance.playerCash -= toll;
                }
                if (state != null && state.Has("quest_wasteland_king") && !state.IsAwakened("quest_wasteland_king"))
                    HextechQuests.Advance("quest_wasteland_king", 1);
            }
            catch { }
        }
    }

    // 7. 犯罪证据减免：黑市自由港 (-35%) + 稀世藏品加密账本 (-12%) + 觉醒黑市新兵 (-15%)
    [HarmonyPatch(typeof(SecData), "CommitCrime")]
    [HarmonyPriority(Priority.Low)]
    internal static class V11CrimeModifiersPatch
    {
        private static void Prefix(ref int amount)
        {
            try
            {
                HextechState state = HextechState.Current;
                if (amount <= 0 || state == null) return;
                float factor = 1f - HextechItems.GetActiveRelicBonuses().CrimeReduction;
                if (state.PortalId == "portal_free_port") factor -= 0.35f;
                if (state.Has("quest_blackmarket_broker")) factor -= 0.15f;
                amount = Mathf.Max(1, Mathf.RoundToInt(amount * Mathf.Clamp(factor, 0.35f, 1f)));
            }
            catch { }
        }
    }

    // 8. 治安罚款修正：黑市自由港 (+25%) + 灰色仓储 (-35%) + 4 级彩绊【空间站暗皇】(-75%) + 觉醒黑市新兵零罚款计数
    [HarmonyPatch(typeof(SecData), "GetFineValue")]
    [HarmonyPriority(Priority.Low)]
    internal static class V11FreePortFinePatch
    {
        private static int lastCleanFrame = -1;

        private static void Postfix(ref int __result)
        {
            try
            {
                HextechState state = HextechState.Current;
                if (state == null) return;
                if (__result == 0 && Time.frameCount != lastCleanFrame && state.Has("quest_blackmarket_broker") && !state.IsAwakened("quest_blackmarket_broker"))
                {
                    lastCleanFrame = Time.frameCount;
                    HextechQuests.Advance("quest_blackmarket_broker", 1);
                }
                if (__result <= 0) return;

                float mult = 1f;
                if (state.PortalId == "portal_free_port") mult += 0.25f;
                if (HextechLandlord.IsActive(state, "ll_raid_watch")) mult += state.LandlordDowngraded ? 0.15f : 0.35f;
                if (state.Has("gold_gray_vault")) mult -= 0.35f;
                if (HextechSynergy.IsTier4Active(state, "syn_blackmarket")) mult = Math.Min(mult, 0.25f);
                __result = Mathf.Max(0, Mathf.RoundToInt(__result * Mathf.Clamp(mult, 0.25f, 1.35f)));
            }
            catch { }
        }
    }

    // 9. 稀世藏品「黄金算盘芯片」+ 锻造器砍价加成 + [彩] 不祥契约低现金砍价加成
    [HarmonyPatch(typeof(BargainUIManager), "GetBargainSuccessChance")]
    [HarmonyPriority(Priority.Low)]
    internal static class V11BargainModifiersPatch
    {
        private static void Postfix(ref int __result)
        {
            try
            {
                HextechState state = HextechState.Current;
                if (state == null) return;
                int bonus = HextechItems.GetActiveRelicBonuses().BargainBonus + state.AnvilBargainBonus;
                if (state.Has("prismatic_ominous_pact") && PlayerStore.HasInstance)
                {
                    float poverty = Mathf.Clamp01((800f - PlayerStore.Instance.playerCash) / 1000f);
                    bonus += Mathf.RoundToInt(20f * poverty);
                }
                if (bonus > 0) __result = Mathf.Clamp(__result + bonus, 0, 100);
            }
            catch { }
        }
    }

    // 10. 每日开局结算：金契津贴 + 契约杀手 + 收藏家 + 锻造器 + 灰色仓储洗白 + 4级彩绊每日福利 + 市场事件
    [HarmonyPatch(typeof(PlayerStore), "BeginDay")]
    [HarmonyPriority(Priority.Low)]
    internal static class V11DailyItemsAndBountyPatch
    {
        private static readonly string[] Factions = { "FACTION_LOWER_LEVEL", "FACTION_UPPER_LEVEL", "FACTION_BLACK_MARKET", "FACTION_SECURITY", "FACTION_REVOLUTION" };

        private static void Postfix(PlayerStore __instance)
        {
            try
            {
                HextechState state = HextechState.Current;
                if (__instance == null || state == null) return;
                int day = StoreStation.Instance == null ? 0 : Mathf.Max(0, StoreStation.Instance.dayCounter);
                if (day < 1) return;

                // 稀世藏品「初代空间站金契」每日 +25¢ 津贴
                int allowance = HextechItems.GetActiveRelicBonuses().DailyAllowance;
                if (allowance > 0) __instance.playerCash += allowance;

                // 4 级彩绊【黄金时代·终章】：每日额外 +50¢ 红利
                if (HextechSynergy.IsTier4Active(state, "syn_gambler"))
                {
                    __instance.playerCash += 50;
                    state.RecordStat("syn_gambler", 50);
                }

                // 房东海克斯【庄家坐镇】：每日场地费 30¢（降级 10¢）
                if (HextechLandlord.IsActive(state, "ll_house_edge"))
                {
                    int fee = state.LandlordDowngraded ? 10 : 30;
                    __instance.playerCash -= fee;
                }

                // 4 级彩绊【废土领主】：每日晨间保底送 1 件废土战利品（走安全空投绝不丢件）
                if (HextechSynergy.IsTier4Active(state, "syn_scavenge"))
                {
                    GameItem loot = ScavHelper.SpawnDumpingGroundLoot();
                    if (loot != null) HextechItems.DeliverExistingOrQueue(loot, true, true);
                }

                // [金] 灰色仓储：每日自动洗白 25% 暗格价值吐出洁净现金
                if (state.Has("gold_gray_vault") && state.GrayVaultStoredValue > 0)
                {
                    int payout = Math.Max(10, Mathf.RoundToInt(state.GrayVaultStoredValue * 0.25f));
                    payout = Math.Min(payout, state.GrayVaultStoredValue);
                    state.GrayVaultStoredValue -= payout;
                    __instance.playerCash += payout;
                    state.RecordStat("gold_gray_vault", payout);
                    if (HextechUI.Instance != null)
                        HextechUI.Instance.ShowToast(HextechLoc.T("灰色仓储 · 洗白入账", "Gray Vault Laundered"),
                            HextechLoc.T($"暗格资金洗白 +{payout}¢（剩余 {state.GrayVaultStoredValue}¢）", $"Clean payout +{payout}¢ ({state.GrayVaultStoredValue}¢ left)"),
                            new Color(0.76f, 0.55f, 0.96f));
                }

                // [金] 契约杀手：每日刷新随机悬赏派系
                if (state.Has("gold_contract_killer") && state.BountyDay != day)
                {
                    state.BountyDay = day;
                    state.BountyFactionId = Factions[UnityEngine.Random.Range(0, Factions.Length)];
                    string fName = StoreReputation.GetFactionNameByID(state.BountyFactionId);
                    if (HextechUI.Instance != null)
                        HextechUI.Instance.ShowToast(HextechLoc.T("契约杀手 · 今日悬赏", "Contract Killer Target"),
                            HextechLoc.T($"今日悬赏目标：{fName}（交易 +25%）", $"Today's target: {fName} (+25% bounty)"),
                            new Color(0.92f, 0.78f, 0.45f));
                }

                // [银] 海克斯收藏家：每 5 天送 1 枚刷新币
                if (state.Has("silver_hextech_collector") && (state.LastCollectorGiftDay < 0 || day - state.LastCollectorGiftDay >= 5))
                {
                    state.LastCollectorGiftDay = day;
                    if (HextechItems.SpawnToShop(HextechItems.RerollCoin) != null)
                    {
                        state.RecordStat("silver_hextech_collector", 0);
                        if (HextechUI.Instance != null)
                            HextechUI.Instance.ShowToast(HextechLoc.T("海克斯收藏家", "Hextech Collector"),
                                HextechLoc.T("获得 1 枚「海克斯刷新币」！（已放至桌面）", "Gained 1 Hextech Reroll Coin!"),
                                new Color(0.70f, 0.84f, 0.93f));
                    }
                }

                // [彩] 财运锻造器：每 3 天送 1 个属性锻造器
                if (state.Has("prismatic_fortune_anvil") && state.AnvilStacks < 10 && (state.LastAnvilGiftDay < 0 || day - state.LastAnvilGiftDay >= 3))
                {
                    state.LastAnvilGiftDay = day;
                    if (HextechItems.SpawnToShop(HextechItems.StatAnvil) != null)
                    {
                        state.RecordStat("prismatic_fortune_anvil", 0);
                        if (HextechUI.Instance != null)
                            HextechUI.Instance.ShowToast(HextechLoc.T("财运锻造器", "Fortune Anvil"),
                                HextechLoc.T("获得 1 个「海克斯属性锻造器」！在 F8 面板使用", "Gained 1 Hextech Stat Anvil! Use in F8 panel."),
                                new Color(0.77f, 0.48f, 0.98f));
                    }
                }

                // 周期性空间站海克斯市场事件（神秘行商 / 3日行情）
                HextechMarketEvents.OnDayBegan(state, day);

                state.Save(__instance);
            }
            catch (Exception ex) { HextechLog.Error("V11DailyItemsAndBountyPatch failed.", ex); }
        }
    }

    // 11. 夜间打烊机器逻辑：[彩] 疯狂科学家 + 4 级彩绊【精密智造】（每夜自动免费修复 1 台受损机器）
    [HarmonyPatch(typeof(PlayerStore), "EndNight")]
    [HarmonyPriority(Priority.Low)]
    internal static class MadScientistNightPatch
    {
        private static void Postfix(PlayerStore __instance)
        {
            try
            {
                HextechState state = HextechState.Current;
                if (__instance == null || state == null) return;
                List<GameItem> all = __instance.FindAllItem();
                if (all == null) return;

                // 4 级彩绊【精密智造】：自动修复 1 台受损机器
                if (HextechSynergy.IsTier4Active(state, "syn_industry"))
                {
                    foreach (GameItem item in all)
                    {
                        if (item != null && item.IsTag("BROKEN_MACHINE_TAG"))
                        {
                            item.DisableTag("BROKEN_MACHINE_TAG", skipValidate: false);
                            if (HextechUI.Instance != null)
                                HextechUI.Instance.ShowToast(HextechLoc.T("精密智造 · 自动维修", "Precision Foundry"),
                                    HextechLoc.T($"已自动免费修复受损机器：{item.GetDisplayName(true)}", $"Auto-repaired: {item.GetDisplayName(true)}"),
                                    new Color(0.28f, 0.85f, 0.92f));
                            break;
                        }
                    }
                }

                if (!state.Has("prismatic_mad_scientist")) return;
                int finished = 0;
                foreach (GameItem item in all)
                {
                    if (item == null || !item.IsTag("PROGRESS_TYPE_MACHINE_TAG")) continue;
                    if (MachineProgressHelper.IsProgressTypeMachineFinished(item)) continue;
                    float roll = UnityEngine.Random.value;
                    if (roll < 0.40f)
                    {
                        MachineProgressHelper.FinishProgressTypeMachine(item);
                        finished++;
                    }
                    else if (roll < 0.50f)
                    {
                        MachineBrokenHelper.InitBrokenMachine(item);
                    }
                }
                if (finished > 0)
                {
                    state.RecordStat("prismatic_mad_scientist", 0);
                    if (HextechUI.Instance != null)
                        HextechUI.Instance.ShowToast(HextechLoc.T("疯狂科学家", "Mad Scientist"),
                            HextechLoc.T($"昨晚 {finished} 台机器超载瞬间完工！", $"{finished} machine(s) finished instantly overnight!"),
                            new Color(0.77f, 0.48f, 0.98f));
                }
            }
            catch (Exception ex) { HextechLog.Error("MadScientistNightPatch failed.", ex); }
        }
    }
}
