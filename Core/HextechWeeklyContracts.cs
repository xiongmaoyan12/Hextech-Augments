using System;
using System.Collections.Generic;
using UnityEngine;

namespace DeepSpaceHextech
{
    [Serializable]
    public sealed class WeeklyChallengeRuntime
    {
        public string DefinitionId = string.Empty;
        public int Slot; // 0=主租约, 1=副租约, 2=暗票目标
        public int Progress;
        public int Target = 1;
        public bool Completed;
        public bool RewardGranted;
    }

    [Serializable]
    public sealed class FactionCommissionRuntime
    {
        public string FactionKey = string.Empty; // "landlord", "workshop", "blackmarket"
        public int Progress;
        public int Target = 3;
        public bool Completed;
        public bool RewardGranted;
    }

    [Serializable]
    public sealed class WeeklyRewardGrant
    {
        public string ClaimKey = string.Empty;
        public string TitleZh = string.Empty;
        public string TitleEn = string.Empty;
        public int CashAmount;
        public string BonusItemId = string.Empty;
        public string SealNameZh = string.Empty;
        public string SealNameEn = string.Empty;
        public bool Claimed;
    }

    [Serializable]
    public sealed class WeeklyReportSnapshot
    {
        public int WeekIndex;
        public int TradesCompleted;
        public int BonusCashEarned;
        public int CritCount;
        public int PandoraJackpots;
        public int AirdropsClaimed;
        public int ChallengesCompleted;
        public int CommissionsCompleted;
        public string MvpAugmentId = string.Empty;
        public int MvpCash;
        public string Rating = "B"; // S / A / B
        public List<string> Seals = new List<string>();
    }

    public sealed class WeeklyChallengeDef
    {
        public readonly string Id;
        public readonly int Category; // 0=经营, 1=流派, 2=探索
        public readonly string TitleZh;
        public readonly string TitleEn;
        public readonly string RuleZh;
        public readonly string RuleEn;
        public readonly int Target;
        public readonly int CashReward;
        public readonly string ItemReward;
        public readonly string SealZh;
        public readonly string SealEn;

        public WeeklyChallengeDef(string id, int cat, string tZh, string tEn, string rZh, string rEn, int target, int cash, string item, string sZh, string sEn)
        {
            Id = id; Category = cat; TitleZh = tZh; TitleEn = tEn; RuleZh = rZh; RuleEn = rEn;
            Target = target; CashReward = cash; ItemReward = item; SealZh = sZh; SealEn = sEn;
        }
    }

    /// <summary>
    /// v2.2.0 核心领域模块：每周租约挑战（3槽确定性生成+副租约重抽）+ 3条势力短委托 + 本周海克斯MVP财报与封档印章。
    /// 全部使用 UnityEngine.JsonUtility 兼容的 List 持久化，零 System.IO，保持 caps=none 绿标。
    /// </summary>
    internal static class HextechWeeklyContracts
    {
        public static readonly WeeklyChallengeDef[] Pool =
        {
            new WeeklyChallengeDef("wk_trades_6", 0, "旺市流水", "Busy Counter",
                "本周完成 6 笔有效卖货成交", "Complete 6 valid sales this week",
                6, 140, HextechItems.RerollCoin, "旺市印章", "Prosperity Seal"),

            new WeeklyChallengeDef("wk_accurate_4", 0, "火眼估价", "Sharp Appraisal",
                "本周完成 4 笔精准估价交易", "Complete 4 accurate appraisal deals",
                4, 130, HextechItems.RerollCoin, "鉴宝印章", "Appraiser Seal"),

            new WeeklyChallengeDef("wk_synergy_5", 1, "当票连环", "Synergy Chain",
                "任意流派羁绊生效时完成 5 笔成交", "Complete 5 sales while any Synergy is active",
                5, 120, HextechItems.ReforgeChip, "连环印章", "Chain Seal"),

            new WeeklyChallengeDef("wk_crit_2", 1, "收银机爆星", "Register Crit",
                "本周触发 2 次商业暴击或高额交易加成", "Trigger 2 trade crits or big deal bonuses",
                2, 150, HextechItems.StatAnvil, "暴击印章", "Crit Seal"),

            new WeeklyChallengeDef("wk_pandora_2", 2, "潘多拉验货单", "Pandora Inspection",
                "本周完成 2 次潘多拉夜间突变", "Complete 2 Pandora overnight mutations",
                2, 120, HextechItems.PrismCube, "炼金印章", "Alchemy Seal"),

            new WeeklyChallengeDef("wk_airdrop_2", 2, "空投签收单", "Airdrop Manifest",
                "本周获得或签收 2 件海克斯空投物品", "Receive or claim 2 Hextech airdrop items",
                2, 100, HextechItems.RerollCoin, "签收印章", "Manifest Seal"),

            new WeeklyChallengeDef("wk_scav_3", 2, "废土勘探", "Wasteland Survey",
                "本周完成 3 次外出拾荒", "Complete 3 wasteland scavenge runs",
                3, 110, HextechItems.RerollCoin, "勘探印章", "Survey Seal"),

            new WeeklyChallengeDef("wk_rent_clean", 0, "守约房客", "Model Tenant",
                "本周完成 3 笔成交且保持良好交租记录", "Complete 3 sales with clean rent standing",
                3, 150, HextechItems.PardonPass, "守约印章", "Tenant Seal")
        };

