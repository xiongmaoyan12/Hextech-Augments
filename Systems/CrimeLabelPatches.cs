using System;
using HarmonyLib;
using UnityEngine;

namespace DeepSpaceHextech
{
    // [银] 抹除指纹（犯罪证据 -25%）+ [彩] 空间站教父（犯罪时治安声望下降）
    [HarmonyPatch(typeof(SecData), "CommitCrime")]
    [HarmonyPriority(Priority.Low)]
    internal static class CommitCrimeHextechPatch
    {
        private static void Prefix(ref int amount)
        {
            try
            {
                if (amount <= 0) return;
                if (HextechEffects.Has("silver_wipe_prints"))
                {
                    amount = Mathf.Max(1, Mathf.RoundToInt(amount * 0.75f));
                }
                if (HextechEffects.Has("prismatic_station_godfather"))
                {
                    StoreReputation.ModSecReputation(-2);
                }
            }
            catch (Exception ex)
            {
                HextechLog.Error("CommitCrimeHextechPatch failed.", ex);
            }
        }
    }

    // [彩] 空间站教父：犯罪证据不再触发罚款
    [HarmonyPatch(typeof(SecData), "GetFineValue")]
    [HarmonyPriority(Priority.Low)]
    internal static class GodfatherFinePatch
    {
        private static void Postfix(ref int __result)
        {
            try
            {
                HextechEffects.ApplyGodfatherFine(ref __result);
            }
            catch (Exception ex)
            {
                HextechLog.Error("GodfatherFinePatch failed.", ex);
            }
        }
    }

    // [金] 以假乱真：改标商品在货架/贩卖机被识破概率大幅降低（60% 免于记录违规）
    [HarmonyPatch(typeof(VendingMachineHelper), "TrackMislabelledSale")]
    [HarmonyPriority(Priority.Low)]
    internal static class CounterfeitMasterTrackPatch
    {
        private static void Prefix(ref int soldValue)
        {
            try
            {
                if (!HextechEffects.Has("gold_counterfeit_master")) return;
                // 非破坏性降权：60% 概率将欺诈记录值归零，40% 正常记录，不吞其他 Mod 补丁
                if (UnityEngine.Random.value < 0.60f)
                {
                    soldValue = 0;
                }
            }
            catch (Exception ex)
            {
                HextechLog.Error("CounterfeitMasterTrackPatch failed.", ex);
            }
        }
    }
}
