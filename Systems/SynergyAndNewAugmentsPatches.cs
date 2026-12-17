using System;
using System.Collections.Generic;
using HarmonyLib;
using UnityEngine;

namespace DeepSpaceHextech
{
    // 【废土拾荒王】羁绊：每日拾荒次数 +1，且拾荒受伤概率降低 50%；4 级彩绊【废土领主】免疫重伤
    [HarmonyPatch(typeof(ScavHelper), "GetMaxScavAttempts")]
    [HarmonyPriority(Priority.Low)]
    internal static class ScavengeSynergyAttemptsPatch
    {
        private static void Postfix(ref int __result)
        {
            try
            {
                if (HextechSynergy.IsActive("syn_scavenge")) __result += 1;
            }
            catch (Exception ex) { HextechLog.Error("ScavengeSynergyAttemptsPatch failed.", ex); }
        }
    }

    [HarmonyPatch(typeof(ScavHelper), "GetMinorWoundChance")]
    [HarmonyPriority(Priority.Low)]
    internal static class ScavengeSynergyMinorWoundPatch
    {
        private static void Postfix(ref float __result)
        {
            try
            {
                if (HextechSynergy.IsActive("syn_scavenge")) __result *= 0.5f;
            }
            catch (Exception ex) { HextechLog.Error("ScavengeSynergyMinorWoundPatch failed.", ex); }
        }
    }

    [HarmonyPatch(typeof(ScavHelper), "GetMajorWoundChance")]
    [HarmonyPriority(Priority.Low)]
    internal static class ScavengeSynergyMajorWoundPatch
    {
        private static void Postfix(ref float __result)
        {
            try
            {
                if (HextechSynergy.IsTier4Active("syn_scavenge"))
                {
                    __result = 0f;
                    return;
                }
                if (HextechSynergy.IsActive("syn_scavenge")) __result *= 0.5f;
            }
            catch (Exception ex) { HextechLog.Error("ScavengeSynergyMajorWoundPatch failed.", ex); }
        }
    }

    // [金] 基因突变师：水产/老鼠育种每日额外恢复健康并提升品质估值
    [HarmonyPatch(typeof(HusbandryHelper), "OnAnimalItemDayEnd")]
    [HarmonyPriority(Priority.Low)]
    internal static class GeneMutatorPatch
    {
        private static void Postfix(GameItem item)
        {
            try
            {
                if (item == null || !HextechEffects.Has("gold_gene_mutator")) return;
                if (HusbandryHelper.IsAnimalDead(item)) return;
                int mult = HextechState.Current != null ? Math.Max(1, HextechState.Current.GetMultiplier("gold_gene_mutator")) : 1;
                HusbandryHelper.ModifyHealth(item, 8f * mult);
                long oldVal = Math.Max(1L, item.unitValue);
                long bonus = Math.Min(40L, Math.Max(2L, (long)Mathf.RoundToInt(oldVal * 0.08f * (mult > 1 ? 1.5f : 1f))));
                item.SetValue(oldVal + bonus);
                if (HextechState.Current != null) HextechState.Current.RecordStat("gold_gene_mutator", (int)bonus);
            }
            catch (Exception ex) { HextechLog.Error("GeneMutatorPatch failed.", ex); }
        }
    }

    // [彩] 赛博信用透支：透支上限随房租成长 min(2000, max(600, 3 * rentValue))
    [HarmonyPatch(typeof(PlayerStore), "CanPay")]
    [HarmonyPriority(Priority.Low)]
    internal static class CyberOverdraftCanPayPatch
    {
        private static void Postfix(PlayerStore __instance, int price, ref bool __result)
        {
            try
            {
                if (__result || __instance == null) return;
                if (!HextechEffects.Has("prismatic_cyber_overdraft")) return;
                int cap = HextechBalanceConfig.Current.CyberOverdraftLimit;
                int limit = Mathf.Clamp(__instance.rentValue * 3, 600, cap);
                if (__instance.playerCash + limit >= price) __result = true;
            }
            catch (Exception ex) { HextechLog.Error("CyberOverdraftCanPayPatch failed.", ex); }
        }
    }

