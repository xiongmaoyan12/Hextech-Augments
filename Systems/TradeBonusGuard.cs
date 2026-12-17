using System;
using UnityEngine;

namespace DeepSpaceHextech
{
    /// <summary>
    /// v2.2.1 三重防刷铁锁 + 全局单笔交易收益硬封顶器：
    /// 1. 强锁仅真正卖出（isPlayerSold == true 且 value >= 10）才允许发放任何海克斯现金奖金（买入阶段绝不发钱）；
    /// 2. 物品永久 Tag（skipValidate: false 真实刷新 modifiedState，拆堆子物品也会继承）+ 存档级 uniqueId 账本双锁；
    /// 3. 单笔交易所有海克斯现金加成总和硬封顶 min(baseValue * 50%, 500¢)，取消保底倒贴。
    /// </summary>
    internal static class TradeBonusGuard
    {
        private const string SoldPaidTag = "HEXTECH_SOLD_PAID_V2";

        private static GameItem currentItem;
        private static bool currentIsPlayerSold;
        private static int currentBaseValue;
        private static int currentCap;
        private static int currentPaid;
        private static int currentFrame = -1;
        private static bool currentBlocked;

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
            currentCap = currentBaseValue < 10 ? 0 : Mathf.Clamp(Mathf.RoundToInt(currentBaseValue * 0.50f), 1, 500);
            currentPaid = 0;
            currentBlocked = false;

            // 仅对卖出结算现金奖励与防刷锁；买入阶段允许声望等非现金逻辑，但禁止发钱
            if (!isPlayerSold)
            {
                return true;
            }

            if (item != null)
            {
                // 铁锁 1：检查物品永久 Tag（modifiedState）
                if (item.IsTag(SoldPaidTag))
                {
                    currentBlocked = true;
                    return false;
                }

                // 铁锁 2：检查存档级 uniqueId 账本
                HextechState state = HextechState.Current;
                if (state != null && item.uniqueId > 0 && state.PaidSoldItemUids != null)
                {
                    if (state.PaidSoldItemUids.Contains(item.uniqueId))
                    {
                        currentBlocked = true;
                        return false;
                    }
                    state.PaidSoldItemUids.Add(item.uniqueId);
                    while (state.PaidSoldItemUids.Count > 2000) state.PaidSoldItemUids.RemoveAt(0);
                }

                // 必须使用 skipValidate: false，确保 modifiedState 立即同步刷新！
                item.EnableTag(SoldPaidTag, skipValidate: false);
            }

            return true;
        }

        /// <summary>
        /// 在全局单笔交易封顶内发放额外现金（强锁仅限 isPlayerSold == true 且 value >= 10）。
        /// </summary>
        public static int GrantCappedBonus(PlayerStore store, string augmentId, int requestedBonus)
        {
            if (currentBlocked || !currentIsPlayerSold || currentCap <= 0 || store == null || requestedBonus <= 0) return 0;
            int remaining = Math.Max(0, currentCap - currentPaid);
            int actual = Math.Min(requestedBonus, remaining);
            if (actual <= 0) return 0;

            currentPaid += actual;
            store.playerCash += actual;
            if (HextechState.Current != null && !string.IsNullOrEmpty(augmentId))
                HextechState.Current.RecordStat(augmentId, actual);
            return actual;
        }

        public static bool IsCurrentTradeBlocked() { return currentBlocked; }
        public static int GetCurrentPaid() { return currentPaid; }
    }
}
