using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Localization;

namespace DeepSpaceHextech
{
    /// <summary>
    /// 中英文双语自动适配：自动跟随游戏当前语言（ModHelper.GetCurrentLocale）。
    /// </summary>
    internal static class HextechLoc
    {
        public static bool IsChinese
        {
            get
            {
                try
                {
                    Locale locale = ModHelper.GetCurrentLocale();
                    if (locale != null)
                    {
                        string code = locale.Identifier.Code ?? string.Empty;
                        return code.IndexOf("zh", StringComparison.OrdinalIgnoreCase) >= 0;
                    }
                }
                catch { }
                return Application.systemLanguage == SystemLanguage.Chinese
                    || Application.systemLanguage == SystemLanguage.ChineseSimplified
                    || Application.systemLanguage == SystemLanguage.ChineseTraditional;
            }
        }

        public static string T(string zh, string en)
        {
            return IsChinese ? zh : en;
        }

        private static readonly Dictionary<string, (string name, string cat, string desc)> EnCards =
            new Dictionary<string, (string, string, string)>
        {
            { "silver_eagle_eye", ("Eagle Eye", "Appraisal", "Expands appraisal tolerance by 20%, making Perfect Appraisals easier to trigger.") },
            { "silver_first_blood", ("First Blood", "Appraisal", "Your first customer each day yields +20% extra cash profit (capped at +250¢).") },
            { "gold_master_haggler", ("Master Haggler", "Appraisal", "Boosts bargain success rate by +25% and reduces customer walk-out chance.") },
            { "gold_appraisal_dividend", ("Appraisal Dividend", "Appraisal", "Perfect Appraisals grant +10% of the item's true value in bonus cash (cap 300¢).") },
            { "prismatic_all_seeing_eye", ("All-Seeing Eye", "Appraisal", "Reveals true value & label authenticity on tooltips. Upkeep: 30 + 5% rent/day.") },

            { "silver_wipe_prints", ("Wipe Prints", "Black Market", "Reduces crime evidence gained from illicit deals by 25%.") },
            { "gold_counterfeit_master", ("Counterfeit Master", "Black Market", "Relabeled items are 60% less likely to be caught and sell for +20% more.") },
            { "gold_informant_tip", ("Informant Tip", "Black Market", "Warns you 1 day in advance before Security dispatches an inspection officer.") },
            { "prismatic_station_godfather", ("Station Godfather", "Black Market", "Crime no longer triggers fines; Black Market buyers pay up to +40% more based on crime (Security rep drops).") },

            { "silver_eco_retrofit", ("Eco Retrofit", "Industry", "Reduces daily power and janitorial service costs by 25%.") },
            { "gold_super_shelf", ("Super Shelf", "Industry", "Increases vending machine nightly sale chance by +25%.") },
            { "gold_industrial_overclock", ("Industrial Overclock", "Industry", "Machines have a 35% chance for bonus progress and 25% chance for double output.") },
            { "gold_arms_dealer", ("Arms Dealer", "Industry", "Guns & ammo sell for +15% more, with a 15% chance to save materials when crafting.") },
            { "prismatic_automation_empire", ("Automation Empire", "Industry", "Automatically collects finished machine outputs into storage each night safely.") },

            { "silver_smooth_talker", ("Smooth Talker", "Factions", "Increases all positive faction reputation gains by +25%.") },
            { "silver_cyber_grid", ("Cyber Grid", "Factions", "Cuts nightly insurance cost by 50% (auto-excluded if you start with Alert perk).") },
            { "gold_vip_client", ("VIP Clientele", "Factions", "Guarantees at least 1 wealthy/high-tier customer visits your shop each day.") },
            { "prismatic_tycoon", ("Station Tycoon", "Factions", "Each high-reputation faction pays daily dividends (up to 250¢/day).") },

            { "gold_compound_interest", ("Compound Interest", "Economy", "Earn 3% daily interest on your current cash balance (capped at 300¢/day).") },
            { "gold_landlord_bane", ("Landlord's Bane", "Economy", "Instantly refunds 40% of current rent and halves the next rent increase.") },
            { "prismatic_all_in", ("All-In Gamble", "Economy", "Gain 1.5x rent cash (500–5000¢) + 2 rare items, but pay mandatory doubled protection for 5 days.") },
            { "prismatic_pandora_pawn", ("Pandora's Pawn", "Economy", "Unlocks a native 4x3 drag-and-drop cabinet. Mutates 1 item every night: 20% Jackpot / 50% Gain / 20% Loss / 10% Scrap.") },
            { "prismatic_prism_ticket", ("Prismatic Ticket", "Economy", "+1 free card reroll per offer, and paid rerolls have a 45% chance to be free.") },
            { "prismatic_black_friday", ("Black Friday", "Economy", "Every Friday: 100% vending sale rate & extra customers, with a 10% storewide discount.") },

            { "silver_scavenger_1", ("Scavenger I", "Scavenging", "Gain +3% to +8% random daily scavenging bonus luck (announced each morning).") },
            { "gold_scavenger_2", ("Scavenger II", "Scavenging", "Gain +8% to +18% random daily scavenging bonus luck (upgrades Scavenger I).") },
            { "gold_scrap_alchemy", ("Scrap Alchemy", "Scavenging", "Salvaging scrap yields +40% bonus value in cash (capped at +220¢).") },
            { "prismatic_scavenger_3", ("Scavenger III", "Scavenging", "Gain +15% to +30% daily luck plus 1 guaranteed bonus rare loot per day (upgrades I/II).") },

            { "gold_gene_mutator", ("Gene Mutator", "Industry", "Animals & aquaculture recover extra health and gain bonus value each night.") },
            { "prismatic_cyber_overdraft", ("Credit Overdraft", "Economy", "Spend down to -2,000¢ without running out of cash (5% daily interest while negative).") },
            { "prismatic_mirror_cloner", ("Mirror Cloner", "Economy", "Clones a random owned Silver or Gold augment, boosting its core effect to 1.75x!") }
        };

