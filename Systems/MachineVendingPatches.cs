using System;
using System.Collections.Generic;
using HarmonyLib;
using UnityEngine;

namespace DeepSpaceHextech
{
    // [金] 以假乱真 (+20%) / [金] 军火专家 (+15%) / [彩] 黑色星期五 (周五 9 折)
    [HarmonyPatch(typeof(VendingMachineHelper), "GetVendingPrice")]
    [HarmonyPriority(Priority.Low)]
    internal static class VendingPriceHextechPatch
    {
        private static void Postfix(GameItem item, ref int __result)
        {
            try
            {
                if (item == null || __result <= 0) return;
                long val = __result;

                HextechEffects.ApplyCounterfeitPrice(item, ref val);
                HextechEffects.ApplyArmsDealerPrice(item, ref val);

                int today = StoreStation.Instance == null ? 0 : Mathf.Max(0, StoreStation.Instance.dayCounter);
                if (HextechEffects.Has("prismatic_black_friday") && today % 7 == 5)
                {
                    val = Mathf.Max(1, Mathf.RoundToInt(val * 0.90f));
                }

                __result = (int)Math.Max(1L, Math.Min(int.MaxValue, val));
            }
            catch (Exception ex)
            {
                HextechLog.Error("VendingPriceHextechPatch failed.", ex);
            }
        }
    }

    // [金] 超级货架 (+25% 成交率) / [彩] 黑色星期五 (周五 100% 成交率)
    [HarmonyPatch(typeof(VendingMachineHelper), "GetSaleChance")]
    [HarmonyPriority(Priority.Low)]
    internal static class VendingSaleChanceHextechPatch
    {
        private static void Postfix(GameItem item, ref float __result)
        {
            try
            {
                __result = HextechEffects.ModifySaleChance(item, __result);
            }
            catch (Exception ex)
            {
                HextechLog.Error("VendingSaleChanceHextechPatch failed.", ex);
            }
        }
    }

    // [金] 工业超频：机器进度加快（35% 概率额外推进一次进度）
    [HarmonyPatch(typeof(MachineProgressHelper), "ContinueProgressTypeMachine")]
    [HarmonyPriority(Priority.Low)]
    internal static class IndustrialOverclockSpeedPatch
    {
        private static bool inExtraStep;

        private static void Postfix(GameItem machine)
        {
            try
            {
                if (inExtraStep || machine == null) return;
                if (!HextechEffects.Has("gold_industrial_overclock")) return;
                if (MachineProgressHelper.IsProgressTypeMachineFinished(machine)) return;

                if (UnityEngine.Random.value < 0.35f)
                {
                    inExtraStep = true;
                    try
                    {
                        MachineProgressHelper.ContinueProgressTypeMachine(machine);
                    }
                    finally
                    {
                        inExtraStep = false;
                    }
                }
            }
            catch (Exception ex)
            {
                HextechLog.Error("IndustrialOverclockSpeedPatch failed.", ex);
            }
        }
    }

    // [金] 工业超频：25% 概率双倍产出
    [HarmonyPatch(typeof(MachineProgressHelper), "GetFinishedItem")]
    [HarmonyPriority(Priority.Low)]
    internal static class IndustrialOverclockDoublePatch
    {
        private static bool inDoubleRoll;

        private static void Postfix(GameItem blueprintItem, ref List<GameItem> __result)
        {
            try
            {
                if (inDoubleRoll || blueprintItem == null || __result == null || __result.Count == 0) return;
                if (!HextechEffects.Has("gold_industrial_overclock")) return;

                float doubleChance = 0.25f + (HextechSynergy.IsActive("syn_industry") ? 0.10f : 0f);
                if (UnityEngine.Random.value < doubleChance)
                {
                    inDoubleRoll = true;
                    try
                    {
                        List<GameItem> extra = MachineProgressHelper.GetFinishedItem(blueprintItem);
                        if (extra != null && extra.Count > 0)
                        {
                            __result.AddRange(extra);
                        }
                    }
                    finally
                    {
                        inDoubleRoll = false;
                    }
                }
            }
            catch (Exception ex)
            {
                HextechLog.Error("IndustrialOverclockDoublePatch failed.", ex);
            }
        }
    }

    // [金] 军火专家：复装/加工时 15% 概率不消耗原料
    [HarmonyPatch(typeof(MachineProgressHelper), "GetItemsToConsume")]
    [HarmonyPriority(Priority.Low)]
    internal static class ArmsDealerFreeCraftPatch
    {
        private static void Postfix(GameItem sourceItem, ref List<GameItem> __result)
        {
            try
            {
                if (sourceItem == null || __result == null || __result.Count == 0) return;
                if (!HextechEffects.Has("gold_arms_dealer")) return;

                bool isGunOrAmmo = sourceItem.IsGameItemType("GUN")
                    || sourceItem.IsGameItemType("GUN_MOD")
                    || sourceItem.IsGameItemType("AMMO")
                    || AmmoBoxHelper.IsAmmoBox(sourceItem);

                if (isGunOrAmmo && UnityEngine.Random.value < 0.15f)
                {
                    __result.Clear();
                }
            }
            catch (Exception ex)
            {
                HextechLog.Error("ArmsDealerFreeCraftPatch failed.", ex);
            }
        }
    }
}