        public static WeeklyChallengeDef GetDef(string id)
        {
            for (int i = 0; i < Pool.Length; i++)
                if (Pool[i].Id == id) return Pool[i];
            return null;
        }

        public static string GetCommissionTitle(string key)
        {
            if (key == "landlord") return HextechLoc.T("房东委托 · 房契巡检", "Landlord · Deed Inspection");
            if (key == "workshop") return HextechLoc.T("维修站委托 · 旧件返工", "Workshop · Parts Rework");
            if (key == "blackmarket") return HextechLoc.T("黑市委托 · 暗盘撮合", "Black Market · Shadow Deal");
            return key;
        }

        public static string GetCommissionDesc(string key)
        {
            if (key == "landlord") return HextechLoc.T("本周完成 5 笔卖货维持稳定流水 → 赏金 120¢ + 房契印章", "Complete 5 sales for steady cashflow -> 120¢ + Deed Seal");
            if (key == "workshop") return HextechLoc.T("本周使用 1 次重铸或合成配方 → 赏金 100¢ + 刷新币", "Use 1 Reforge or Forge recipe -> 100¢ + Reroll Coin");
            if (key == "blackmarket") return HextechLoc.T("本周完成 2 笔高价(≥150¢)或黑市交易 → 赏金 130¢ + 豁免令", "Complete 2 high-value (>=150¢) or BM deals -> 130¢ + Pardon Pass");
            return string.Empty;
        }

        public static void EnsureWeekInitialized(HextechState state, int day)
        {
            if (state == null) return;
            if (string.IsNullOrEmpty(state.CampaignId))
                state.CampaignId = Guid.NewGuid().ToString("N").Substring(0, 8);
            if (state.WeekIndex <= 0) state.WeekIndex = Math.Max(1, ((Math.Max(1, day) - 1) / 7) + 1);
            if (state.WeeklyChallenges == null) state.WeeklyChallenges = new List<WeeklyChallengeRuntime>();
            if (state.FactionCommissions == null) state.FactionCommissions = new List<FactionCommissionRuntime>();
            if (state.WeeklyRewards == null) state.WeeklyRewards = new List<WeeklyRewardGrant>();
            if (state.WeeklyReports == null) state.WeeklyReports = new List<WeeklyReportSnapshot>();
            if (state.ClaimedWeeklyKeys == null) state.ClaimedWeeklyKeys = new List<string>();

            if (state.WeeklyChallenges.Count == 0)
            {
                GenerateDeterministicChallenges(state);
            }
            if (state.FactionCommissions.Count == 0)
            {
                state.FactionCommissions.Add(new FactionCommissionRuntime { FactionKey = "landlord", Target = 5 });
                state.FactionCommissions.Add(new FactionCommissionRuntime { FactionKey = "workshop", Target = 1 });
                state.FactionCommissions.Add(new FactionCommissionRuntime { FactionKey = "blackmarket", Target = 2 });
            }
            HextechLandlord.EnsureWeeklyRoll(state);
        }

