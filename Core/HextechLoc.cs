using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Localization;

namespace DeepSpaceHextech
{
    /// <summary>
    /// 中英文双语自动适配 + 全 43 张海克斯趣味旁白（Flavor Text）。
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

        public static string T(string zh, string en) => IsChinese ? zh : en;

        private static readonly Dictionary<string, (string name, string cat, string desc)> EnCards =
            new Dictionary<string, (string, string, string)>
        {
            { "silver_eagle_eye", ("Eagle Eye", "Appraisal", "Expands appraisal tolerance by 20%, making Perfect Appraisals easier.") },
            { "silver_first_blood", ("First Blood", "Appraisal", "Your first customer each day yields +20% extra profit (cap +250¢).") },
            { "gold_master_haggler", ("Master Haggler", "Appraisal", "Boosts bargain success by +25% and reduces customer walk-out chance.") },
            { "gold_appraisal_dividend", ("Appraisal Dividend", "Appraisal", "Perfect Appraisals grant +10% item value in bonus cash (cap 300¢).") },
            { "prismatic_all_seeing_eye", ("All-Seeing Eye", "Appraisal", "Reveals true value & label authenticity on tooltips. Upkeep: 30 + 5% rent/day.") },

            { "silver_wipe_prints", ("Wipe Prints", "Black Market", "Reduces crime evidence gained from illicit deals by 25%.") },
            { "gold_counterfeit_master", ("Counterfeit Master", "Black Market", "Relabeled items are 60% less likely to be caught and sell for +20% more.") },
            { "gold_informant_tip", ("Informant Tip", "Black Market", "Warns you 1 day in advance before Security dispatches an inspection officer.") },
            { "prismatic_station_godfather", ("Station Godfather", "Black Market", "Crime no longer triggers fines; Black Market buyers pay up to +40% more (Security rep drops).") },

            { "silver_eco_retrofit", ("Eco Retrofit", "Industry", "Reduces daily power and janitorial service costs by 25%.") },
            { "gold_super_shelf", ("Super Shelf", "Industry", "Increases vending machine nightly sale chance by +25%.") },
            { "gold_industrial_overclock", ("Industrial Overclock", "Industry", "Machines have 35% chance for bonus progress and 25% chance for double output.") },
            { "gold_arms_dealer", ("Arms Dealer", "Industry", "Guns & ammo sell for +15% more, with 15% chance to save crafting materials.") },
            { "prismatic_automation_empire", ("Automation Empire", "Industry", "Automatically collects finished machine outputs into storage each night safely.") },

            { "silver_smooth_talker", ("Smooth Talker", "Factions", "Increases all positive faction reputation gains by +25%.") },
            { "silver_cyber_grid", ("Cyber Grid", "Factions", "Cuts nightly insurance cost by 50% (auto-excluded with Alert perk).") },
            { "gold_vip_client", ("VIP Clientele", "Factions", "Guarantees at least 1 wealthy/high-tier customer visits each day.") },
            { "prismatic_tycoon", ("Station Tycoon", "Factions", "Each high-reputation faction pays daily dividends (up to 250¢/day).") },

            { "gold_compound_interest", ("Compound Interest", "Economy", "Earn 3% daily interest on your current cash balance (cap 300¢/day).") },
            { "gold_landlord_bane", ("Landlord's Bane", "Economy", "Instantly refunds 40% of current rent and halves the next rent increase.") },
            { "prismatic_all_in", ("All-In Gamble", "Economy", "Gain 1.5x rent cash (500–5000¢) + 2 rare items, but pay mandatory doubled protection for 5 days.") },
            { "prismatic_pandora_pawn", ("Pandora's Pawn", "Economy", "Unlocks a native 4x3 drag-and-drop cabinet. Mutates 1 item nightly: 20% Jackpot / 50% Gain / 20% Loss / 10% Scrap.") },
            { "prismatic_prism_ticket", ("Prismatic Ticket", "Economy", "+1 free card reroll per offer; paid rerolls have 45% chance to be free.") },
            { "prismatic_black_friday", ("Black Friday", "Economy", "Every Friday: 100% vending sale rate & extra customers, with a 10% storewide discount.") },

            { "silver_scavenger_1", ("Scavenger I", "Scavenging", "Gain +3% to +8% random daily scavenging bonus luck (announced each morning).") },
            { "gold_scavenger_2", ("Scavenger II", "Scavenging", "Gain +8% to +18% random daily scavenging bonus luck (upgrades Scavenger I).") },
            { "gold_scrap_alchemy", ("Scrap Alchemy", "Scavenging", "Salvaging scrap yields +40% bonus value in cash (cap +220¢).") },
            { "prismatic_scavenger_3", ("Scavenger III", "Scavenging", "Gain +15% to +30% daily luck plus 1 guaranteed bonus rare loot per day.") },

            { "gold_gene_mutator", ("Gene Mutator", "Industry", "Animals & aquaculture recover extra health and gain bonus value each night.") },
            { "prismatic_cyber_overdraft", ("Credit Overdraft", "Economy", "Spend down to -2,000¢ without running out of cash (5% daily interest while negative).") },
            { "prismatic_mirror_cloner", ("Mirror Cloner", "Economy", "Clones a random owned Silver or Gold augment, boosting its core effect to 1.75x!") },

            { "silver_handy_refurbish", ("Handy Refurbish", "Gunsmith", "+25% gun refurbishment/repair success rate with extra post-repair value.") },
            { "gold_gunsmith_artisan", ("Gunsmith Artisan", "Gunsmith", "Gun orders and custom gun sales grant +20% bonus bounty (cap +350¢).") },
            { "gold_ammo_magician", ("Ammo Magician", "Gunsmith", "35% lower chance for customers to expose mixed/short ammo boxes; full boxes sell +15%.") },
            { "prismatic_lord_of_war", ("Lord of War", "Gunsmith", "25% chance to gain bonus ammo or gun parts when selling guns/ammo; better disassembly.") },

            { "prismatic_transmute_chaos", ("Transmute: Chaos", "Economy", "Instantly gain 2 completely random other augments (ignores cap, pure chaos!).") },
            { "prismatic_jeweled_gauntlet", ("Jeweled Gauntlet", "Appraisal", "25% chance for any trade profit to CRIT for 1.5x profit (bonus capped at +400¢).") },
            { "prismatic_ominous_pact", ("Ominous Pact", "Economy", "Lower cash grants up to +35% trade profit & bargain boost; free power below 200¢.") },
            { "gold_contract_killer", ("Contract Killer", "Factions", "Marks 1 random faction each day; trades with them grant +25% bounty (cap +200¢).") },
            { "prismatic_fortune_anvil", ("Fortune Anvil", "Economy", "Grants a Hextech Stat Anvil now and every 3 days for permanent shop buffs (max 10).") },

            { "prismatic_devil_pawn", ("Devil's Ticket", "Economy", "Immediately trigger an extra Hextech 3-card offer! Cost: +15% permanent weekly rent.") },
            { "prismatic_mad_scientist", ("Mad Scientist", "Industry", "Each night, active machines have 40% chance to finish instantly, but 10% chance to break.") },
            { "silver_hextech_collector", ("Hextech Collector", "Economy", "Gain 1 Hextech Reroll Coin now and 1 more every 5 days.") },
            { "quest_appraisal_master", ("[Quest] Appraisal Apprentice", "Appraisal", "Tolerance +10%. Quest: 10 accurate trades -> Awaken for +12% cash & Abacus Chip.") },
            { "quest_blackmarket_broker", ("[Quest] Underworld Rookie", "Black Market", "Crime -15%. Quest: 3 fine-free raids -> Awaken for +20% illicit value & Pardon Pass.") },
            { "quest_arms_tycoon", ("[Quest] Ammo Craftsman", "Gunsmith", "Arms/ammo +10%. Quest: Sell 15 guns/ammo -> Awaken for +20% arms bounty & speed.") },
            { "quest_void_alchemist", ("[Quest] Pandora Devotee", "Economy", "Pandora jackpot +5%. Quest: 5 mutations -> Awaken: no scrap bust, guaranteed relic on jackpot.") },
            { "quest_wasteland_king", ("[Quest] Scav Apprentice", "Scavenging", "Scav luck +5%. Quest: 12 scavenge runs -> Awaken for +30% scrap value & Star Compass.") },
            { "gold_spread_ledger", ("Spread Ledger", "Appraisal", "Earn Insight Points (max 3) on profitable spreads; spend in F8 for +100¢ or forgive haggle fail.") },
            { "prismatic_floating_lease", ("Floating Lease", "Economy", "Sign 1 weekly rent gamble in F8: Freeze rent / -20% rent (no reroll 3d) / Delay 2d (60¢ fee).") },
            { "gold_gray_vault", ("Gray Vault", "Black Market", "Illicit deals launder 25% daily into clean cash; security inspection fines -35%.") },
            { "silver_scratcher_pro", ("Scratcher Pro", "Economy", "Scratcher/lottery luck +15%. Scratching refunds 5-25¢ (cap 120¢/day), small chance for a Reroll Coin.") },
            { "silver_vintage_cellar", ("Vintage Cellar", "Industry", "Aged items & wine age +1 extra day every night; finished wine sells for +15% extra (capped).") },
            { "gold_golden_breeder", ("Golden Breeder", "Breeding", "Rats, aquaculture & hydroponics heal and grow faster nightly; live/bred sales +20% (cap +200¢).") },
            { "gold_deconstructor_ace", ("Deconstructor Ace", "Gunsmith", "Recycler/Deconstructor progress +35%; 25% chance nightly to recover extra scrap parts (max 2/day).") },
            { "gold_pellet_tycoon", ("Pellet Tycoon", "Industry", "Gutterflow pellets & chem goods sell for +25% extra (cap +220¢); machine crafting speeds up.") },
            { "gold_bank_vip", ("Bank VIP", "Factions", "Paying weekly rent rebates 8% of rent (cap 220¢) and grants +3 Upper-Deck reputation.") },
            { "prismatic_devil_loan", ("Devil's Loan", "Economy", "Gain 2× rent upfront (600-3200¢). Repay over 2 rent cycles (+15% interest). Early payoff grants +1 Augment offer!") },
            { "prismatic_cassette_hub", ("Cassette Hub", "Black Market", "Holding/trading black-market cassettes triggers 1 daily random store buff (+client / +cash / -crime).") }
        };

