using System;
using System.Collections.Generic;
using UnityEngine;

namespace DeepSpaceHextech
{
    public sealed class SynergyInfo
    {
        public readonly string Id;
        public readonly string Name;
        public readonly string NameEn;
        public readonly string CategoryKey;
        public readonly int RequiredCount;
        public readonly string Description;
        public readonly string DescriptionEn;
        public readonly string Tier4Name;
        public readonly string Tier4NameEn;
        public readonly string Tier4Desc;
        public readonly string Tier4DescEn;

        public SynergyInfo(string id, string name, string nameEn, string categoryKey, int requiredCount,
            string desc, string descEn, string t4Name, string t4NameEn, string t4Desc, string t4DescEn)
        {
            Id = id;
            Name = name;
            NameEn = nameEn;
            CategoryKey = categoryKey;
            RequiredCount = requiredCount;
            Description = desc;
            DescriptionEn = descEn;
            Tier4Name = t4Name;
            Tier4NameEn = t4NameEn;
            Tier4Desc = t4Desc;
            Tier4DescEn = t4DescEn;
        }
    }

    public sealed class ComboInfo
    {
        public readonly string Id;
        public readonly string CardA;
        public readonly string CardB;
        public readonly string NameZh;
        public readonly string NameEn;
        public readonly string DescZh;
        public readonly string DescEn;

        public ComboInfo(string id, string cardA, string cardB, string nameZh, string nameEn, string descZh, string descEn)
        {
            Id = id;
            CardA = cardA;
            CardB = cardB;
            NameZh = nameZh;
            NameEn = nameEn;
            DescZh = descZh;
            DescEn = descEn;
        }
    }

    internal static class HextechSynergy
    {
        public static readonly SynergyInfo[] All =
        {
            new SynergyInfo("syn_appraisal", "鉴宝宗师", "Master Appraiser", "鉴宝流", 2,
                "精准交易后额外 +2 派系声望，估值容错再 +8%",
                "Accurate trades grant +2 faction rep and +8% appraisal tolerance",
                "真理之眼 (4彩)", "Eye of Truth (4 Prismatic)",
                "每日首位顾客必带高稀有品；卖货暴击率额外 +15%（无珠光自带 20% 小暴击）",
                "First daily client brings rare loot; +15% trade crit (or 20% base mini-crit)"),

            new SynergyInfo("syn_blackmarket", "黑市霸主", "Underworld Boss", "黑市流", 2,
                "违禁/改标交易利润再 +15%，治安搜查压力降低",
                "+15% black market / mislabelled profit, reduced inspection pressure",
                "空间站暗皇 (4彩)", "Station Shadow Emperor (4 Prismatic)",
                "治安搜查罚款直降 75%（暗中买通放行），黑市交易额外再 +15%",
                "Bribe inspectors automatically (-75% fines) and extra +15% black market profit"),

            new SynergyInfo("syn_industry", "工业巨擘", "Industrial Titan", "产线流", 2,
                "机器水电维护费再 -15%，工业超频双倍产出率再 +10%",
                "-15% machine upkeep, +10% overclock double-output chance",
                "精密智造 (4彩)", "Precision Foundry (4 Prismatic)",
                "每夜打烊自动免费修复 1 台受损机器，且所有产线加工速度再 +25%",
                "Auto-repairs 1 broken machine every night and +25% production speed"),

            new SynergyInfo("syn_scavenge", "废土拾荒王", "Wasteland Scav King", "拾荒流", 2,
                "每日拾荒次数 +1，且拾荒受伤概率降低 50%",
                "+1 daily scavenge attempt, -50% scavenge wound chance",
                "废土领主 (4彩)", "Wasteland Overlord (4 Prismatic)",
                "完全免疫拾荒重伤，且每日晨间保底额外送 1 件高价值废土战利品",
                "Immune to major scavenge wounds; guaranteed bonus rare scrap every morning"),

            new SynergyInfo("syn_gambler", "深空赌神", "Cosmic High Roller", "经济赌狗流", 2,
                "潘多拉大爆概率升至 25%，海克斯刷新免单率再 +10%",
                "Pandora jackpot 25%, +10% free reroll chance",
                "黄金时代·终章 (4彩)", "Golden Finale (4 Prismatic)",
                "海克斯刷新永久半价，神秘行商全场 8 折，每日额外 +50¢ 分红",
                "50% off Hextech rerolls, 20% off Mystery Merchant, +50¢ daily dividend")
        };

