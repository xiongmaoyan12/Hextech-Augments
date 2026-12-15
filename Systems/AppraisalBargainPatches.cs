using System;
using HarmonyLib;
using UnityEngine;

namespace DeepSpaceHextech
{
    // [彩] 全知义眼：直接在鉴定/物品 Tooltip 显示真实价值与真伪
    [HarmonyPatch(typeof(AppraisalHelper), "CreateAppraisalTooltip")]
    [HarmonyPriority(Priority.Low)]
    internal static class AllSeeingEyeTooltipPatch
    {
        private static void Postfix(RichTextBuilder builder, GameItem item)
        {
            try
            {
                if (builder == null || item == null) return;
                if (!HextechEffects.Has("prismatic_all_seeing_eye")) return;

                int trueValue = AppraisalHelper.GetCorrectBaseValue(item);
                bool isMislabelled = VendingMachineHelper.IsMislabelled(item);
                string status = isMislabelled ? "疑似改标/赝品" : "真品/正常标签";
                builder.AddLine($"[全知义眼] 真实估值: {trueValue} | 状态: {status}", ignoreEmpty: true, RenderHandler.ColorPalette.LightOrange);
            }
            catch (Exception ex)
            {
                HextechLog.Error("AllSeeingEyeTooltipPatch failed.", ex);
            }
        }
    }

    // [金] 砍价大师：提升砍价/压价成功率，降低顾客离开概率
    [HarmonyPatch(typeof(BargainUIManager), "GetBargainSuccessChance")]
    [HarmonyPriority(Priority.Low)]
    internal static class BargainSuccessChancePatch
    {
        private static void Postfix(BargainType type, int percent, ref int __result)
        {
            try
            {
                __result = HextechEffects.ModifyBargainSuccessChance(type, percent, __result);
            }
            catch (Exception ex)
            {
                HextechLog.Error("BargainSuccessChancePatch failed.", ex);
            }
        }
    }

    [HarmonyPatch(typeof(BargainUIManager), "GetBargainLeaveChance")]
    [HarmonyPriority(Priority.Low)]
    internal static class BargainLeaveChancePatch
    {
        private static void Postfix(ref int __result)
        {
            try
            {
                if (!HextechEffects.Has("gold_master_haggler")) return;
                __result = Mathf.Clamp(Mathf.RoundToInt(__result * 0.55f), 0, 100);
            }
            catch (Exception ex)
            {
                HextechLog.Error("BargainLeaveChancePatch failed.", ex);
            }
        }
    }

    // [银] 火眼金睛 + [金] 鉴宝分红 + [银] 开门红 + [彩] 空间站教父
    [HarmonyPatch(typeof(StoreReputation), "OnItemTraded")]
    [HarmonyPriority(Priority.Low)]
    internal static class OnItemTradedHextechPatch
    {
        private static int lastFirstBloodDay = -1;

        private static void Postfix(string factionId, int value, int originalValue, StoreClient storeClient, bool isPlayerSold, GameItem gameItem)
        {
            try
            {
                PlayerStore store = PlayerStore.Instance;
                if (store == null || value <= 0) return;

                int today = StoreStation.Instance == null ? 0 : Mathf.Max(0, StoreStation.Instance.dayCounter);

                // [银] 火眼金睛 + [金] 鉴宝分红：精准估价/交易触发 10% 额外现金分红
                if (originalValue > 0 && HextechEffects.Has("gold_appraisal_dividend"))
                {
                    float diffRatio = Mathf.Abs(value - originalValue) / (float)originalValue;
                    float perfectThreshold = HextechEffects.Has("silver_eagle_eye") ? 0.12f : 0.08f;
                    if (diffRatio <= perfectThreshold)
                    {
                        int mult = HextechState.Current != null ? Math.Max(1, HextechState.Current.GetMultiplier("gold_appraisal_dividend")) : 1;
                        float factor = mult > 1 ? 1.75f : 1f;
                        int bonus = Mathf.Clamp(Mathf.RoundToInt(originalValue * HextechBalanceConfig.Current.AppraisalDividendRate * factor), 5, 300);
                        store.playerCash += bonus;
                        if (HextechState.Current != null) HextechState.Current.RecordStat("gold_appraisal_dividend", bonus);
                        if (HextechUI.Instance != null)
                            HextechUI.Instance.ShowToast("鉴宝分红", $"精准交易触发分红 +{bonus}¢", new Color(1f, 0.77f, 0.28f));
                    }
                }

                // [银] 开门红：每天第一位顾客成交利润 +20%
                if (HextechEffects.Has("silver_first_blood") && lastFirstBloodDay != today)
                {
                    lastFirstBloodDay = today;
                    int mult = HextechState.Current != null ? Math.Max(1, HextechState.Current.GetMultiplier("silver_first_blood")) : 1;
                    float factor = mult > 1 ? 1.75f : 1f;
                    int bonus = Mathf.Clamp(Mathf.RoundToInt(value * HextechBalanceConfig.Current.FirstBloodBonus * factor), 5, 250);
                    store.playerCash += bonus;
                    if (HextechState.Current != null) HextechState.Current.RecordStat("silver_first_blood", bonus);
                    if (HextechUI.Instance != null)
                        HextechUI.Instance.ShowToast("开门红", $"今日首位顾客成交，额外利润 +{bonus}¢", new Color(0.18f, 0.92f, 0.88f));
                }

                // [彩] 空间站教父：黑市交易按当前犯罪证据提高出价（最高 +40%）
                if (isPlayerSold && HextechEffects.Has("prismatic_station_godfather") && store.secData != null)
                {
                    if (!string.IsNullOrEmpty(factionId) && factionId.IndexOf("BM", StringComparison.OrdinalIgnoreCase) >= 0)
                    {
                        int crime = store.secData.GetTotalCrimeValue();
                        float ratio = Mathf.Clamp(crime / 2500f, 0.05f, 0.40f);
                        int bonus = Mathf.Clamp(Mathf.RoundToInt(value * ratio), 5, 350);
                        store.playerCash += bonus;
                        if (HextechState.Current != null) HextechState.Current.RecordStat("prismatic_station_godfather", bonus);
                        if (HextechUI.Instance != null)
                            HextechUI.Instance.ShowToast("空间站教父", $"黑市威望溢价 +{bonus}¢", new Color(0.82f, 0.45f, 1f));
                    }
                }
            }
            catch (Exception ex)
            {
                HextechLog.Error("OnItemTradedHextechPatch failed.", ex);
            }
        }
    }
}
