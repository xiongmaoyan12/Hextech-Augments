using System;
using System.Collections.Generic;
using HarmonyLib;
using UnityEngine;

namespace DeepSpaceHextech
{
    /// <summary>
    /// v1.1.0 全部新增机制挂钩：枪匠造子弹 4 卡、LOL 海斗 5 卡、高风险整活 3 卡、5 大开局奇遇、6 件稀世藏品光环。
    /// 全部采用非破坏性 Postfix / Priority.Low，保证多 Mod 零冲突。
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

    // 3. [彩] 珠光护手（商业暴击）+ [金] 军工匠人 + [金] 弹盒魔术师满装加价 + [彩] 战争之王 + [彩] 不祥契约 + [金] 契约杀手 + [奇遇] 黑市自由港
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

                // [彩] 珠光护手：25% 触发商业暴击（利润 ×1.5，额外收益封顶 +400¢）
                if (isPlayerSold && state.Has("prismatic_jeweled_gauntlet") && UnityEngine.Random.value < 0.25f)
                {
                    int critBonus = Mathf.Clamp(Mathf.RoundToInt(value * 0.50f), 10, 400);
                    store.playerCash += critBonus;
                    state.RecordStat("prismatic_jeweled_gauntlet", critBonus);
                    HextechAudio.Play(HextechSfx.PandoraGain);
                    if (HextechUI.Instance != null)
                        HextechUI.Instance.ShowToast(HextechLoc.T("★ 珠光护手 · 商业暴击！", "★ Jeweled Gauntlet CRIT!"),
                            HextechLoc.T($"本笔交易触发 1.5x 暴击，额外 +{critBonus}¢", $"1.5x Trade Crit: +{critBonus}¢"),
                            new Color(0.77f, 0.48f, 0.98f));
                }

                // [彩] 不祥契约：现金越少（含透支），交易利润越高（最高 +35%，单笔封顶 +300¢）
                if (isPlayerSold && state.Has("prismatic_ominous_pact"))
                {
                    float poverty = Mathf.Clamp01((800f - store.playerCash) / 1000f);
                    if (poverty > 0.05f)
                    {
                        int bonus = Mathf.Clamp(Mathf.RoundToInt(value * 0.35f * poverty), 5, 300);
                        store.playerCash += bonus;
                        state.RecordStat("prismatic_ominous_pact", bonus);
                    }
                }

                // [金] 契约杀手：每日随机悬赏派系额外 +25% 赏金（封顶 +200¢）
                if (state.Has("gold_contract_killer") && !string.IsNullOrEmpty(state.BountyFactionId)
                    && !string.IsNullOrEmpty(factionId)
                    && factionId.Equals(state.BountyFactionId, StringComparison.OrdinalIgnoreCase))
                {
                    int mult = state.GetMultiplier("gold_contract_killer");
                    int bonus = Mathf.Clamp(Mathf.RoundToInt(value * 0.25f * (mult > 1 ? 1.5f : 1f)), 5, 200);
                    store.playerCash += bonus;
                    state.RecordStat("gold_contract_killer", bonus);
                    if (HextechUI.Instance != null)
                        HextechUI.Instance.ShowToast(HextechLoc.T("契约杀手赏金", "Contract Killer Bounty"),
                            HextechLoc.T($"今日悬赏派系交易达成 +{bonus}¢", $"Marked faction deal +{bonus}¢"),
                            new Color(0.92f, 0.78f, 0.45f));
                }

                // [奇遇] 黑市自由港：黑市交易额外 +10%（封顶 +150¢）
                if (isPlayerSold && state.PortalId == "portal_free_port"
                    && !string.IsNullOrEmpty(factionId) && factionId.IndexOf("BM", StringComparison.OrdinalIgnoreCase) >= 0)
                {
                    store.playerCash += Mathf.Clamp(Mathf.RoundToInt(value * 0.10f), 5, 150);
                }

