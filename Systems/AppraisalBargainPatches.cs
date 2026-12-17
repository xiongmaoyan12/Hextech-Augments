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
                string status = isMislabelled
                    ? HextechLoc.T("疑似改标/赝品", "Mislabelled / Fake")
                    : HextechLoc.T("真品/正常标签", "Authentic / Normal");
                builder.AddLine(HextechLoc.T($"[全知义眼] 真实估值: {trueValue} | 状态: {status}", $"[All-Seeing Eye] True Value: {trueValue} | {status}"),
                    ignoreEmpty: true, RenderHandler.ColorPalette.LightOrange);
            }
            catch (Exception ex)
            {
                HextechLog.Error("AllSeeingEyeTooltipPatch failed.", ex);
            }
        }
    }

    // [金] 砍价大师：提升砍价/压价成功率，降低顾客离开概率；[事件] 古董鉴赏周降低耐心；[金] 差价账簿识破点可保底免离场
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
                HextechState state = HextechState.Current;
                if (state != null && state.ActiveMarketEvent == 3)
                    __result = Mathf.Clamp(__result + 12, 0, 100);
                if (HextechEffects.Has("gold_master_haggler"))
                    __result = Mathf.Clamp(Mathf.RoundToInt(__result * 0.55f), 0, 100);
            }
            catch (Exception ex)
            {
                HextechLog.Error("BargainLeaveChancePatch failed.", ex);
            }
        }
    }

    // [银] 火眼金睛 + [金] 鉴宝分红 + [银] 开门红 + [彩] 空间站教父 + [觉醒] 鉴宝学徒 + [金] 差价账簿
    [HarmonyPatch(typeof(StoreReputation), "OnItemTraded")]
    [HarmonyPriority(Priority.Low)]
    internal static class OnItemTradedHextechPatch
    {
        private static void Postfix(string factionId, int value, int originalValue, StoreClient storeClient, bool isPlayerSold, GameItem gameItem)
        {
            try
            {
                if (!PlayerStore.HasInstance || value <= 0) return;
                PlayerStore store = PlayerStore.Instance;
                HextechState state = HextechState.Current;
                if (state == null) return;

                // v2.0.0 统一防拖上拖下刷钱闸门 + 单笔交易总封顶
                if (!TradeBonusGuard.BeginOrContinueTrade(gameItem, isPlayerSold, value)) return;

                int today = StoreStation.GetDayCounter();

                // 计算精准交易容错阈值（火眼金睛 / 鉴宝宗师羁绊 / 觉醒鉴宝学徒）
                float perfectThreshold = 0.08f;
                if (state.Has("silver_eagle_eye")) perfectThreshold += 0.04f;
                if (HextechSynergy.IsActive(state, "syn_appraisal")) perfectThreshold += 0.04f;
                if (state.Has("quest_appraisal_master")) perfectThreshold += 0.04f;

                bool isAccurate = originalValue > 0 && (Mathf.Abs(value - originalValue) / (float)originalValue) <= perfectThreshold;

                // [觉醒] 鉴宝学徒：仅真实卖出精准成交推进觉醒进度；觉醒后额外 +12% 现金分红（彻底禁止买入阶段刷钱！）
                if (isPlayerSold && isAccurate && state.Has("quest_appraisal_master"))
                {
                    if (!state.IsAwakened("quest_appraisal_master"))
                    {
                        HextechQuests.Advance("quest_appraisal_master", 1);
                    }
                    else
                    {
                        int qBonus = TradeBonusGuard.GrantCappedBonus(store, "quest_appraisal_master", Mathf.Clamp(Mathf.RoundToInt(value * 0.12f), 1, 220));
                        if (qBonus > 0 && HextechUI.Instance != null)
                            HextechUI.Instance.ShowToast(HextechLoc.T("鉴宝宗师觉醒分红", "Master Appraiser Bonus"), $"+{qBonus}¢", new Color(0.95f, 0.80f, 0.35f));
                    }
                }

                // [银] 火眼金睛 + [金] 鉴宝分红：仅真实卖出精准估价成交触发 10% 额外现金分红
                if (isPlayerSold && isAccurate && state.Has("gold_appraisal_dividend"))
                {
                    int mult = Math.Max(1, state.GetMultiplier("gold_appraisal_dividend"));
                    float factor = mult > 1 ? 1.75f : 1f;
                    int req = Mathf.Clamp(Mathf.RoundToInt(originalValue * HextechBalanceConfig.Current.AppraisalDividendRate * factor), 1, 300);
                    int bonus = TradeBonusGuard.GrantCappedBonus(store, "gold_appraisal_dividend", req);
                    if (bonus > 0 && HextechUI.Instance != null)
                        HextechUI.Instance.ShowToast(HextechLoc.T("鉴宝分红", "Appraisal Dividend"),
                            HextechLoc.T($"精准交易触发分红 +{bonus}¢", $"Accurate deal bonus +{bonus}¢"),
                            new Color(1f, 0.77f, 0.28f));
                }

                // [银] 开门红：每天第一位顾客成交利润 +20%（仅限卖出，防买入刷钱）
                if (isPlayerSold && state.Has("silver_first_blood") && state.LastFirstBloodDay != today)
                {
                    state.LastFirstBloodDay = today;
                    int mult = Math.Max(1, state.GetMultiplier("silver_first_blood"));
                    float factor = mult > 1 ? 1.75f : 1f;
                    int req = Mathf.Clamp(Mathf.RoundToInt(value * HextechBalanceConfig.Current.FirstBloodBonus * factor), 1, 250);
                    int bonus = TradeBonusGuard.GrantCappedBonus(store, "silver_first_blood", req);
                    if (bonus > 0 && HextechUI.Instance != null)
                        HextechUI.Instance.ShowToast(HextechLoc.T("开门红", "First Blood"),
                            HextechLoc.T($"今日首位顾客成交，额外利润 +{bonus}¢", $"First sale today +{bonus}¢"),
                            new Color(0.18f, 0.92f, 0.88f));
                }

                // [金] 差价账簿：低买高卖赚取高额价差 (>=60¢) 积累「识破点」（最多 3 点）
                if (isPlayerSold && state.Has("gold_spread_ledger") && gameItem != null && state.LedgerInsightPoints < 3)
                {
                    int boughtFor = gameItem.IsTag("BOUGHT_PRICE_TAG") ? gameItem.GetTagReadonly("BOUGHT_PRICE_TAG").GetInt() : 0;
                    if (boughtFor > 0 && value - boughtFor >= 60)
                    {
                        state.LedgerInsightPoints = Math.Min(3, state.LedgerInsightPoints + 1);
                        state.RecordStat("gold_spread_ledger", 0);
                        if (HextechUI.Instance != null)
                            HextechUI.Instance.ShowToast(HextechLoc.T("差价账簿 · 识破点 +1", "Spread Ledger · Insight +1"),
                                HextechLoc.T($"当前识破点：{state.LedgerInsightPoints}/3（可在 F8 兑换 100¢）", $"Insight: {state.LedgerInsightPoints}/3 (Redeem 100¢ in F8)"),
                                new Color(0.95f, 0.80f, 0.35f));
                    }
                }

                // [彩] 空间站教父：黑市交易按当前犯罪证据提高出价（最高 +40%）
                if (isPlayerSold && state.Has("prismatic_station_godfather") && store.secData != null)
                {
                    if (!string.IsNullOrEmpty(factionId) && factionId.IndexOf("BM", StringComparison.OrdinalIgnoreCase) >= 0)
                    {
                        int crime = store.secData.GetTotalCrimeValue();
                        float ratio = Mathf.Clamp(crime / 2500f, 0.05f, 0.40f);
                        // 双卡联动【黑白通吃】：治安预警当天黑市出价再 +15%
                        if (HextechSynergy.IsComboActive(state, "combo_both_sides") && store.secData.IsOfficerPending())
                            ratio += 0.15f;
                        int req = Mathf.Clamp(Mathf.RoundToInt(value * ratio), 1, 350);
                        int bonus = TradeBonusGuard.GrantCappedBonus(store, "prismatic_station_godfather", req);
                        if (bonus > 0 && HextechUI.Instance != null)
                            HextechUI.Instance.ShowToast(HextechLoc.T("空间站教父", "Station Godfather"),
                                HextechLoc.T($"黑市威望溢价 +{bonus}¢", $"Underworld prestige +{bonus}¢"),
                                new Color(0.82f, 0.45f, 1f));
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