    // [彩] 赛博信用透支每日负余额利息（双卡联动【深渊资本】利息减半）
    [HarmonyPatch(typeof(PlayerStore), "BeginDay")]
    [HarmonyPriority(Priority.Low)]
    internal static class OverdraftDailyInterestPatch
    {
        private static void Postfix(PlayerStore __instance)
        {
            try
            {
                if (__instance == null || !HextechEffects.Has("prismatic_cyber_overdraft")) return;
                if (__instance.playerCash < 0)
                {
                    int debt = -__instance.playerCash;
                    float rate = HextechBalanceConfig.Current.CyberOverdraftDailyInterest;
                    if (HextechSynergy.IsComboActive("combo_abyss_capital")) rate *= 0.5f;
                    int fee = Mathf.Clamp(Mathf.RoundToInt(debt * rate), 5, 120);
                    __instance.playerCash -= fee;
                    if (HextechState.Current != null) HextechState.Current.RecordStat("prismatic_cyber_overdraft", -fee);
                    if (HextechUI.Instance != null)
                        HextechUI.Instance.ShowToast(HextechLoc.T("赛博信用透支", "Cyber Overdraft"),
                            HextechLoc.T($"当前透支 {debt}¢，扣除今日利息 -{fee}¢", $"Debt {debt}¢, daily interest -{fee}¢"),
                            new Color(1f, 0.72f, 0.22f));
                }
            }
            catch (Exception ex) { HextechLog.Error("OverdraftDailyInterestPatch failed.", ex); }
        }
    }

    // 【黑市霸主(2/4)】羁绊 + 【鉴宝宗师(2)】羁绊（接入 TradeBonusGuard 防拖上拖下刷钱）
    [HarmonyPatch(typeof(StoreReputation), "OnItemTraded")]
    [HarmonyPriority(Priority.Low)]
    internal static class SynergyTradeBonusPatch
    {
        private static void Postfix(string factionId, int value, int originalValue, bool isPlayerSold, GameItem gameItem)
        {
            try
            {
                if (!PlayerStore.HasInstance || value <= 0) return;
                PlayerStore store = PlayerStore.Instance;
                HextechState state = HextechState.Current;
                if (state == null) return;
                if (!TradeBonusGuard.BeginOrContinueTrade(gameItem, isPlayerSold, value)) return;

                if (isPlayerSold && HextechSynergy.IsActive(state, "syn_appraisal") && originalValue > 0 && !string.IsNullOrEmpty(factionId))
                {
                    float diff = Mathf.Abs(value - originalValue) / (float)originalValue;
                    if (diff <= 0.16f) StoreReputation.ModReputation(factionId, 2, false);
                }

                if (isPlayerSold && HextechSynergy.IsActive(state, "syn_blackmarket") && gameItem != null)
                {
                    bool isBlackOrFake = VendingMachineHelper.IsMislabelled(gameItem)
                        || (!string.IsNullOrEmpty(factionId) && factionId.IndexOf("BM", StringComparison.OrdinalIgnoreCase) >= 0);
                    if (isBlackOrFake)
                    {
                        float rate = HextechSynergy.IsTier4Active(state, "syn_blackmarket") ? 0.30f : 0.15f;
                        int req = Mathf.Clamp(Mathf.RoundToInt(value * rate), 1, 240);
                        int bonus = TradeBonusGuard.GrantCappedBonus(store, "syn_blackmarket", req);
                        if (bonus > 0 && HextechUI.Instance != null)
                            HextechUI.Instance.ShowToast(HextechLoc.T("羁绊 · 黑市霸主", "Synergy · Underworld"),
                                HextechLoc.T($"黑市/改标额外收益 +{bonus}¢", $"Illicit deal bonus +{bonus}¢"),
                                new Color(0.82f, 0.45f, 1f));
                    }
                }
            }
            catch (Exception ex) { HextechLog.Error("SynergyTradeBonusPatch failed.", ex); }
        }
    }
}