                if (isPlayerSold && gameItem != null)
                {
                    bool isGun = gameItem.IsGameItemType("GUN") || GunHelper.HasGunInside(gameItem);
                    bool isAmmoBox = AmmoBoxHelper.IsAmmoBox(gameItem);

                    // [金] 军工匠人：枪械售出/定制交付额外 +20%（封顶 +350¢）
                    if (isGun && state.Has("gold_gunsmith_artisan"))
                    {
                        int mult = state.GetMultiplier("gold_gunsmith_artisan");
                        int bonus = Mathf.Clamp(Mathf.RoundToInt(value * 0.20f * (mult > 1 ? 1.5f : 1f)), 10, 350);
                        store.playerCash += bonus;
                        state.RecordStat("gold_gunsmith_artisan", bonus);
                    }

                    // [金] 弹盒魔术师：合规满装弹药盒额外 +15% 售价（封顶 +180¢）
                    if (isAmmoBox && AmmoBoxHelper.IsPackageAccurate(gameItem) && state.Has("gold_ammo_magician"))
                    {
                        int bonus = Mathf.Clamp(Mathf.RoundToInt(value * 0.15f), 5, 180);
                        store.playerCash += bonus;
                        state.RecordStat("gold_ammo_magician", bonus);
                    }

                    // [彩] 战争之王：卖出枪械或弹药盒时 25% 概率额外掉出 1 份弹药/配件或战利品
                    if ((isGun || isAmmoBox) && state.Has("prismatic_lord_of_war") && UnityEngine.Random.value < 0.25f)
                    {
                        GameItem bonusDrop = ScavHelper.SpawnDumpingGroundLoot();
                        if (bonusDrop != null)
                        {
                            store.AddDirectSellingItemToTable(bonusDrop, isOwend: true);
                            state.RecordStat("prismatic_lord_of_war", 0);
                            if (HextechUI.Instance != null)
                                HextechUI.Instance.ShowToast(HextechLoc.T("战争之王补给", "Lord of War Drop"),
                                    HextechLoc.T($"额外掉落：{bonusDrop.GetDisplayName(true)}", $"Bonus drop: {bonusDrop.GetDisplayName(true)}"),
                                    new Color(0.77f, 0.48f, 0.98f));
                        }
                    }
                }
            }
            catch (Exception ex) { HextechLog.Error("V11TradeEffectsPatch failed.", ex); }
        }
    }

    // 4. [奇遇] 黄金年代 (+10% 房租) + [彩] 恶魔当票 (+15% 永久房租)
    [HarmonyPatch(typeof(PlayerStore), "RentIncrease")]
    [HarmonyPriority(Priority.Low)]
    internal static class V11RentModifiersPatch
    {
        private static void Postfix(PlayerStore __instance)
        {
            try
            {
                HextechState state = HextechState.Current;
                if (__instance == null || state == null) return;
                float mult = 1f;
                if (state.PortalId == "portal_golden_age") mult += 0.10f;
                if (state.DevilPawnStacks > 0) mult += 0.15f * state.DevilPawnStacks;
                if (mult > 1.001f)
                {
                    __instance.rentValue = Mathf.RoundToInt(__instance.rentValue * mult);
                }
            }
            catch (Exception ex) { HextechLog.Error("V11RentModifiersPatch failed.", ex); }
        }
    }

    // 5. [彩] 不祥契约 (<200¢ 免电费) + [奇遇] 废土淘金热 (+10% 电费) + 稀世藏品「海克斯核心晶体」(-5%) + 锻造器减电费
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
                    service.cost = Math.Max(0, Mathf.RoundToInt(service.cost * Mathf.Clamp(factor, 0.50f, 1.25f)));
                }
            }
            catch (Exception ex) { HextechLog.Error("V11ServiceCostPatch failed.", ex); }
        }
    }

    // 6. [奇遇] 废土淘金热 (+1 拾荒次数)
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

    // 7. [奇遇] 黑市自由港 (-35% 犯罪) + 稀世藏品「黑市加密账本」(-8% 犯罪)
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
                amount = Mathf.Max(1, Mathf.RoundToInt(amount * Mathf.Clamp(factor, 0.35f, 1f)));
            }
            catch { }
        }
    }

    // 8. [奇遇] 黑市自由港 (+25% 罚款)
    [HarmonyPatch(typeof(SecData), "GetFineValue")]
    [HarmonyPriority(Priority.Low)]
    internal static class V11FreePortFinePatch
    {
        private static void Postfix(ref int __result)
        {
            try
            {
                if (__result > 0 && HextechState.Current != null && HextechState.Current.PortalId == "portal_free_port")
                    __result = Mathf.RoundToInt(__result * 1.25f);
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

    // 10. 每日开局结算：稀世藏品「初代空间站金契」津贴 + [金] 契约杀手每日悬赏 + [银] 海克斯收藏家 + [彩] 财运锻造器周期派发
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
                state.Save(__instance);
            }
            catch (Exception ex) { HextechLog.Error("V11DailyItemsAndBountyPatch failed.", ex); }
        }
    }

    // 11. [彩] 疯狂科学家：每夜运行中的机器 40% 瞬间完工，10% 损坏
    [HarmonyPatch(typeof(PlayerStore), "EndNight")]
    [HarmonyPriority(Priority.Low)]
    internal static class MadScientistNightPatch
    {
        private static void Postfix(PlayerStore __instance)
        {
            try
            {
                HextechState state = HextechState.Current;
                if (__instance == null || state == null || !state.Has("prismatic_mad_scientist")) return;
                List<GameItem> all = __instance.FindAllItem();
                if (all == null) return;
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