        private static void GenerateDeterministicChallenges(HextechState state)
        {
            state.WeeklyChallenges.Clear();
            int seed = (state.CampaignId.GetHashCode() * 31) ^ (state.WeekIndex * 997);
            System.Random rng = new System.Random(seed);

            // 按 3 个类别（0经营 / 1流派 / 2探索）各抽 1 个，确保不重复且覆盖多元玩法
            for (int cat = 0; cat < 3; cat++)
            {
                List<WeeklyChallengeDef> candidates = new List<WeeklyChallengeDef>();
                for (int i = 0; i < Pool.Length; i++)
                    if (Pool[i].Category == cat) candidates.Add(Pool[i]);
                if (candidates.Count == 0) continue;
                WeeklyChallengeDef pick = candidates[rng.Next(candidates.Count)];
                state.WeeklyChallenges.Add(new WeeklyChallengeRuntime
                {
                    DefinitionId = pick.Id,
                    Slot = cat,
                    Progress = 0,
                    Target = pick.Target,
                    Completed = false,
                    RewardGranted = false
                });
            }
        }

        public static bool CanRerollSecondary(HextechState state)
        {
            return state != null && state.WeeklyRerollsUsed < 1 && state.WeeklyChallenges != null && state.WeeklyChallenges.Count >= 2;
        }

        public static bool RerollSecondaryChallenge(HextechState state)
        {
            if (!CanRerollSecondary(state)) return false;
            WeeklyChallengeRuntime cur = state.WeeklyChallenges[1];
            if (cur == null || cur.Completed) return false;

            HashSet<string> used = new HashSet<string>();
            foreach (WeeklyChallengeRuntime c in state.WeeklyChallenges)
                if (c != null) used.Add(c.DefinitionId);

            List<WeeklyChallengeDef> pool = new List<WeeklyChallengeDef>();
            for (int i = 0; i < Pool.Length; i++)
                if (!used.Contains(Pool[i].Id)) pool.Add(Pool[i]);
            if (pool.Count == 0) return false;

            WeeklyChallengeDef next = pool[UnityEngine.Random.Range(0, pool.Count)];
            cur.DefinitionId = next.Id;
            cur.Progress = 0;
            cur.Target = next.Target;
            cur.Completed = false;
            cur.RewardGranted = false;
            state.WeeklyRerollsUsed++;
            state.Save();
            HextechAudio.Play(HextechSfx.CardRefresh);
            if (HextechUI.Instance != null)
                HextechUI.Instance.ShowToast(
                    HextechLoc.T("副租约已重抽", "Secondary Contract Rerolled"),
                    HextechLoc.T($"新目标：{next.TitleZh}（{next.RuleZh}）", $"New goal: {next.TitleEn}"),
                    new Color(0.28f, 0.85f, 0.92f));
            return true;
        }

        public static void OnTradeCompleted(int baseValue, int bonusCash, bool isAccurate, bool isBlackMarket, bool isPlayerSold)
        {
            try
            {
                HextechState state = HextechState.Current;
                if (state == null || !isPlayerSold) return;
                EnsureWeekInitialized(state, StoreStation.GetDayCounter());

                state.WeeklyTradeCount++;
                state.WeeklyBonusCash += Math.Max(0, bonusCash);

                AdvanceChallenge(state, "wk_trades_6", 1);
                AdvanceChallenge(state, "wk_rent_clean", 1);
                if (isAccurate) AdvanceChallenge(state, "wk_accurate_4", 1);
                if (HextechSynergy.GetActiveSynergies(state).Count > 0) AdvanceChallenge(state, "wk_synergy_5", 1);
                if (bonusCash >= 120) AdvanceChallenge(state, "wk_crit_2", 1);

                AdvanceCommission(state, "landlord", 1);
                if (isBlackMarket || baseValue >= 150) AdvanceCommission(state, "blackmarket", 1);
            }
            catch (Exception ex) { HextechLog.Error("WeeklyContracts.OnTradeCompleted failed.", ex); }
        }

        public static void OnCritTriggered()
        {
            try
            {
                HextechState state = HextechState.Current;
                if (state == null) return;
                EnsureWeekInitialized(state, StoreStation.GetDayCounter());
                state.WeeklyCritCount++;
                AdvanceChallenge(state, "wk_crit_2", 1);
            }
            catch { }
        }

