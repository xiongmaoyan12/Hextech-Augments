using System;
using HarmonyLib;
using UnityEngine;

namespace DeepSpaceHextech
{
    // [银] 八面玲珑：所有派系正面声望获取速度 +25%
    [HarmonyPatch(typeof(StoreReputation), "ModReputation", new Type[] { typeof(double) })]
    [HarmonyPriority(Priority.Low)]
    internal static class SmoothTalkerReputationPatch
    {
        private static void Prefix(ref double modValue)
        {
            try
            {
                if (modValue > 0 && HextechEffects.Has("silver_smooth_talker"))
                {
                    modValue *= 1.25;
                }
            }
            catch (Exception ex)
            {
                HextechLog.Error("SmoothTalkerReputationPatch failed.", ex);
            }
        }
    }

    // [金] VIP 客户 & [彩] 黑色星期五（周五顾客数量翻倍 / 每日保底 VIP 提示）
    [HarmonyPatch(typeof(PlayerStore), "BeginDay")]
    [HarmonyPriority(Priority.Low)]
    internal static class ClientBoostDayPatch
    {
        private static void Postfix(PlayerStore __instance)
        {
            try
            {
                if (__instance == null) return;
                int today = StoreStation.Instance == null ? 0 : Mathf.Max(0, StoreStation.Instance.dayCounter);

                if (HextechEffects.Has("gold_vip_client"))
                {
                    __instance.QueueFuturClient("ul_wealthy", today);
                }

                if (HextechEffects.Has("prismatic_black_friday") && today % 7 == 5)
                {
                    // 周五疯狂扫货日：补充多批额外顾客到队列
                    __instance.QueueFuturClient("ll_regular", today);
                    __instance.QueueFuturClient("ul_wealthy", today);
                    __instance.QueueFuturClient("bm_regular", today);
                }
            }
            catch (Exception ex)
            {
                HextechLog.Error("ClientBoostDayPatch failed.", ex);
            }
        }
    }
}
