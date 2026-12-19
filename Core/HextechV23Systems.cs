using System;
using UnityEngine;

namespace DeepSpaceHextech
{
    /// <summary>
    /// v2.3.0 玩法 A：限时黑市盲拍 / 竞价抢货。
    /// 与神秘行商错峰触发；支持全知义眼偷看真实估值、空间站教父 8 折威慑截胡！
    /// </summary>
    public static class HextechAuctionSystem
    {
        public struct LotDef
        {
            public string NameZh;
            public string NameEn;
            public string ClueZh;
            public string ClueEn;
            public int BaseBid;
            public int MinEst;
            public int MaxEst;
        }

        public static readonly LotDef[] Lots =
        {
            new LotDef { NameZh = "弹孔军工秘箱", NameEn = "Bullet-Riddled Arms Crate", ClueZh = "铅封松动，摇晃时发出金属弹壳脆响。", ClueEn = "Loose lead seal, rattling brass inside.", BaseBid = 140, MinEst = 220, MaxEst = 480 },
            new LotDef { NameZh = "封蜡古董酒桶", NameEn = "Wax-Sealed Vintage Cask", ClueZh = "上层贵族失踪前私藏，标签写着“2198”。", ClueEn = "Hidden by a missing noble, stamped '2198'.", BaseBid = 160, MinEst = 240, MaxEst = 520 },
            new LotDef { NameZh = "报废高阶模块机", NameEn = "Ruined High-Tier Rig", ClueZh = "外壳焦黑但核心指示灯仍在微弱闪烁。", ClueEn = "Scorched hull, core LED still blinking.", BaseBid = 180, MinEst = 280, MaxEst = 580 },
            new LotDef { NameZh = "走私黑胶磁带盒", NameEn = "Smuggler Cassette Case", ClueZh = "夹层贴着海盗暗号，内含未删节行情带。", ClueEn = "Pirate cipher inside, uncut market tapes.", BaseBid = 130, MinEst = 200, MaxEst = 420 },
            new LotDef { NameZh = "基因冷链培养皿", NameEn = "Cryo Gene Culture", ClueZh = "散发微弱蓝光，像是违规育种的高级货。", ClueEn = "Faint blue glow, illegal breeder stock.", BaseBid = 150, MinEst = 230, MaxEst = 460 },
            new LotDef { NameZh = "星际海克斯秘匣", NameEn = "Orbital Hextech Vault", ClueZh = "铭刻鎏金六边形纹路，疑似装着海克斯遗物。", ClueEn = "Gilded hex filigree—likely a rare relic.", BaseBid = 220, MinEst = 340, MaxEst = 750 }
        };

        public static void CheckDailyAuction(HextechState state, int day)
        {
            if (state == null || !PlayerStore.HasInstance) return;
            if (state.AuctionActive && day >= state.AuctionExpireDay)
            {
                state.AuctionActive = false;
                state.NextAuctionDay = day + 6;
                if (!state.AuctionWonThisLot && HextechUI.Instance != null)
                {
                    HextechUI.Instance.ShowToast(
                        HextechLoc.T("黑市盲拍已落锤", "Auction Closed"),
                        HextechLoc.T("本轮神秘拍品已被神秘竞拍客买走。", "The mystery lot was claimed by a rival bidder."),
                        new Color(0.65f, 0.65f, 0.70f));
                }
                state.Save();
                return;
            }

            if (!state.AuctionActive && day >= state.NextAuctionDay)
            {
                state.AuctionActive = true;
                state.AuctionWonThisLot = false;
                state.AuctionLotType = UnityEngine.Random.Range(0, Lots.Length);
                LotDef lot = Lots[state.AuctionLotType];
                float rankDisc = state.ShopRankTier >= 3 ? 0.85f : 1f;
                int start = Mathf.Max(80, Mathf.RoundToInt(lot.BaseBid * rankDisc));
                state.AuctionStartBid = start;
                state.AuctionCurrentBid = start;
                state.AuctionRivalBid = start + UnityEngine.Random.Range(40, 121);
                state.AuctionExpireDay = day + 2;
                state.NextAuctionDay = day + 6;
                state.Save();
                if (HextechUI.Instance != null)
                {
                    HextechUI.Instance.ShowToast(
                        HextechLoc.T("★ 黑市盲拍开拍！", "★ Black-Market Auction Live!"),
                        HextechLoc.T($"新拍品：{lot.NameZh}（F8 → 市场合成 竞价）", $"New Lot: {lot.NameEn} (Bid in F8 → Market)"),
                        new Color(0.92f, 0.78f, 0.45f));
                }
            }
        }

