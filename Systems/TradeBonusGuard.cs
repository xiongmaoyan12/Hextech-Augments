using System;
using UnityEngine;

namespace DeepSpaceHextech
{
    /// <summary>
    /// v2.0.0 统一交易结算防刷闸门与全局单笔收益封顶器：
    /// 1. 彻底封死“把商品拖上柜台卖掉→再拖回自己这边→反复拖上拖下触发珠光护手/各种交易加成无中生有刷钱”漏洞；
    /// 2. 所有交易额外现金基于同一个基础成交价快照计算，单笔交易总额外现金硬封顶 min(baseValue * 50%, 500¢)。
    /// </summary>
    internal static class TradeBonusGuard
    {
        private const string SoldPaidTag = "HEXTECH_SOLD_PAID_V2";
        private const string BoughtPaidTag = "HEXTECH_BOUGHT_PAID_V2";

        private static GameItem currentItem;
        private static bool currentIsPlayerSold;
        private static int currentBaseValue;
        private static int currentCap;
        private static int currentPaid;
        private static int currentFrame = -1;
        private static bool currentBlocked;

        /// <summary>
        /// 在一次 OnItemTraded 回调周期开始时初始化或复用快照。
        /// 返回 false 表示该物品已经领过卖出/买入海克斯奖金（防止拖上拖下刷钱！）。
        /// </summary>
        public static bool BeginOrContinueTrade(GameItem item, bool isPlayerSold, int baseValue)
        {
            int frame = Time.frameCount;
            if (item == currentItem && isPlayerSold == currentIsPlayerSold && frame == currentFrame)
            {
                return !currentBlocked;
            }

            currentItem = item;
            currentIsPlayerSold = isPlayerSold;
            currentFrame = frame;
            currentBaseValue = Math.Max(0, baseValue);
            currentCap = Mathf.Clamp(Mathf.RoundToInt(currentBaseValue * 0.50f), 15, 500);
            currentPaid = 0;
            currentBlocked = false;

            if (item != null)
            {
                string tag = isPlayerSold ? SoldPaidTag : BoughtPaidTag;
                if (item.IsTag(tag))
                {
                    // 该物品此前已经结算过一次海克斯交易奖励，严禁反复拖上拖下重复刷钱！
                    currentBlocked = true;
                    return false;
                }
                item.EnableTag(tag, skipValidate: true);
            }

            return true;
        }

        /// <summary>
        /// 在全局单笔交易封顶内发放额外现金，返回实际发放金额（已受总上限钳位）。
        /// </summary>
        public static int GrantCappedBonus(PlayerStore store, string augmentId, int requestedBonus)
        {
            if (currentBlocked || store == null || requestedBonus <= 0) return 0;
            int remaining = Math.Max(0, currentCap - currentPaid);
            int actual = Math.Min(requestedBonus, remaining);
            if (actual <= 0) return 0;

            currentPaid += actual;
            store.playerCash += actual;
            if (HextechState.Current != null && !string.IsNullOrEmpty(augmentId))
                HextechState.Current.RecordStat(augmentId, actual);
            return actual;
        }

        public static bool IsCurrentTradeBlocked()
        {
            return currentBlocked;
        }

        public static int GetCurrentPaid()
        {
            return currentPaid;
        }
    }
}
