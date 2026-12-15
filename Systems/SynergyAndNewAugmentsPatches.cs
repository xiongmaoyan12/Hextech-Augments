using System;
using System.Collections.Generic;
using HarmonyLib;
using UnityEngine;

namespace DeepSpaceHextech
{
    // 【废土拾荒王】羁绊：每日拾荒次数 +1，且拾荒受伤概率降低 50%
    [HarmonyPatch(typeof(ScavHelper), "GetMaxScavAttempts")]
    [HarmonyPriority(Priority.Low)]
    internal static class ScavengeSynergyAttemptsPatch
    {
        private static void Postfix(ref int __result)
        {
            try
            {
                if (HextechSynergy.IsActive("syn_scavenge"))
                {
                    __result += 1;
                }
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

    // [彩] 赛博信用透支：允许现金透支至 -2000¢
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
                int limit = HextechBalanceConfig.Current.CyberOverdraftLimit;
                if (__instance.playerCash + limit >= price)
                {
                    __result = true;
                }
            }
            catch (Exception ex) { HextechLog.Error("CyberOverdraftCanPayPatch failed.", ex); }
        }
    }

    // [彩] 赛博信用透支每日负余额利息 + 实时 Toast 提醒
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
                    int fee = Mathf.Max(5, Mathf.RoundToInt(debt * HextechBalanceConfig.Current.CyberOverdraftDailyInterest));
                    __instance.playerCash -= fee;
                    if (HextechState.Current != null) HextechState.Current.RecordStat("prismatic_cyber_overdraft", -fee);
                    if (HextechUI.Instance != null)
                        HextechUI.Instance.ShowToast("赛博信用透支", $"当前透支 {debt}¢，扣除今日利息 -{fee}¢", new Color(1f, 0.72f, 0.22f));
                }
            }
            catch (Exception ex) { HextechLog.Error("OverdraftDailyInterestPatch failed.", ex); }
        }
    }

    // 【黑市霸主】羁绊：改标/黑市交易额外 +15% 利润 + 【鉴宝宗师】精准交易额外 +2 派系声望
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

                if (HextechSynergy.IsActive("syn_appraisal") && originalValue > 0 && !string.IsNullOrEmpty(factionId))
                {
                    float diff = Mathf.Abs(value - originalValue) / (float)originalValue;
                    if (diff <= 0.12f)
                    {
                        StoreReputation.ModReputation(factionId, 2, false);
                    }
                }

                if (isPlayerSold && HextechSynergy.IsActive("syn_blackmarket") && gameItem != null)
                {
                    bool isBlackOrFake = VendingMachineHelper.IsMislabelled(gameItem)
                        || (!string.IsNullOrEmpty(factionId) && factionId.IndexOf("BM", StringComparison.OrdinalIgnoreCase) >= 0);
                    if (isBlackOrFake)
                    {
                        int bonus = Mathf.Clamp(Mathf.RoundToInt(value * 0.15f), 5, 200);
                        store.playerCash += bonus;
                        if (HextechUI.Instance != null)
                            HextechUI.Instance.ShowToast("羁绊 · 黑市霸主", $"黑市/改标额外收益 +{bonus}¢", new Color(0.82f, 0.45f, 1f));
                    }
                }
            }
            catch (Exception ex) { HextechLog.Error("SynergyTradeBonusPatch failed.", ex); }
        }
    }
}