        public static int GetEffectivePrice(HextechState state, int rawPrice)
        {
            if (state != null && state.Has("prismatic_station_godfather"))
                return Mathf.Max(1, Mathf.RoundToInt(rawPrice * 0.80f));
            return rawPrice;
        }

        public static void PlaceBid(HextechState state, bool buyout)
        {
            if (state == null || !state.AuctionActive || state.AuctionWonThisLot || !PlayerStore.HasInstance) return;
            PlayerStore store = PlayerStore.Instance;
            LotDef lot = Lots[Mathf.Clamp(state.AuctionLotType, 0, Lots.Length - 1)];

            int rawNext = buyout ? Mathf.Max(state.AuctionRivalBid + 40, state.AuctionCurrentBid + 120) : state.AuctionCurrentBid + 60;
            int cost = GetEffectivePrice(state, rawNext);
            if (store.playerCash < cost)
            {
                if (HextechUI.Instance != null)
                    HextechUI.Instance.ShowToast(HextechLoc.T("信用点不足", "Insufficient Credits"),
                        HextechLoc.T($"当前出价需要 {cost}¢", $"Bid requires {cost}¢"), new Color(0.95f, 0.45f, 0.35f));
                return;
            }

            state.AuctionCurrentBid = rawNext;
            if (buyout || rawNext >= state.AuctionRivalBid)
            {
                store.playerCash -= cost;
                state.AuctionWonThisLot = true;
                state.AuctionActive = false;
                state.AuctionsWonLifetime++;
                DeliverAuctionPrize(state, state.AuctionLotType, lot);
                HextechShopRankSystem.TryPromote(state);
                state.Save(store);
            }
            else
            {
                if (HextechUI.Instance != null)
                    HextechUI.Instance.ShowToast(
                        HextechLoc.T("对手跟价！", "Outbid by Rival!"),
                        HextechLoc.T($"当前叫价 {rawNext}¢，对方仍在紧咬，再加价或一口价截胡！", $"Current bid {rawNext}¢. Raise again or Buyout!"),
                        new Color(0.95f, 0.65f, 0.30f));
                state.Save(store);
            }
        }

        private static void DeliverAuctionPrize(HextechState state, int lotType, LotDef lot)
        {
            HextechAudio.Play(HextechSfx.PandoraJackpot);
            string rewardMsg;
            if (lotType == 5)
            {
                GameItem relic = HextechItems.SpawnRandomRelicToShop();
                HextechItems.SpawnToShop(HextechItems.PrismCube);
                if (relic != null)
                {
                    rewardMsg = HextechLoc.T($"稀世藏品「{relic.GetDisplayName(true)}」+ 棱彩魔方！", $"Relic [{relic.GetDisplayName(true)}] + Prism Cube!");
                }
                else
                {
                    if (PlayerStore.HasInstance) PlayerStore.Instance.playerCash += 220;
                    rewardMsg = HextechLoc.T("棱彩魔方 + 220¢！", "Prism Cube + 220¢!");
                }
            }
            else
            {
                int bonusRoll = UnityEngine.Random.Range(0, 3);
                if (bonusRoll == 0)
                {
                    HextechItems.SpawnToShop(HextechItems.StatAnvil);
                    int cash = UnityEngine.Random.Range(lot.MinEst, lot.MaxEst + 1) / 2;
                    if (PlayerStore.HasInstance) PlayerStore.Instance.playerCash += cash;
                    rewardMsg = HextechLoc.T($"属性锻造器×1 + 转售利润 +{cash}¢！", $"Stat Anvil×1 + Resale +{cash}¢!");
                }
                else if (bonusRoll == 1)
                {
                    HextechItems.SpawnToShop(HextechItems.RerollCoin);
                    HextechItems.SpawnToShop(HextechItems.ReforgeChip);
                    rewardMsg = HextechLoc.T("海克斯刷新币×1 + 时空重铸芯片×1！", "Reroll Coin×1 + Reforge Chip×1!");
                }
                else
                {
                    GameItem loot = ScavHelper.SpawnDumpingGroundLoot();
                    if (loot != null) HextechItems.DeliverExistingOrQueue(loot, true, true);
                    int cash = UnityEngine.Random.Range(lot.MinEst, lot.MaxEst + 1);
                    if (PlayerStore.HasInstance) PlayerStore.Instance.playerCash += cash;
                    rewardMsg = HextechLoc.T($"神秘战利品 + 转手变现 +{cash}¢！", $"Mystery Loot + Flip +{cash}¢!");
                }
            }

            if (HextechUI.Instance != null)
            {
                HextechUI.Instance.ShowToast(
                    HextechLoc.T($"★ 拍下「{lot.NameZh}」！", $"★ Won [{lot.NameEn}]!"),
                    rewardMsg, new Color(0.77f, 0.48f, 0.98f));
            }
        }
    }