        private static readonly Dictionary<string, (string zh, string en)> Flavors =
            new Dictionary<string, (string, string)>
        {
            { "silver_eagle_eye", ("“别眨眼，假货的漆面在日光灯下会发虚。”", "\"Don't blink—cheap paint sweats under fluorescent light.\"") },
            { "silver_first_blood", ("“今天第一位推门进来的，注定要为整天开个好头。”", "\"First one through the shutter always sets the tone.\"") },
            { "gold_master_haggler", ("“报价砍一半不是为了成交，是为了看他表情。”", "\"Half-price isn't an offer—it's a diagnostic test.\"") },
            { "gold_appraisal_dividend", ("“行家一出手，连收银机都会多吐两枚钢镚。”", "\"Even the register tips its hat to a true appraiser.\"") },
            { "prismatic_all_seeing_eye", ("“看得太清的代价，就是每天得给义眼交电费。”", "\"Clarity isn't free—especially at 240 volts.\"") },
            { "silver_wipe_prints", ("“酒精棉片比律师便宜多了。”", "\"Alcohol wipes are way cheaper than a lawyer.\"") },
            { "gold_counterfeit_master", ("“贴标机一响，塑料也能卖出古董价。”", "\"One label click separates junk from heritage.\"") },
            { "gold_informant_tip", ("“治安部里总有人比你更缺钱。”", "\"Someone in Security always needs rent money more than you.\"") },
            { "prismatic_station_godfather", ("“罚单？那是给不懂规矩的小角色准备的。”", "\"Fines are for amateurs who don't know the station.\"") },
            { "silver_eco_retrofit", ("“把线路绕过电表，空间站永远不会发现。”", "\"Bypass the meter—the station won't miss a few watts.\"") },
            { "gold_super_shelf", ("“灯光打得够亮，连隔夜罐头都像奢侈品。”", "\"Good lighting makes expired rations look gourmet.\"") },
            { "gold_industrial_overclock", ("“安全手册上写着禁止超频，但我把那页撕了。”", "\"The manual forbade overclocking, so I tore that page out.\"") },
            { "gold_arms_dealer", ("“顾客从不嫌子弹便宜，除非它打不响。”", "\"Nobody complains about cheap ammo—unless it clicks.\"") },
            { "prismatic_automation_empire", ("“真正的老板只负责数钱，搬货交给传送带。”", "\"Real bosses count credits; conveyors do the lifting.\"") },
            { "silver_smooth_talker", ("“见人说人话，见黑帮说黑话。”", "\"Speak guild to guilds, and street to the street.\"") },
            { "silver_cyber_grid", ("“高压电丝比祈祷更能挡住夜里的撬棍。”", "\"High voltage beats prayers against midnight crowbars.\"") },
            { "gold_vip_client", ("“上层舱的大人物总有些不能走明面的藏品。”", "\"Upper-deck elites always have things they can't insure.\"") },
            { "prismatic_tycoon", ("“当所有派系都欠你人情，房租只是个数字。”", "\"When every faction owes you, rent is just trivia.\"") },
            { "gold_compound_interest", ("“钱生钱的速度，比老鼠繁殖还让人安心。”", "\"Compounding credits breed faster than station rats.\"") },
            { "gold_landlord_bane", ("“合同第 17 条附注：房东涨价需提前七百年书面通知。”", "\"Clause 17: rent hikes require 700 years' written notice.\"") },
            { "prismatic_all_in", ("“房东敲门的声音，听起来像不像发财的前奏？”", "\"Doesn't the landlord's knock sound like opportunity?\"") },
            { "prismatic_pandora_pawn", ("“塞进去一只老鼠，明早说不定吐出半个空间站——或者一坨废铁。”", "\"Drop in a rat—tomorrow it's either gold or scrap.\"") },
            { "prismatic_prism_ticket", ("“命运的转盘今天由你按暂停键。”", "\"Today, you hold the brake on the wheel of fate.\"") },
            { "prismatic_black_friday", ("“九折清仓！不买血亏！反正进货价我也忘了！”", "\"10% off everything! Don't ask what I paid for it!\"") },
            { "silver_scavenger_1", ("“别人的垃圾，是我的第一桶金。”", "\"One spacer's trash is my rent money.\"") },
            { "gold_scavenger_2", ("“翻垃圾的最高境界，是闭着眼摸出铜线。”", "\"True scavs can spot copper wire in pitch darkness.\"") },
            { "gold_scrap_alchemy", ("“只要炉温够高，废铁也能炼出利润。”", "\"At high enough heat, even rust turns into credits.\"") },
            { "prismatic_scavenger_3", ("“废土从不亏待真正懂行的人。”", "\"The scrapyard always rewards its regulars.\"") },
            { "gold_gene_mutator", ("“放心，它们发光只是因为营养太充足了。”", "\"Relax—they only glow because they're well-fed.\"") },
            { "prismatic_cyber_overdraft", ("“只要明天能赚回来，今天的负数就不算欠债。”", "\"It's not debt if tomorrow covers the tab.\"") },
            { "prismatic_mirror_cloner", ("“一个好点子值得复制粘贴两次。”", "\"A good idea is always worth copy-pasting twice.\"") },
            { "silver_handy_refurbish", ("“只要胶带缠得够紧，治安官就看不出这是垃圾堆捡的。”", "\"With enough duct tape, even Security can't tell.\"") },
            { "gold_gunsmith_artisan", ("“顾客要的是一根能打响的铁管，你给他的是一门艺术品。”", "\"They asked for a pipe that shoots; you built art.\"") },
            { "gold_ammo_magician", ("“一盒二十发，上面十发真家伙，下面十发凭信念。”", "\"Twenty rounds: ten real, ten powered by pure faith.\"") },
            { "prismatic_lord_of_war", ("“和平年代卖水，动荡年代卖弹壳——好消息，空间站从没和平过。”", "\"Sell water in peace, brass in war—good news, peace is rare.\"") },
            { "prismatic_transmute_chaos", ("“别问，问就是海克斯科技不可控的副作用。”", "\"Don't ask—just embrace uncontrolled Hextech side effects.\"") },
            { "prismatic_jeweled_gauntlet", ("“谁说只有技能才能暴击？你的收银机也可以。”", "\"Who said only spells can crit? Your register can too.\"") },
            { "prismatic_ominous_pact", ("“口袋里只剩十块钱的时候，你的眼神连黑帮老大都不敢直视。”", "\"With ten credits left, even cartel bosses look away.\"") },
            { "gold_contract_killer", ("“今天谁给钱多，谁就是空间站最尊贵的客人。”", "\"Whoever pays best today is our most honored guest.\"") },
            { "prismatic_fortune_anvil", ("“铁砧一响，黄金万两——前提是别砸到自己脚。”", "\"Strike the anvil, mint the gold—mind your toes.\"") },
            { "prismatic_devil_pawn", ("“签字的时候别看小字，看就行运。”", "\"Don't read the fine print—just sign and roll.\"") },
            { "prismatic_mad_scientist", ("“冒烟说明功率够足，着火说明效率达标。”", "\"Smoke means power; sparks mean peak efficiency.\"") },
            { "silver_hextech_collector", ("“别人囤水囤子弹，你囤命运的筹码。”", "\"Others hoard water and ammo; you hoard fate itself.\"") },
            { "quest_appraisal_master", ("“每一笔精准出价，都是通往宗师之路的筹码。”", "\"Every sharp valuation is a step toward mastery.\"") },
            { "quest_blackmarket_broker", ("“只要治安官查不出证据，你就是模范商户。”", "\"If Security finds nothing, you're a model citizen.\"") },
            { "quest_arms_tycoon", ("“从一颗弹壳到整条军火线，只是时间问题。”", "\"From a single casing to an empire—just give it time.\"") },
            { "quest_void_alchemist", ("“当你凝视潘多拉柜时，柜子也在盘算你的身家。”", "\"Gaze into Pandora's cabinet, and it appraises you back.\"") },
            { "quest_wasteland_king", ("“垃圾堆里藏着整个空间站的过去和未来。”", "\"The scrapyard holds the station's past—and your future.\"") },
            { "gold_spread_ledger", ("“买低卖高不是运气，是账本上写好的剧本。”", "\"Buy low, sell high isn't luck—it's bookkeeping.\"") },
            { "prismatic_floating_lease", ("“房东喜欢稳定，而你喜欢把条款揉成筹码。”", "\"Landlords love certainty; you prefer leverage.\"") },
            { "gold_gray_vault", ("“洗得够慢的钱，连空间站审计都挑不出毛病。”", "\"Laundered slow enough, even station auditors applaud.\"") },
            { "silver_scratcher_pro", ("“指甲油刮掉的不只是银粉，还有房东的笑容。”", "\"Scratch off the foil—and the landlord's smirk.\"") },
            { "silver_vintage_cellar", ("“年份写得越久，顾客越不敢怀疑它是不是兑了水。”", "\"The older the stamp, the less they question the water.\"") },
            { "gold_golden_breeder", ("“胖一两，多卖十块——空间站生态就是这么朴素。”", "\"Fatter critters fetch fatter credits—simple station math.\"") },
            { "gold_deconstructor_ace", ("“别人眼里的报废铁壳，在你手里是拆不完的盲盒。”", "\"Junkers see scrap; you see pinatas full of parts.\"") },
            { "gold_pellet_tycoon", ("“压片机咔哒一响，下层舱的晚餐就全包在我身上了。”", "\"One press clack feeds the whole lower deck.\"") },
            { "gold_bank_vip", ("“当你欠银行足够多钱的时候，该失眠的其实是银行。”", "\"Owe the bank enough, and they're the ones losing sleep.\"") },
            { "prismatic_devil_loan", ("“今天先当财阀，下周再想怎么解释账本。”", "\"Live like a tycoon today; explain the ledger next week.\"") },
            { "prismatic_cassette_hub", ("“深夜电波里藏着的，可不止老歌。”", "\"Late-night static carries more than old songs.\"") }
        };

        public static string CardName(HextechCard c)
        {
            if (c == null) return string.Empty;
            if (HextechState.Current != null && HextechState.Current.IsAwakened(c.Id))
            {
                QuestDefinition q = HextechQuests.GetDef(c.Id);
                if (q != null) return IsChinese ? q.AwakenedNameZh : q.AwakenedNameEn;
            }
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

        public static string CardFlavor(HextechCard c)
        {
            if (c == null) return string.Empty;
            if (Flavors.TryGetValue(c.Id, out var fl)) return IsChinese ? fl.zh : fl.en;
            return string.Empty;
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
