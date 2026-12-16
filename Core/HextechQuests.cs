using System;
using System.Collections.Generic;
using UnityEngine;

namespace DeepSpaceHextech
{
    public sealed class QuestDefinition
    {
        public readonly string AugmentId;
        public readonly int Target;
        public readonly string ShortGoalZh;
        public readonly string ShortGoalEn;
        public readonly string AwakenedNameZh;
        public readonly string AwakenedNameEn;
        public readonly string RewardItemId;

        public QuestDefinition(string augmentId, int target, string goalZh, string goalEn, string awakeZh, string awakeEn, string rewardItemId)
        {
            AugmentId = augmentId;
            Target = target;
            ShortGoalZh = goalZh;
            ShortGoalEn = goalEn;
            AwakenedNameZh = awakeZh;
            AwakenedNameEn = awakeEn;
            RewardItemId = rewardItemId;
        }
    }

    /// <summary>
    /// v2.0.0 任务觉醒系统：5 张成长型觉醒海克斯，进度满时当场金光觉醒并空投专属藏品。
    /// </summary>
    internal static class HextechQuests
    {
        public static readonly QuestDefinition[] All =
        {
            new QuestDefinition("quest_appraisal_master", 10, "精准交易", "Accurate Trades", "【已觉醒】鉴宝宗师", "[Awakened] Master Appraiser", HextechItems.AbacusChip),
            new QuestDefinition("quest_blackmarket_broker", 3, "零罚过搜查", "Clean Raids", "【已觉醒】暗网掮客", "[Awakened] Darknet Broker", HextechItems.PardonPass),
            new QuestDefinition("quest_arms_tycoon", 15, "售出枪械/弹盒", "Arms/Ammo Sold", "【已觉醒】军火巨头", "[Awakened] Arms Tycoon", HextechItems.PrecisionGear),
            new QuestDefinition("quest_void_alchemist", 5, "潘多拉突变", "Pandora Mutations", "【已觉醒】虚空炼金师", "[Awakened] Void Alchemist", HextechItems.PrismCube),
            new QuestDefinition("quest_wasteland_king", 12, "外出拾荒", "Scavenge Runs", "【已觉醒】废土之王", "[Awakened] Wasteland King", HextechItems.StarCompass)
        };

        public static QuestDefinition GetDef(string augmentId)
        {
            for (int i = 0; i < All.Length; i++)
                if (All[i].AugmentId == augmentId) return All[i];
            return null;
        }

        public static void Advance(string augmentId, int delta = 1)
        {
            try
            {
                HextechState state = HextechState.Current;
                if (state == null || delta <= 0 || !state.Has(augmentId)) return;
                QuestDefinition def = GetDef(augmentId);
                if (def == null) return;

                QuestProgressEntry entry = state.GetOrCreateQuest(augmentId);
                if (entry.Awakened) return;

                entry.Progress = Math.Min(def.Target, entry.Progress + delta);
                state.RecordStat(augmentId, 0);

                if (entry.Progress >= def.Target)
                {
                    entry.Awakened = true;
                    HextechAudio.Play(HextechSfx.PandoraJackpot);
                    if (!string.IsNullOrEmpty(def.RewardItemId))
                        HextechItems.SpawnToShop(def.RewardItemId);

                    if (HextechUI.Instance != null)
                        HextechUI.Instance.ShowToast(
                            HextechLoc.T($"★ 海克斯觉醒：{def.AwakenedNameZh}", $"★ Awakened: {def.AwakenedNameEn}"),
                            HextechLoc.T("任务圆满完成！终极形态已激活并空投专属奖励！", "Quest complete! Ultimate form unlocked & reward dropped!"),
                            new Color(0.98f, 0.80f, 0.32f));

                    int awakenedCount = 0;
                    foreach (QuestProgressEntry q in state.QuestProgress)
                        if (q != null && q.Awakened) awakenedCount++;
                    HextechCodexStore.UnlockAchievement("ach_first_awaken", "完成首次海克斯任务觉醒", "Completed first Hextech Quest Awakening");
                    if (awakenedCount >= 2)
                        HextechCodexStore.UnlockAchievement("ach_two_awaken", "单局完成 2 张海克斯觉醒", "Awakened 2 Hextech Quests in one run");
                }
                state.Save();
            }
            catch (Exception ex)
            {
                HextechLog.Error("HextechQuests.Advance failed: " + augmentId, ex);
            }
        }

        public static List<QuestDefinition> GetActiveQuests(HextechState state)
        {
            List<QuestDefinition> list = new List<QuestDefinition>();
            if (state == null) return list;
            for (int i = 0; i < All.Length; i++)
                if (state.Has(All[i].AugmentId)) list.Add(All[i]);
            return list;
        }
    }
}