    /// <summary>
    /// v2.3.0 玩法 B：海克斯商店评级晋升（4 阶长期追求 + 永久小特权）。
    /// </summary>
    public static class HextechShopRankSystem
    {
        public static string GetRankTitle(int tier)
        {
            switch (tier)
            {
                case 1: return HextechLoc.T("信用典当行", "Trusted Broker");
                case 2: return HextechLoc.T("空间站名号", "Station Notable");
                case 3: return HextechLoc.T("深空财阀", "Orbital Tycoon");
                default: return HextechLoc.T("街边黑店", "Street Pawn");
            }
        }

        public static string GetRankPerk(int tier)
        {
            switch (tier)
            {
                case 1: return HextechLoc.T("海克斯刷新底价 -10¢", "Reroll Base -10¢");
                case 2: return HextechLoc.T("海克斯上限 +1（与设置叠加）", "Max Augments +1");
                case 3: return HextechLoc.T("盲拍底价 -15% & 每周分红 +120¢", "Auction -15% & +120¢/wk");
                default: return HextechLoc.T("累计 15 成交 & 2500¢ 流水晋升", "15 trades & 2500¢ rev to rank up");
            }
        }

        public static string GetNextGoalText(HextechState state)
        {
            if (state == null) return string.Empty;
            if (state.ShopRankTier == 0)
                return HextechLoc.T($"晋升：成交 {state.TotalTradesLifetime}/15 · 流水 {state.TotalRevenueLifetime}/2500¢",
                    $"Next: {state.TotalTradesLifetime}/15 sales · {state.TotalRevenueLifetime}/2500¢");
            if (state.ShopRankTier == 1)
                return HextechLoc.T($"晋升：成交 {state.TotalTradesLifetime}/40 · 流水 {state.TotalRevenueLifetime}/8000¢",
                    $"Next: {state.TotalTradesLifetime}/40 sales · {state.TotalRevenueLifetime}/8000¢");
            if (state.ShopRankTier == 2)
                return HextechLoc.T($"晋升：成交 {state.TotalTradesLifetime}/80 · 流水 {state.TotalRevenueLifetime}/20000¢ · 竞拍/房东 {state.AuctionsWonLifetime + state.LandlordsDefeatedLifetime}/2",
                    $"Next: {state.TotalTradesLifetime}/80 sales · {state.TotalRevenueLifetime}/20000¢ · Wins {state.AuctionsWonLifetime + state.LandlordsDefeatedLifetime}/2");
            return HextechLoc.T("★ 已达最高评级：深空财阀！", "★ Max Rank Reached: Orbital Tycoon!");
        }

        public static void TryPromote(HextechState state)
        {
            if (state == null) return;
            int oldTier = state.ShopRankTier;
            if (state.ShopRankTier == 0 && state.TotalTradesLifetime >= 15 && state.TotalRevenueLifetime >= 2500)
            {
                state.ShopRankTier = 1;
                state.RefreshBaseCost = Mathf.Max(20, state.RefreshBaseCost - 10);
            }
            if (state.ShopRankTier == 1 && state.TotalTradesLifetime >= 40 && state.TotalRevenueLifetime >= 8000)
            {
                state.ShopRankTier = 2;
            }
            if (state.ShopRankTier == 2 && state.TotalTradesLifetime >= 80 && state.TotalRevenueLifetime >= 20000
                && (state.AuctionsWonLifetime + state.LandlordsDefeatedLifetime) >= 2)
            {
                state.ShopRankTier = 3;
            }

            if (state.ShopRankTier > oldTier)
            {
                HextechAudio.Play(HextechSfx.SynergyActivate);
                if (HextechUI.Instance != null)
                {
                    HextechUI.Instance.ShowToast(
                        HextechLoc.T($"★ 商店评级晋升：{GetRankTitle(state.ShopRankTier)}", $"★ Shop Rank Up: {GetRankTitle(state.ShopRankTier)}"),
                        HextechLoc.T($"解锁永久特权：{GetRankPerk(state.ShopRankTier)}", $"Unlocked Perk: {GetRankPerk(state.ShopRankTier)}"),
                        new Color(0.92f, 0.78f, 0.45f));
                }
            }
        }
    }

