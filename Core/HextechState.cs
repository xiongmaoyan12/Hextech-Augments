using System;
using System.Collections.Generic;
using UnityEngine;

namespace DeepSpaceHextech
{
    [Serializable]
    public sealed class AugmentStatEntry
    {
        public string AugmentId = string.Empty;
        public int Triggers;
        public int CashEarned;
    }

    [Serializable]
    public sealed class HextechState
    {
        public const string StorageKey = "deepspace.hextech.state";

        public static HextechState Current { get; private set; }

        public List<string> SelectedIds = new List<string>();
        public List<string> OfferIds = new List<string>();
        public List<int> OfferFreeRefreshes = new List<int>();
        public int RefreshBaseCost = 50;
        public int NextOfferDay = 1;
        public int LastProcessedDay = -1;
        public int AllInDaysRemaining;
        public int AllInStartDay;
        public int LastAllInChargeDay = -1;
        public int LastDailySettlementDay = -1;
        public bool HalveNextRentIncrease;
        public int LastBlackFridayDay = -1;
        public int LastFirstBloodDay = -1;
        public int ScavengerLuck;
        public int LuckDay = -1;
        public string PandoraItemJson = string.Empty;
        public string PandoraLog = string.Empty;
        public List<string> PendingRewardJson = new List<string>();
        public int LastPandoraMutationDay = -1;
        public bool FirstOfferPending = true;
        public bool PaidRefreshThisOffer;
        public bool OfferOpen;
        public string LastOfficerWarningDay = string.Empty;
        public bool PandoraHasUnclaimedPrize;
        public string MirroredAugmentId = string.Empty;
        public List<AugmentStatEntry> Stats = new List<AugmentStatEntry>();

        // v1.1.0 新增：空间站奇遇 / 海克斯重铸 / 锻造器小属性 / 契约杀手悬赏 / 周期道具
        public string PortalId = "portal_standard";
        public bool PortalChosen;
        public int OffersCompletedCount;
        public int ReforgesLeft = 1;
        public int AnvilStacks;
        public float AnvilSaleBonus;
        public int AnvilBargainBonus;
        public float AnvilPowerReduction;
        public int AnvilScavLuckBonus;
        public string BountyFactionId = string.Empty;
        public int BountyDay = -1;
        public int LastCollectorGiftDay = -1;
        public int LastAnvilGiftDay = -1;
        public bool DevilPawnRentApplied;
        public int DevilPawnStacks;

        public static void Load(PlayerStore store, bool reset)
        {
            try
            {
                if (reset)
                {
                    Current = new HextechState();
                    Current.Save(store);
                    return;
                }
                string json = null;
                if (store != null && store.ModData() != null)
                    store.ModData().TryGetValue(StorageKey, out json);
                Current = string.IsNullOrEmpty(json) ? new HextechState() : JsonUtility.FromJson<HextechState>(json);
                if (Current == null) Current = new HextechState();
                Current.Normalize();
            }
            catch (Exception ex)
            {
                HextechLog.Error("Could not load run data; using safe defaults.", ex);
                Current = new HextechState();
            }
        }

        public void Save(PlayerStore store = null)
        {
            try
            {
                if (store == null) store = PlayerStore.Instance;
                if (store == null) return;
                Dictionary<string, string> data = store.ModData();
                if (data == null) return;
                data[StorageKey] = JsonUtility.ToJson(this);
            }
            catch (Exception ex) { HextechLog.Error("Could not save run data.", ex); }
        }

        public bool Has(string id) { return SelectedIds != null && SelectedIds.Contains(id); }

        public int GetMultiplier(string id)
        {
            if (!Has(id)) return 0;
            return (!string.IsNullOrEmpty(MirroredAugmentId) && MirroredAugmentId == id) ? 2 : 1;
        }

        public void RecordStat(string id, int cashDelta = 0)
        {
            if (string.IsNullOrEmpty(id)) return;
            if (Stats == null) Stats = new List<AugmentStatEntry>();
            AugmentStatEntry entry = null;
            for (int i = 0; i < Stats.Count; i++)
            {
                if (Stats[i] != null && Stats[i].AugmentId == id) { entry = Stats[i]; break; }
            }
            if (entry == null)
            {
                entry = new AugmentStatEntry { AugmentId = id };
                Stats.Add(entry);
            }
            entry.Triggers++;
            entry.CashEarned += cashDelta;
        }

        public string GetStatSummary(string id)
        {
            if (Stats == null || string.IsNullOrEmpty(id)) return string.Empty;
            for (int i = 0; i < Stats.Count; i++)
            {
                AugmentStatEntry e = Stats[i];
                if (e != null && e.AugmentId == id && (e.Triggers > 0 || e.CashEarned != 0))
                {
                    if (e.CashEarned > 0) return $"已触发 {e.Triggers} 次 · 累计增收 +{e.CashEarned}¢";
                    if (e.CashEarned < 0) return $"已触发 {e.Triggers} 次 · 累计支出 {e.CashEarned}¢";
                    return $"已触发 {e.Triggers} 次";
                }
            }
            return string.Empty;
        }

        public void Normalize()
        {
            if (SelectedIds == null) SelectedIds = new List<string>();
            if (OfferIds == null) OfferIds = new List<string>();
            if (OfferFreeRefreshes == null) OfferFreeRefreshes = new List<int>();
            if (PendingRewardJson == null) PendingRewardJson = new List<string>();
            if (Stats == null) Stats = new List<AugmentStatEntry>();
            while (OfferFreeRefreshes.Count < OfferIds.Count) OfferFreeRefreshes.Add(0);
            if (RefreshBaseCost < 50) RefreshBaseCost = 50;
            if (ScavengerLuck < 0) ScavengerLuck = 0;
            if (ScavengerLuck > 30) ScavengerLuck = 30;
            if (PandoraItemJson == null) PandoraItemJson = string.Empty;
            if (PandoraLog == null) PandoraLog = string.Empty;
            if (MirroredAugmentId == null) MirroredAugmentId = string.Empty;
            if (string.IsNullOrEmpty(PortalId)) PortalId = "portal_standard";
            if (BountyFactionId == null) BountyFactionId = string.Empty;
            if (ReforgesLeft < 0) ReforgesLeft = 0;
            if (AnvilStacks < 0) AnvilStacks = 0;
            if (AnvilStacks > 10) AnvilStacks = 10;
            // v1.0.0 老存档无缝升级：如果已有选卡则默认不再重复弹开局奇遇
            if (SelectedIds.Count > 0 && !PortalChosen) PortalChosen = true;
        }
    }

    internal static class HextechLog
    {
        public static void Info(string message)
        {
            Debug.Log("[DeepSpaceHextech] " + message);
        }

        public static void Error(string message, Exception ex)
        {
            Debug.LogError("[DeepSpaceHextech] " + message + " " + ex.GetType().Name + ": " + ex.Message);
        }

        public static void Warn(string message)
        {
            Debug.LogWarning("[DeepSpaceHextech] " + message);
        }
    }
}