        public static void OnPandoraMutated(bool isJackpot)
        {
            try
            {
                HextechState state = HextechState.Current;
                if (state == null) return;
                EnsureWeekInitialized(state, StoreStation.GetDayCounter());
                if (isJackpot) state.WeeklyPandoraJackpots++;
                AdvanceChallenge(state, "wk_pandora_2", 1);
            }
            catch { }
        }

        public static void OnAirdropDelivered()
        {
            try
            {
                HextechState state = HextechState.Current;
                if (state == null) return;
                EnsureWeekInitialized(state, StoreStation.GetDayCounter());
                state.WeeklyAirdrops++;
                AdvanceChallenge(state, "wk_airdrop_2", 1);
            }
            catch { }
        }

        public static void OnScavengeRun()
        {
            try
            {
                HextechState state = HextechState.Current;
                if (state == null) return;
                EnsureWeekInitialized(state, StoreStation.GetDayCounter());
                AdvanceChallenge(state, "wk_scav_3", 1);
            }
            catch { }
        }

        public static void OnWorkshopAction()
        {
            try
            {
                HextechState state = HextechState.Current;
                if (state == null) return;
                EnsureWeekInitialized(state, StoreStation.GetDayCounter());
                AdvanceCommission(state, "workshop", 1);
            }
            catch { }
        }

        private static void AdvanceChallenge(HextechState state, string defId, int delta)
        {
            if (state.WeeklyChallenges == null) return;
            for (int i = 0; i < state.WeeklyChallenges.Count; i++)
            {
                WeeklyChallengeRuntime ch = state.WeeklyChallenges[i];
                if (ch == null || ch.DefinitionId != defId || ch.Completed) continue;
                ch.Progress = Math.Min(ch.Target, ch.Progress + delta);
                if (ch.Progress >= ch.Target)
                {
                    ch.Completed = true;
                    GrantChallengeRewardOnce(state, ch);
                }
            }
        }

        private static void AdvanceCommission(HextechState state, string factionKey, int delta)
        {
            if (state.FactionCommissions == null) return;
            for (int i = 0; i < state.FactionCommissions.Count; i++)
            {
                FactionCommissionRuntime cm = state.FactionCommissions[i];
                if (cm == null || cm.FactionKey != factionKey || cm.Completed) continue;
                cm.Progress = Math.Min(cm.Target, cm.Progress + delta);
                if (cm.Progress >= cm.Target)
                {
                    cm.Completed = true;
                    GrantCommissionRewardOnce(state, cm);
                }
            }
        }

        private static void GrantChallengeRewardOnce(HextechState state, WeeklyChallengeRuntime ch)
        {
            if (ch.RewardGranted) return;
            WeeklyChallengeDef def = GetDef(ch.DefinitionId);
            if (def == null) return;
            string claimKey = $"{state.CampaignId}/W{state.WeekIndex}/CH/{def.Id}";
            if (state.ClaimedWeeklyKeys.Contains(claimKey)) return;

            ch.RewardGranted = true;
            state.ClaimedWeeklyKeys.Add(claimKey);
            state.WeeklyRewards.Add(new WeeklyRewardGrant
            {
                ClaimKey = claimKey,
                TitleZh = $"周约达成 · {def.TitleZh}",
                TitleEn = $"Contract · {def.TitleEn}",
                CashAmount = def.CashReward,
                BonusItemId = def.ItemReward,
                SealNameZh = def.SealZh,
                SealNameEn = def.SealEn,
                Claimed = false
            });
            HextechAudio.Play(HextechSfx.PandoraGain);
            if (HextechUI.Instance != null)
                HextechUI.Instance.ShowToast(
                    HextechLoc.T($"★ 每周租约达成：{def.TitleZh}", $"★ Weekly Contract Done: {def.TitleEn}"),
                    HextechLoc.T("奖励已入库，按 F8 →「租约与财报」一键领取！", "Reward ready! Open F8 -> Contracts to claim."),
                    new Color(0.95f, 0.80f, 0.35f));
        }

