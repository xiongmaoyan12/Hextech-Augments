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
    public sealed class QuestProgressEntry
    {
        public string AugmentId = string.Empty;
        public int Progress;
        public bool Awakened;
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

        // v1.1.0 字段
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

        // v2.0.0 新增：觉醒进度 / 房租线性基数 / 战争之王日上限 / 3大灵魂卡 / 市场事件 / 纹章 / 组合技 / 成就
        public List<QuestProgressEntry> QuestProgress = new List<QuestProgressEntry>();
        public int BaseRentWithoutMod;
        public int LordOfWarDropsToday;
        public int LordOfWarDropDay = -1;
        public int LedgerInsightPoints;
        public int LeaseContractType;        // 0=无, 1=锁租不涨, 2=减租20%禁刷3天, 3=延期2天手续费60¢
        public int LeaseExpireDay;
        public int LeaseSignedDay = -1;
        public int RefreshLockedUntilDay;
        public int GrayVaultStoredValue;     // 灰色仓储待洗白价值
        public int ActiveMarketEvent;        // 0=无, 1=海盗围城, 2=能源危机, 3=古董鉴赏周
        public int MarketEventEndDay;
        public int NextMarketEventDay = 7;
        public bool MerchantAvailable;
        public int MerchantExpireDay;
        public List<string> MerchantStockIds = new List<string>();
        public List<int> MerchantStockPrices = new List<int>();
        public List<bool> MerchantStockBought = new List<bool>();
        public string ActiveEmblemCategory = string.Empty;
        public List<string> NotifiedCombos = new List<string>();
        public List<string> UnlockedAchievements = new List<string>();
        public int PandoraJackpotsRun;
        public int CrimeFreeInspectionsRun;

        // v2.1.0 空间站互动奇遇事件状态
        public int NextStoryEventDay = 4;
        public List<string> SeenStoryEvents = new List<string>();
        public int OverloadPowerEndDay = -1;
        public bool SlotRentDiscountPending;

        // v2.1.1 稳定性与体验精修持久化字段
        public string PendingReforgeTargetId = string.Empty;
        public string PendingReforgePaidType = string.Empty; // "chip" or "cash"
        public int ExtraOffersRemaining;
        public List<string> PendingDeliveryIds = new List<string>();
        public int LeaseBridgeAmount;
        public List<string> RecentStoryEventIds = new List<string>();

        // v2.2.0 每周租约赌局、势力委托、海克斯财报与迷你 HUD 状态（全 List 可序列化，兼容老存档）
        public string CampaignId = string.Empty;
        public int WeekIndex = 1;
        public int WeeklyTradeCount;
        public int WeeklyBonusCash;
        public int WeeklyCritCount;
        public int WeeklyPandoraJackpots;
        public int WeeklyAirdrops;
        public int WeeklyRerollsUsed;
        public List<WeeklyChallengeRuntime> WeeklyChallenges = new List<WeeklyChallengeRuntime>();
        public List<FactionCommissionRuntime> FactionCommissions = new List<FactionCommissionRuntime>();
        public List<WeeklyRewardGrant> WeeklyRewards = new List<WeeklyRewardGrant>();
        public List<string> ClaimedWeeklyKeys = new List<string>();
        public List<WeeklyReportSnapshot> WeeklyReports = new List<WeeklyReportSnapshot>();
        public bool MiniHudCollapsed;
        public bool MiniHudCustomPos;
        public float MiniHudX = 0.985f;
        public float MiniHudY = 0.21f;

        // v2.2.0 房东也抽海克斯状态
        public string LandlordAugmentId = string.Empty;
        public int LandlordRolledWeek = -1;
        public bool LandlordDowngraded;
        public bool LandlordTorn;

        // v2.2.1 存档级防刷卖货 UID 锁（与物品永久 Tag 双保险）
        public List<int> PaidSoldItemUids = new List<int>();

        // v2.3.0 黑市盲拍 / 商店评级晋升 / 刮刮乐 / 恶魔贷款 / 磁带总台
        public int NextAuctionDay = 6;
        public bool AuctionActive;
        public int AuctionLotType;
        public int AuctionStartBid;
        public int AuctionCurrentBid;
        public int AuctionRivalBid;
        public int AuctionExpireDay;
        public bool AuctionWonThisLot;
        public int ShopRankTier;
        public int TotalTradesLifetime;
        public int TotalRevenueLifetime;
        public int ContractsCompletedLifetime;
        public int LandlordsDefeatedLifetime;
        public int AuctionsWonLifetime;
        public int DevilLoanDebt;
        public int DevilLoanCyclesLeft;
        public bool DevilLoanEarlyBonusGiven;
        public int ScratcherBonusCashToday;
        public int ScratcherBonusDay = -1;
        public int CassetteBuffDay = -1;
        public int CassetteBuffType;
        public int AgingBoostDay = -1;
        public int DeconstructorDropsToday;
        public int DeconstructorDropDay = -1;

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

        public QuestProgressEntry GetOrCreateQuest(string id)
        {
            if (QuestProgress == null) QuestProgress = new List<QuestProgressEntry>();
            for (int i = 0; i < QuestProgress.Count; i++)
            {
                if (QuestProgress[i] != null && QuestProgress[i].AugmentId == id) return QuestProgress[i];
            }
            QuestProgressEntry entry = new QuestProgressEntry { AugmentId = id };
            QuestProgress.Add(entry);
            return entry;
        }

        public bool IsAwakened(string id)
        {
            if (QuestProgress == null || string.IsNullOrEmpty(id)) return false;
            for (int i = 0; i < QuestProgress.Count; i++)
            {
                if (QuestProgress[i] != null && QuestProgress[i].AugmentId == id) return QuestProgress[i].Awakened;
            }
            return false;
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
                    if (e.CashEarned > 0) return HextechLoc.T($"已触发 {e.Triggers} 次 · 累计增收 +{e.CashEarned}¢", $"Triggered {e.Triggers}x · +{e.CashEarned}¢");
                    if (e.CashEarned < 0) return HextechLoc.T($"已触发 {e.Triggers} 次 · 累计支出 {e.CashEarned}¢", $"Triggered {e.Triggers}x · {e.CashEarned}¢");
                    return HextechLoc.T($"已触发 {e.Triggers} 次", $"Triggered {e.Triggers}x");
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
            if (QuestProgress == null) QuestProgress = new List<QuestProgressEntry>();
            if (MerchantStockIds == null) MerchantStockIds = new List<string>();
            if (MerchantStockPrices == null) MerchantStockPrices = new List<int>();
            if (MerchantStockBought == null) MerchantStockBought = new List<bool>();
            if (NotifiedCombos == null) NotifiedCombos = new List<string>();
            if (UnlockedAchievements == null) UnlockedAchievements = new List<string>();
            if (SeenStoryEvents == null) SeenStoryEvents = new List<string>();
            if (PendingDeliveryIds == null) PendingDeliveryIds = new List<string>();
            if (RecentStoryEventIds == null) RecentStoryEventIds = new List<string>();
            if (WeeklyChallenges == null) WeeklyChallenges = new List<WeeklyChallengeRuntime>();
            if (FactionCommissions == null) FactionCommissions = new List<FactionCommissionRuntime>();
            if (WeeklyRewards == null) WeeklyRewards = new List<WeeklyRewardGrant>();
            if (ClaimedWeeklyKeys == null) ClaimedWeeklyKeys = new List<string>();
            if (WeeklyReports == null) WeeklyReports = new List<WeeklyReportSnapshot>();
            if (WeekIndex <= 0) WeekIndex = 1;
            if (MiniHudX <= 0f || MiniHudX > 0.95f) MiniHudX = 0.015f;
            if (MiniHudY <= 0f || MiniHudY > 0.98f) MiniHudY = 0.86f;
            if (LandlordAugmentId == null) LandlordAugmentId = string.Empty;
            if (PaidSoldItemUids == null) PaidSoldItemUids = new List<int>();
            if (PendingReforgeTargetId == null) PendingReforgeTargetId = string.Empty;
            if (PendingReforgePaidType == null) PendingReforgePaidType = string.Empty;
            if (ExtraOffersRemaining < 0) ExtraOffersRemaining = 0;
            if (LeaseBridgeAmount < 0) LeaseBridgeAmount = 0;
            if (NextStoryEventDay <= 0) NextStoryEventDay = Math.Max(4, StoreStation.GetDayCounter() + 3);
            while (OfferFreeRefreshes.Count < OfferIds.Count) OfferFreeRefreshes.Add(0);
            if (RefreshBaseCost < 50) RefreshBaseCost = 50;
            if (ScavengerLuck < 0) ScavengerLuck = 0;
            if (ScavengerLuck > 30) ScavengerLuck = 30;
            if (PandoraItemJson == null) PandoraItemJson = string.Empty;
            if (PandoraLog == null) PandoraLog = string.Empty;
            if (MirroredAugmentId == null) MirroredAugmentId = string.Empty;
            if (string.IsNullOrEmpty(PortalId)) PortalId = "portal_standard";
            if (BountyFactionId == null) BountyFactionId = string.Empty;
            if (ActiveEmblemCategory == null) ActiveEmblemCategory = string.Empty;
            if (ReforgesLeft < 0) ReforgesLeft = 0;
            if (AnvilStacks < 0) AnvilStacks = 0;
            if (AnvilStacks > 10) AnvilStacks = 10;
            if (LedgerInsightPoints < 0) LedgerInsightPoints = 0;
            if (LedgerInsightPoints > 3) LedgerInsightPoints = 3;
            if (NextMarketEventDay <= 0) NextMarketEventDay = Math.Max(7, StoreStation.GetDayCounter() + 5);
            if (SelectedIds.Count > 0 && !PortalChosen) PortalChosen = true;
        }
    }

    /// <summary>
    /// 跨存档海克斯全图鉴与里程碑收集记录（基于 Unity PlayerPrefs，零 System.IO，保持 caps=none 绿标）。
    /// 仅用于观赏与图鉴点亮，绝不发放跨档经济优势。
    /// </summary>
    internal static class HextechCodexStore
    {
        private const string DiscoveredKey = "deepspace.hextech.codex.discovered";
        private const string AchievementsKey = "deepspace.hextech.codex.achievements";
        private static HashSet<string> discovered;
        private static HashSet<string> achievements;

        private static void EnsureLoaded()
        {
            if (discovered == null)
            {
                discovered = new HashSet<string>();
                string raw = PlayerPrefs.GetString(DiscoveredKey, string.Empty);
                if (!string.IsNullOrEmpty(raw))
                {
                    foreach (string s in raw.Split('|'))
                        if (!string.IsNullOrEmpty(s)) discovered.Add(s);
                }
            }
            if (achievements == null)
            {
                achievements = new HashSet<string>();
                string raw = PlayerPrefs.GetString(AchievementsKey, string.Empty);
                if (!string.IsNullOrEmpty(raw))
                {
                    foreach (string s in raw.Split('|'))
                        if (!string.IsNullOrEmpty(s)) achievements.Add(s);
                }
            }
        }

        public static void MarkDiscovered(string id)
        {
            try
            {
                if (string.IsNullOrEmpty(id)) return;
                EnsureLoaded();
                if (discovered.Add(id))
                {
                    PlayerPrefs.SetString(DiscoveredKey, string.Join("|", discovered));
                    PlayerPrefs.Save();
                }
            }
            catch { }
        }

        public static bool IsDiscovered(string id)
        {
            EnsureLoaded();
            return !string.IsNullOrEmpty(id) && discovered.Contains(id);
        }

        public static int DiscoveredCount()
        {
            EnsureLoaded();
            return discovered.Count;
        }

        public static bool UnlockAchievement(string achId, string titleZh, string titleEn)
        {
            try
            {
                if (string.IsNullOrEmpty(achId)) return false;
                EnsureLoaded();
                bool firstEver = achievements.Add(achId);
                if (firstEver)
                {
                    PlayerPrefs.SetString(AchievementsKey, string.Join("|", achievements));
                    PlayerPrefs.Save();
                }
                HextechState state = HextechState.Current;
                bool firstInRun = state != null && !state.UnlockedAchievements.Contains(achId);
                if (firstInRun) state.UnlockedAchievements.Add(achId);
                if (firstInRun || firstEver)
                {
                    HextechAudio.Play(HextechSfx.PandoraJackpot);
                    if (HextechUI.Instance != null)
                        HextechUI.Instance.ShowToast(
                            HextechLoc.T("★ 海克斯里程碑达成！", "★ Hextech Milestone!"),
                            HextechLoc.T(titleZh, titleEn),
                            new Color(0.95f, 0.80f, 0.35f));
                }
                return firstInRun;
            }
            catch { return false; }
        }

        public static bool HasAchievement(string achId)
        {
            EnsureLoaded();
            return !string.IsNullOrEmpty(achId) && achievements.Contains(achId);
        }

        public static int AchievementCount()
        {
            EnsureLoaded();
            return achievements.Count;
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
