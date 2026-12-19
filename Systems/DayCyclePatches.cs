using System;
using HarmonyLib;
using UnityEngine;

namespace DeepSpaceHextech
{
    [HarmonyPatch(typeof(PlayerStore), "StartNewGame")]
    [HarmonyPriority(Priority.Normal)]
    internal static class NewGameStatePatch
    {
        private static void Postfix(PlayerStore __instance)
        {
            try { if (DeepSpaceHextechPlugin.Instance != null) DeepSpaceHextechPlugin.Instance.OnNewGame(); }
            catch (Exception ex) { HextechLog.Error("StartNewGame patch failed.", ex); }
        }
    }

    [HarmonyPatch(typeof(PlayerStore), "LoadGame")]
    [HarmonyPriority(Priority.Normal)]
    internal static class LoadGameStatePatch
    {
        private static void Postfix(PlayerStore __instance)
        {
            try { if (DeepSpaceHextechPlugin.Instance != null) DeepSpaceHextechPlugin.Instance.OnGameLoaded(); }
            catch (Exception ex) { HextechLog.Error("LoadGame patch failed.", ex); }
        }
    }

    [HarmonyPatch(typeof(PlayerStore), "BeginDay")]
    [HarmonyPriority(Priority.Normal)]
    internal static class DayBeginEffectsPatch
    {
        private static void Postfix(PlayerStore __instance)
        {
            try { if (DeepSpaceHextechPlugin.Instance != null) DeepSpaceHextechPlugin.Instance.OnDayBegan(); }
            catch (Exception ex) { HextechLog.Error("BeginDay patch failed.", ex); }
        }
    }

    [HarmonyPatch(typeof(StartOfDayUIManager), "ShowMorningReport")]
    [HarmonyPriority(Priority.Low)]
    internal static class MorningReportEffectsPatch
    {
        private static void Postfix(StartOfDayUIManager __instance)
        {
            try { if (DeepSpaceHextechPlugin.Instance != null) DeepSpaceHextechPlugin.Instance.OnMorningUIOpened(); }
            catch (Exception ex) { HextechLog.Error("ShowMorningReport patch failed.", ex); }
        }
    }

    [HarmonyPatch(typeof(PlayerStore), "EndNight")]
    [HarmonyPriority(Priority.Low)]
    internal static class NightEndEffectsPatch
    {
        private static void Postfix(PlayerStore __instance)
        {
            try { if (DeepSpaceHextechPlugin.Instance != null) DeepSpaceHextechPlugin.Instance.OnNightEnded(); }
            catch (Exception ex) { HextechLog.Error("EndNight patch failed.", ex); }
        }
    }

    [HarmonyPatch(typeof(PlayerStore), "RentIncrease")]
    [HarmonyPriority(Priority.Low)]
    internal static class RentIncreasePatch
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
                if (__instance == null || state == null || !state.HalveNextRentIncrease) return;
                int increase = Math.Max(0, __instance.rentValue - __state);
                __instance.rentValue = __state + increase / 2;
                state.HalveNextRentIncrease = false;
                state.Save(__instance);
            }
            catch (Exception ex) { HextechLog.Error("RentIncrease patch failed.", ex); }
        }
    }

    [HarmonyPatch(typeof(PlayerStore), "OnRentPaid")]
    [HarmonyPriority(Priority.Low)]
    internal static class OnRentPaidV23Patch
    {
        private static void Postfix(PlayerStore __instance)
        {
            try
            {
                HextechState state = HextechState.Current;
                if (__instance == null || state == null) return;
                V23DailyHelper.OnRentPaid(state, __instance);
                state.Save(__instance);
            }
            catch (Exception ex) { HextechLog.Error("OnRentPaidV23Patch failed.", ex); }
        }
    }

    [HarmonyPatch(typeof(PlayerStore), "UpdateServiceCost")]
    [HarmonyPriority(Priority.Low)]
    internal static class ServiceCostPatch
    {
        private static void Postfix(PlayerStore __instance)
        {
            try
            {
                if (__instance == null || __instance.storeService == null) return;
                foreach (StoreService service in __instance.storeService)
                {
                    if (service == null) continue;
                    if (service.id == "INSURANCE_SERVICE" && HextechEffects.Has("silver_cyber_grid"))
                        service.cost = Math.Max(0, service.cost / 2);
                    if ((service.id == "POWER_SERVICE" || service.id == "JANITORIAL_SERVICE"))
                    {
                        float factor = 1f;
                        if (HextechEffects.Has("silver_eco_retrofit")) factor -= 0.25f;
                        if (HextechSynergy.IsActive("syn_industry")) factor -= 0.15f;
                        if (factor < 0.999f)
                            service.cost = Math.Max(0, Mathf.RoundToInt(service.cost * Mathf.Clamp(factor, 0.55f, 1f)));
                    }
                }
            }
            catch (Exception ex) { HextechLog.Error("UpdateServiceCost patch failed.", ex); }
        }
    }
}