        private static void GrantCommissionRewardOnce(HextechState state, FactionCommissionRuntime cm)
        {
            if (cm.RewardGranted) return;
            string claimKey = $"{state.CampaignId}/W{state.WeekIndex}/CM/{cm.FactionKey}";
            if (state.ClaimedWeeklyKeys.Contains(claimKey)) return;

            cm.RewardGranted = true;
            state.ClaimedWeeklyKeys.Add(claimKey);
            int cash = cm.FactionKey == "blackmarket" ? 130 : (cm.FactionKey == "landlord" ? 120 : 100);
            string item = cm.FactionKey == "blackmarket" ? HextechItems.PardonPass : (cm.FactionKey == "workshop" ? HextechItems.RerollCoin : string.Empty);
            string sealZh = cm.FactionKey == "landlord" ? "房契印章" : (cm.FactionKey == "workshop" ? "工坊印章" : "暗盘印章");
            string sealEn = cm.FactionKey == "landlord" ? "Deed Seal" : (cm.FactionKey == "workshop" ? "Forge Seal" : "Shadow Seal");

            state.WeeklyRewards.Add(new WeeklyRewardGrant
            {
                ClaimKey = claimKey,
                TitleZh = GetCommissionTitle(cm.FactionKey),
                TitleEn = GetCommissionTitle(cm.FactionKey),
                CashAmount = cash,
                BonusItemId = item,
                SealNameZh = sealZh,
                SealNameEn = sealEn,
                Claimed = false
            });
            HextechAudio.Play(HextechSfx.PandoraGain);
            if (HextechUI.Instance != null)
                HextechUI.Instance.ShowToast(
                    HextechLoc.T($"★ 势力委托完成：{GetCommissionTitle(cm.FactionKey)}", $"★ Commission Done: {GetCommissionTitle(cm.FactionKey)}"),
                    HextechLoc.T("按 F8 →「租约与财报」领取委托赏金！", "Open F8 -> Contracts to claim bounty!"),
                    new Color(0.28f, 0.85f, 0.92f));
            HextechLandlord.OnCommissionCompleted(state, cm.FactionKey);
        }

        public static int CountUnclaimedRewards(HextechState state)
        {
            if (state == null || state.WeeklyRewards == null) return 0;
            int cnt = 0;
            for (int i = 0; i < state.WeeklyRewards.Count; i++)
                if (state.WeeklyRewards[i] != null && !state.WeeklyRewards[i].Claimed) cnt++;
            return cnt;
        }

        public static int ClaimAllRewards(HextechState state)
        {
            if (state == null || state.WeeklyRewards == null || !PlayerStore.HasInstance) return 0;
            int claimed = 0;
            int totalCash = 0;
            for (int i = 0; i < state.WeeklyRewards.Count; i++)
            {
                WeeklyRewardGrant g = state.WeeklyRewards[i];
                if (g == null || g.Claimed) continue;
                g.Claimed = true;
                claimed++;
                if (g.CashAmount > 0)
                {
                    PlayerStore.Instance.playerCash += g.CashAmount;
                    totalCash += g.CashAmount;
                }
                if (!string.IsNullOrEmpty(g.BonusItemId))
                {
                    HextechItems.SpawnToShop(g.BonusItemId);
                }
            }
            if (claimed > 0)
            {
                state.Save();
                HextechAudio.Play(HextechSfx.PandoraJackpot);
                if (HextechUI.Instance != null)
                    HextechUI.Instance.ShowToast(
                        HextechLoc.T($"已领取 {claimed} 份租约/委托奖励！", $"Claimed {claimed} Contract Reward(s)!"),
                        HextechLoc.T($"总计入账 +{totalCash}¢（附带物品已发至背包/空投箱）", $"Total +{totalCash}¢ (items delivered safely)"),
                        new Color(0.95f, 0.80f, 0.35f));
            }
            return claimed;
        }

