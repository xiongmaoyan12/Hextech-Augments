using System;
using System.Collections.Generic;

namespace DeepSpaceHextech
{
    public sealed class SynergyInfo
    {
        public readonly string Id;
        public readonly string Name;
        public readonly string CategoryKey;
        public readonly int RequiredCount;
        public readonly string Description;

        public SynergyInfo(string id, string name, string categoryKey, int requiredCount, string description)
        {
            Id = id;
            Name = name;
            CategoryKey = categoryKey;
            RequiredCount = requiredCount;
            Description = description;
        }
    }

    internal static class HextechSynergy
    {
        public static readonly SynergyInfo[] All =
        {
            new SynergyInfo("syn_appraisal", "鉴宝宗师", "鉴宝流", 2, "精准交易后额外提升当前派系 +2 声望"),
            new SynergyInfo("syn_blackmarket", "黑市霸主", "黑市流", 2, "违禁/改标交易利润再 +15%，治安搜查压力降低"),
            new SynergyInfo("syn_industry", "工业巨擘", "产线流", 2, "机器水电维护费再 -15%，工业超频双倍产出率再 +10%"),
            new SynergyInfo("syn_scavenge", "废土拾荒王", "拾荒流", 2, "每日拾荒次数 +1，且拾荒受伤概率降低 50%"),
            new SynergyInfo("syn_gambler", "深空赌神", "经济赌狗流", 2, "潘多拉大爆概率升至 25%，海克斯刷新免单率再 +10%")
        };

        public static int GetCount(HextechState state, string categoryKey)
        {
            if (state == null || state.SelectedIds == null) return 0;
            int count = 0;
            foreach (string id in state.SelectedIds)
            {
                HextechCard card = AugmentCatalog.Get(id);
                if (card != null && MatchCategory(card.Category, categoryKey)) count++;
            }
            return count;
        }

        public static bool IsActive(string synergyId)
        {
            return IsActive(HextechState.Current, synergyId);
        }

        public static bool IsActive(HextechState state, string synergyId)
        {
            if (state == null) return false;
            foreach (SynergyInfo s in All)
            {
                if (s.Id == synergyId) return GetCount(state, s.CategoryKey) >= s.RequiredCount;
            }
            return false;
        }

        public static List<SynergyInfo> GetActiveSynergies(HextechState state)
        {
            List<SynergyInfo> list = new List<SynergyInfo>();
            if (state == null) return list;
            foreach (SynergyInfo s in All)
            {
                if (GetCount(state, s.CategoryKey) >= s.RequiredCount) list.Add(s);
            }
            return list;
        }

        private static bool MatchCategory(string cardCategory, string key)
        {
            if (string.IsNullOrEmpty(cardCategory) || string.IsNullOrEmpty(key)) return false;
            if (key == "鉴宝流") return cardCategory.Contains("鉴宝") || cardCategory.Contains("柜台");
            if (key == "黑市流") return cardCategory.Contains("黑市") || cardCategory.Contains("走私");
            if (key == "产线流") return cardCategory.Contains("工业") || cardCategory.Contains("产线") || cardCategory.Contains("枪匠") || cardCategory.Contains("育种");
            if (key == "拾荒流") return cardCategory.Contains("拾荒") || cardCategory.Contains("废料");
            if (key == "经济赌狗流") return cardCategory.Contains("经济") || cardCategory.Contains("赌狗") || cardCategory.Contains("整活");
            return cardCategory.Contains(key);
        }
    }
}