        public static string CardName(HextechCard c)
        {
            if (c == null) return string.Empty;
            if (!IsChinese && EnCards.TryGetValue(c.Id, out var en)) return en.name;
            return c.Name;
        }

        public static string CardCategory(HextechCard c)
        {
            if (c == null) return string.Empty;
            if (!IsChinese && EnCards.TryGetValue(c.Id, out var en)) return en.cat;
            return c.Category;
        }

        public static string CardDesc(HextechCard c)
        {
            if (c == null) return string.Empty;
            if (!IsChinese && EnCards.TryGetValue(c.Id, out var en)) return en.desc;
            return c.Description;
        }

        public static string SynergyName(SynergyInfo s)
        {
            if (s == null) return string.Empty;
            if (IsChinese) return s.Name;
            switch (s.Id)
            {
                case "syn_appraisal": return "Master Appraiser";
                case "syn_blackmarket": return "Underworld King";
                case "syn_industry": return "Industrial Giant";
                case "syn_scavenge": return "Wasteland King";
                case "syn_gambler": return "High Roller";
                default: return s.Name;
            }
        }

        public static string SynergyDesc(SynergyInfo s)
        {
            if (s == null) return string.Empty;
            if (IsChinese) return s.Description;
            switch (s.Id)
            {
                case "syn_appraisal": return "Accurate trades grant +2 bonus faction reputation.";
                case "syn_blackmarket": return "Illicit/relabeled deals grant +15% extra cash (cap 200¢).";
                case "syn_industry": return "-15% extra service upkeep & +10% Overclock double-output chance.";
                case "syn_scavenge": return "+1 daily scavenging attempt & -50% injury chance.";
                case "syn_gambler": return "Pandora Jackpot rises to 25% & +10% free reroll chance.";
                default: return s.Description;
            }
        }
    }
}