        /// <summary>
        /// 每周交租结算时冻结本周统计，生成《本周海克斯财报》快照并开启下一周新租约。
        /// </summary>
        public static void SettleWeekAndBuildReport(HextechState state, int day)
        {
            try
            {
                if (state == null) return;
                EnsureWeekInitialized(state, day);
                string receiptKey = $"{state.CampaignId}/SETTLED_W{state.WeekIndex}";
                if (state.ClaimedWeeklyKeys.Contains(receiptKey)) return;
                state.ClaimedWeeklyKeys.Add(receiptKey);

                int chDone = 0;
                List<string> seals = new List<string>();
                foreach (WeeklyChallengeRuntime c in state.WeeklyChallenges)
                {
                    if (c != null && c.Completed)
                    {
                        chDone++;
                        WeeklyChallengeDef def = GetDef(c.DefinitionId);
                        if (def != null) seals.Add(HextechLoc.T(def.SealZh, def.SealEn));
                    }
                }
                int cmDone = 0;
                foreach (FactionCommissionRuntime cm in state.FactionCommissions)
                    if (cm != null && cm.Completed) cmDone++;

                // 评选本周 MVP 海克斯
                string mvpId = string.Empty;
                int bestScore = -1;
                int mvpCash = 0;
                if (state.Stats != null)
                {
                    foreach (AugmentStatEntry e in state.Stats)
                    {
                        if (e == null || string.IsNullOrEmpty(e.AugmentId)) continue;
                        int score = Math.Max(0, e.CashEarned) + e.Triggers * 15;
                        if (score > bestScore)
                        {
                            bestScore = score;
                            mvpId = e.AugmentId;
                            mvpCash = e.CashEarned;
                        }
                    }
                }

                // 评定构筑评级 S / A / B
                bool hasTier4 = false;
                foreach (SynergyInfo s in HextechSynergy.All)
                    if (HextechSynergy.IsTier4Active(state, s.Id)) { hasTier4 = true; break; }
                string rating = (chDone >= 2 || (chDone >= 1 && (hasTier4 || state.WeeklyPandoraJackpots > 0)))
                    ? "S"
                    : (chDone >= 1 || cmDone >= 2 ? "A" : "B");

                WeeklyReportSnapshot snap = new WeeklyReportSnapshot
                {
                    WeekIndex = state.WeekIndex,
                    TradesCompleted = state.WeeklyTradeCount,
                    BonusCashEarned = state.WeeklyBonusCash,
                    CritCount = state.WeeklyCritCount,
                    PandoraJackpots = state.WeeklyPandoraJackpots,
                    AirdropsClaimed = state.WeeklyAirdrops,
                    ChallengesCompleted = chDone,
                    CommissionsCompleted = cmDone,
                    MvpAugmentId = mvpId,
                    MvpCash = mvpCash,
                    Rating = rating,
                    Seals = seals
                };
                state.WeeklyReports.Insert(0, snap);
                while (state.WeeklyReports.Count > 6) state.WeeklyReports.RemoveAt(state.WeeklyReports.Count - 1);

                // 开启下一周
                state.WeekIndex++;
                state.WeeklyTradeCount = 0;
                state.WeeklyBonusCash = 0;
                state.WeeklyCritCount = 0;
                state.WeeklyPandoraJackpots = 0;
                state.WeeklyAirdrops = 0;
                state.WeeklyRerollsUsed = 0;
                GenerateDeterministicChallenges(state);
                state.FactionCommissions.Clear();
                state.FactionCommissions.Add(new FactionCommissionRuntime { FactionKey = "landlord", Target = 5 });
                state.FactionCommissions.Add(new FactionCommissionRuntime { FactionKey = "workshop", Target = 1 });
                state.FactionCommissions.Add(new FactionCommissionRuntime { FactionKey = "blackmarket", Target = 2 });

                state.Save();
                if (HextechUI.Instance != null)
                    HextechUI.Instance.ShowToast(
                        HextechLoc.T($"★ 第 {snap.WeekIndex} 周海克斯财报已封档！评级：{rating}", $"★ Week {snap.WeekIndex} Report Sealed! Rank: {rating}"),
                        HextechLoc.T("按 F8 →「租约与财报」查看本周 MVP 与新一轮租约！", "Open F8 -> Contracts to view MVP & new weekly contracts!"),
                        new Color(0.84f, 0.50f, 1f));
            }
            catch (Exception ex) { HextechLog.Error("SettleWeekAndBuildReport failed.", ex); }
        }
    }
}