        public static readonly ComboInfo[] Combos =
        {
            new ComboInfo("combo_weak_spot", "prismatic_all_seeing_eye", "prismatic_jeweled_gauntlet",
                "洞察弱点", "Weak Spot Insight",
                "全知义眼 + 珠光护手：卖货商业暴击概率额外 +15%！",
                "All-Seeing Eye + Jeweled Gauntlet: +15% extra trade crit chance!"),

            new ComboInfo("combo_arms_godfather", "prismatic_lord_of_war", "gold_ammo_magician",
                "军火教父", "Lord of Munitions",
                "战争之王 + 弹盒魔术师：合规满装弹盒触发战利品补给的概率升至 40%！",
                "Lord of War + Ammo Magician: 40% bonus loot chance on accurate ammo boxes!"),

            new ComboInfo("combo_chaos_forge", "prismatic_pandora_pawn", "prismatic_transmute_chaos",
                "混沌熔炉", "Chaos Furnace",
                "潘多拉的当铺 + 质变：混沌：潘多拉大爆时有 20% 概率双倍出货！",
                "Pandora's Pawn + Transmute Chaos: 20% chance for double Pandora jackpot!"),

            new ComboInfo("combo_both_sides", "prismatic_station_godfather", "gold_informant_tip",
                "黑白通吃", "Both Sides of the Law",
                "空间站教父 + 线人通风：治安预警当天黑市顾客出价额外 +15%！",
                "Station Godfather + Informant Tip: +15% black market bonus on raid warning days!"),

            new ComboInfo("combo_lights_out", "prismatic_automation_empire", "gold_industrial_overclock",
                "黑灯工厂", "Lights-Out Factory",
                "自动化帝国 + 工业超频：所有产线速度额外 +15% 且夜间货架成交率小幅提升！",
                "Automation Empire + Industrial Overclock: +15% speed & better night shelf sales!"),

            new ComboInfo("combo_abyss_capital", "prismatic_cyber_overdraft", "prismatic_ominous_pact",
                "深渊资本", "Abyssal Capital",
                "赛博信用透支 + 不祥契约：负余额透支每日利息减半！",
                "Cyber Overdraft + Ominous Pact: Daily overdraft interest halved!")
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
            if (!string.IsNullOrEmpty(state.ActiveEmblemCategory) && state.ActiveEmblemCategory == categoryKey)
                count++;
            return count;
        }

        public static bool IsActive(string synergyId) { return IsActive(HextechState.Current, synergyId); }
        public static bool IsTier4Active(string synergyId) { return IsTier4Active(HextechState.Current, synergyId); }

        public static bool IsActive(HextechState state, string synergyId)
        {
            if (state == null) return false;
            foreach (SynergyInfo s in All)
                if (s.Id == synergyId) return GetCount(state, s.CategoryKey) >= s.RequiredCount;
            return false;
        }

        public static bool IsTier4Active(HextechState state, string synergyId)
        {
            if (state == null) return false;
            foreach (SynergyInfo s in All)
                if (s.Id == synergyId) return GetCount(state, s.CategoryKey) >= 4;
            return false;
        }

        public static bool IsComboActive(string comboId) { return IsComboActive(HextechState.Current, comboId); }

        public static bool IsComboActive(HextechState state, string comboId)
        {
            if (state == null) return false;
            foreach (ComboInfo c in Combos)
                if (c.Id == comboId) return state.Has(c.CardA) && state.Has(c.CardB);
            return false;
        }

        public static List<ComboInfo> GetActiveCombos(HextechState state)
        {
            List<ComboInfo> list = new List<ComboInfo>();
            if (state == null) return list;
            foreach (ComboInfo c in Combos)
                if (state.Has(c.CardA) && state.Has(c.CardB)) list.Add(c);
            return list;
        }

        public static void CheckNewCombosAndTier4(HextechState state)
        {
            if (state == null) return;
            foreach (ComboInfo c in Combos)
            {
                if (state.Has(c.CardA) && state.Has(c.CardB) && !state.NotifiedCombos.Contains(c.Id))
                {
                    state.NotifiedCombos.Add(c.Id);
                    HextechAudio.Play(HextechSfx.PandoraJackpot);
                    if (HextechUI.Instance != null)
                        HextechUI.Instance.ShowToast(
                            HextechLoc.T($"★ 隐藏组合技激活：{c.NameZh}", $"★ Hidden Combo: {c.NameEn}"),
                            HextechLoc.T(c.DescZh, c.DescEn),
                            new Color(0.84f, 0.52f, 1f));
                    HextechCodexStore.UnlockAchievement("ach_first_combo", "发现首个双卡隐藏组合技", "Discovered first hidden duo combo");
                }
            }
            foreach (SynergyInfo s in All)
            {
                if (GetCount(state, s.CategoryKey) >= 4)
                {
                    HextechCodexStore.UnlockAchievement("ach_tier4_" + s.Id, $"达成 4 级棱彩羁绊：{s.Tier4Name}", $"Reached Tier-4 Prismatic: {s.Tier4NameEn}");
                }
            }
        }

        public static List<SynergyInfo> GetActiveSynergies(HextechState state)
        {
            List<SynergyInfo> list = new List<SynergyInfo>();
            if (state == null) return list;
            foreach (SynergyInfo s in All)
                if (GetCount(state, s.CategoryKey) >= s.RequiredCount) list.Add(s);
            return list;
        }

        private static bool MatchCategory(string cardCategory, string key)
        {
            if (string.IsNullOrEmpty(cardCategory) || string.IsNullOrEmpty(key)) return false;
            if (key == "鉴宝流") return cardCategory.Contains("鉴宝") || cardCategory.Contains("柜台");
            if (key == "黑市流") return cardCategory.Contains("黑市") || cardCategory.Contains("走私");
            if (key == "产线流") return cardCategory.Contains("工业") || cardCategory.Contains("产线") || cardCategory.Contains("枪匠") || cardCategory.Contains("育种");
            if (key == "拾荒流") return cardCategory.Contains("拾荒") || cardCategory.Contains("废料");
            if (key == "经济赌狗流") return cardCategory.Contains("经济") || cardCategory.Contains("赌狗") || cardCategory.Contains("整活") || cardCategory.Contains("豪赌");
            return cardCategory.Contains(key);
        }
    }
}