    /// <summary>
    /// v2.3.0 更新公告弹窗状态存储（使用 Unity PlayerPrefs，零 System.IO，保持 caps=none 绿标）。
    /// 每次 Mod 版本号升级后，玩家首次进游戏自动弹出一次更新说明。
    /// </summary>
    public static class HextechWhatsNew
    {
        public const string CurrentVersion = "2.3.0";
        private const string LastSeenKey = "deepspace.hextech.last_seen_version";

        public static bool ShouldShowForCurrentVersion()
        {
            try
            {
                string seen = PlayerPrefs.GetString(LastSeenKey, string.Empty);
                return !string.Equals(seen, CurrentVersion, StringComparison.Ordinal);
            }
            catch { return false; }
        }

        public static void MarkCurrentVersionSeen()
        {
            try
            {
                PlayerPrefs.SetString(LastSeenKey, CurrentVersion);
                PlayerPrefs.Save();
            }
            catch { }
        }

        public static string GetTitle()
        {
            return HextechLoc.T(
                $"★ 海克斯强化符文 v{CurrentVersion} 更新公告",
                $"★ Hextech Augments v{CurrentVersion} Patch Notes");
        }

        public static string GetBody()
        {
            return HextechLoc.T(
                "感谢订阅《海克斯强化符文》！本次更新带来三大全新玩法与 8 张空白流派精品符文：\n\n" +
                "【全新玩法】\n" +
                "• 限时黑市盲拍（F8 → 市场合成）：每 6 天刷新神秘拍品，与 AI 竞拍客博弈！全知义眼可偷看估值，空间站教父享 8 折威慑截胡！\n" +
                "• 商店评级晋升（4 阶）：街边黑店 → 信用典当行 → 空间站名号 → 深空财阀，逐阶解锁永久小特权（刷新降价/上限+1/每周分红）。\n" +
                "• 更新公告弹窗：今后每次版本升级首次进游戏都会自动告知新内容（可在 F8 → 设置 随时重看）。\n\n" +
                "【新增 8 张精品海克斯（总计 59 张）】\n" +
                "• [银] 刮刮乐达人 / [银] 老窖陈酿\n" +
                "• [金] 黄金育种师 / [金] 拆机能手 / [金] 压片大亨 / [金] 银行 VIP\n" +
                "• [彩] 恶魔贷款（先借 2×周租金爽飞，提前还清白送三选一！）\n" +
                "• [彩] 黑市磁带总台（交易/持有录音带每日触发全店随机 Buff）\n\n" +
                "【近期关键修复已全部内置】\n" +
                "• 修复锻造器/空投报“空间不足”、修复鉴宝宗师觉醒刷钱漏洞、修复左上角迷你 HUD 挡信用点（现可自由拖拽保存）。",

                "Thanks for playing Hextech Augments! Here's what's new in v2.3.0:\n\n" +
                "[New Gameplay Systems]\n" +
                "• Timed Black-Market Auctions (F8 → Market): A mystery lot spawns every 6 days against an AI rival! All-Seeing Eye peeks value; Godfather gets 20% intimidation discount.\n" +
                "• 4-Tier Shop Rank Progression: Street Pawn → Trusted Broker → Station Notable → Orbital Tycoon, unlocking permanent perks.\n" +
                "• In-Game What's New Popup: Shows once per mod update (re-open anytime in F8 → Settings).\n\n" +
                "[8 New Augments (59 Total)]\n" +
                "• [Silver] Scratcher Pro / Vintage Cellar\n" +
                "• [Gold] Golden Breeder / Deconstructor Ace / Pellet Tycoon / Bank VIP\n" +
                "• [Prismatic] Devil's Loan (2× rent upfront; repay early for a bonus Augment offer!)\n" +
                "• [Prismatic] Cassette Broadcast Hub (daily storewide buff with black-market tapes)\n\n" +
                "[Included Recent Fixes]\n" +
                "• Fixed Anvils/Airdrops 'Not enough space' bug, fixed Appraisal Master Awakening exploit, moved Mini-HUD out of top-left credits (now draggable!)."
            );
        }
    }
}
