using System;
using System.Collections.Generic;
using HarmonyLib;
using UnityEngine;

namespace DeepSpaceHextech
{
    // [银/金/彩] 拾荒者 I / II / III：按今日运势额外概率掉落好货；III 每天首次拾荒保底额外掉 1 件稀有废料
    [HarmonyPatch(typeof(ScavHelper), "GetRandomScavengedItem", new Type[] { typeof(GameItem) }, new ArgumentType[] { ArgumentType.Out })]
    [HarmonyPriority(Priority.Low)]
    internal static class ScavengerLootPatch
    {
        private static int lastGuaranteedDay = -1;

        private static void Postfix(ref List<GameItem> __result)
        {
            try
            {
                if (__result == null) return;
                HextechState state = HextechState.Current;
                if (state == null) return;

                int luck = state.ScavengerLuck
                    + state.AnvilScavLuckBonus
                    + HextechItems.GetActiveRelicBonuses().ScavLuckBonus
                    + (state.Has("quest_wasteland_king") ? 5 : 0);
                if (luck > 0 && UnityEngine.Random.value < Mathf.Clamp(luck / 100f, 0f, 0.60f))
                {
                    GameItem bonus = ScavHelper.SpawnDumpingGroundLoot();
                    if (bonus != null)
                    {
                        __result.Add(bonus);
                        state.RecordStat(HextechEffects.Has("prismatic_scavenger_3") ? "prismatic_scavenger_3" : HextechEffects.Has("gold_scavenger_2") ? "gold_scavenger_2" : "silver_scavenger_1", 0);
                        if (HextechUI.Instance != null)
                            HextechUI.Instance.ShowToast("拾荒运势触发！", $"额外捡到：{bonus.GetDisplayName(true)}", new Color(0.18f, 0.92f, 0.88f));
                    }
                }

                int today = StoreStation.Instance == null ? 0 : Mathf.Max(0, StoreStation.Instance.dayCounter);
                if (HextechEffects.Has("prismatic_scavenger_3") && lastGuaranteedDay != today)
                {
                    lastGuaranteedDay = today;
                    GameItem guaranteed = ScavHelper.SpawnDumpingGroundLoot();
                    if (guaranteed != null)
                    {
                        __result.Add(guaranteed);
                        state.RecordStat("prismatic_scavenger_3", 0);
                        if (HextechUI.Instance != null)
                            HextechUI.Instance.ShowToast("拾荒者 III 保底", $"获得额外稀有废料：{guaranteed.GetDisplayName(true)}", new Color(0.82f, 0.45f, 1f));
                    }
                }
            }
            catch (Exception ex)
            {
                HextechLog.Error("ScavengerLootPatch failed.", ex);
            }
        }
    }

    // [金] 废料炼金：拆解废料时额外返还 40% 产出价值
    [HarmonyPatch(typeof(SalvageHelper), "TrySalvage")]
    [HarmonyPriority(Priority.Low)]
    internal static class ScrapAlchemySalvagePatch
    {
        private static void Prefix(GameItem target, out int __state)
        {
            __state = 0;
            try
            {
                if (target != null && target.parentInventory != null && target.IsTag("SALVAGABLE_ITEM_TAG") && HextechEffects.Has("gold_scrap_alchemy"))
                {
                    __state = (int)target.GetCurrentValue(false, true, false, false, 0L);
                }
            }
            catch
            {
                __state = 0;
            }
        }

        private static void Postfix(int __state)
        {
            try
            {
                if (__state <= 0 || PlayerStore.Instance == null) return;
                if (!HextechEffects.Has("gold_scrap_alchemy")) return;

                int mult = HextechState.Current != null ? Math.Max(1, HextechState.Current.GetMultiplier("gold_scrap_alchemy")) : 1;
                float factor = mult > 1 ? 1.75f : 1f;
                int bonus = Mathf.Clamp(Mathf.RoundToInt(__state * HextechBalanceConfig.Current.ScrapAlchemyBonus * factor), 5, 220);
                PlayerStore.Instance.playerCash += bonus;
                if (HextechState.Current != null) HextechState.Current.RecordStat("gold_scrap_alchemy", bonus);
                if (HextechUI.Instance != null)
                    HextechUI.Instance.ShowToast("废料炼金", $"废料拆解额外提纯 +{bonus}¢", new Color(1f, 0.77f, 0.28f));
            }
            catch (Exception ex)
            {
                HextechLog.Error("ScrapAlchemySalvagePatch failed.", ex);
            }
        }
    }
}
