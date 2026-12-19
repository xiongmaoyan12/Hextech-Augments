using System;
using System.Threading;
using Steamworks;

internal static class Program
{
    private const uint AppId = 4348910u;
    private const ulong ExistingFileId = 3854777493ul;
    private static bool done;
    private static bool failed;

    private static int Main(string[] args)
    {
        string contentDir = @"d:\Antigravity\probably-stolen-hextech\workshop_content";
        string title = "Hextech Augments (海克斯强化符文)";

        string zhDesc =
            "作者：汐  |  版本：2.3.1  |  GitHub：https://github.com/xiongmaoyan12/Hextech-Augments\n\n" +
            "为《深空当铺：可能是偷的》加入纯正 LOL 蓝金风格的海克斯随机强化符文资料片（完全免费，订阅即玩，无需任何前置，零敏感权限绿标）。\n\n" +
            "【v2.3.1 紧急热修】\n" +
            "• 【修复开局选奇遇/海克斯无限刷新】修复 Day 1 开局奇遇弹窗因缺少展示锁导致每 0.7 秒无限重随刷新界面的恶性 Bug！\n\n" +
            "【v2.3.0 重大更新：限时黑市盲拍 + 4阶商店评级 + 更新公告弹窗 + 8张新海克斯（总计 59 张）】\n" +
            "• 【限时黑市盲拍（F8 → 市场合成）】每 6 天刷新神秘拍品，与 AI 竞拍客博弈！持有「全知义眼」可偷看估值区间，「空间站教父」享 8 折威慑截胡！\n" +
            "• 【4 阶商店评级晋升】街边黑店 → 信用典当行 → 空间站名号 → 深空财阀，解锁刷新底价 -10¢、上限 +1、盲拍底价 -15% & 每周分红 +120¢ 等永久特权。\n" +
            "• 【版本更新公告弹窗】每次升级后首次进游戏自动弹出更新说明（F8 → 设置 可随时重看）。\n" +
            "• 【8 张原生空白 & 新版《Junker》适配海克斯】[银] 刮刮乐达人 / [银] 老窖陈酿 / [金] 黄金育种师 / [金] 拆机能手 / [金] 压片大亨 / [金] 银行 VIP / [彩] 恶魔贷款（提前还清白送三选一！）/ [彩] 黑市磁带总台。\n\n" +
            "【v2.2.2 修复左上角状态栏遮挡信用点 & 自由拖拽 HUD】\n" +
            "• 【修复遮挡信用点】将「当票脉搏 HUD」默认位置从左上角移至右侧「海」字球上方安全区（老存档自动生效），不再遮挡原版信用点/天数栏，也不撞右上角播报条。\n" +
            "• 【支持自由拖拽与复位】现在按住「当票脉搏 HUD」即可拖到屏幕任意位置并自动随存档保存（带精确边界防出屏）；F8 → 设置新增「复位HUD位置」按钮可随时一键恢复。\n\n" +
            "【v2.2.1 彻底根治与深度打磨版（全链路源码级审计）】\n" +
            "• 【彻底修复锻造器与全部空投报“空间不足”】修复底层 GraphUtils.TryAcceptAll 返回值判定写反（官方返回 0 代表全部放入成功），导致空仓也报空间不足并无法领取锻造器/罗盘/藏品的致命 Bug；现在仓库有空位直接精准落入主仓库/后柜台（绝不误放顾客前台），仓库暂满自动完整序列进 F8 顶栏「📦领空投」箱，且空投箱里的锻造器/刷新币/芯片/豁免令/魔方可直接在 F8 消耗生效！\n" +
            "• 【彻底根治鉴宝宗师觉醒与所有交易刷钱漏洞】修复 GameItem.EnableTag(skipValidate: true) 导致防刷标签从未刷新 modifiedState、以及买货阶段误触发鉴宝分红/觉醒分红/契约杀手的根源问题；升级为「仅卖出结算 + 真实 Tag 校验刷新 + 存档级 UID 黑名单 + 最低成交价 10¢」四重防刷铁锁，彻底告别提款机 Bug！\n" +
            "• 【隐蔽暗坑全清零】修复修理坏机器无效、拾荒任务与房东拾荒税被战争之王/老虎机/事件掉落误触发、锻造器/稀世藏品/4 级工业彩绊部分数值未接线生效、F8 六页签刷新指纹错位、羁绊栏溢出与快捷按钮不足问题，并补全潘多拉界面中英双语与锻造满 10 层明确提示。\n\n" +
            "【v2.2.0 封神级大版本：房东也抽海克斯 + 每周租约赌局 + 势力短委托 + 脉搏 HUD + 残缺当票 + 全套 AI 像素美术】\n" +
            "• 房东也抽海克斯（可在 F8 设置里自由开关）：第 2 周起房东每周亮出 1 张锈红「房东海克斯」（精算师 / 阶梯限电令 / 废土入场税 / 突击查房 / 庄家坐镇），可花钱贿赂降级、完成对应势力委托直接撕毁、或靠 4 级棱彩羁绊自动识破免疫！\n" +
            "• LOL 三层卡面视觉大升级：新增顶部稀有度径向光晕 + 双线鎏金内框 + 半压出卡片上沿的立体正六边形徽章 + 选卡实时「羁绊变化预览 & 隐藏共鸣提示」！\n" +
            "• 6 张「残缺当票」隐藏组合技图鉴：F8 图鉴顶部新增 6 张神秘残缺当票，未解锁展示半句悬念线索，撞出隐藏双卡组合技即补全盖章！\n" +
            "• 每周租约挑战 + 3 条势力短委托 + 可折叠「当票脉搏迷你 HUD」+「本周海克斯 MVP 财报与封档印章」！\n\n" +
            "【v2.1.1 评论区 Bug 紧急修复与细节精修】\n" +
            "• 【修复重铸卡死】彻底修复满格（8/8）使用时空重铸芯片/重铸时被上限拦截导致无法选卡卡死的恶性 Bug！重铸现已彻底豁免上限、持久化存档、支持点击「取消重铸并原路退还芯片/费用」。\n" +
            "• 【修复空投丢件】彻底重构物品空投系统！拾荒学徒 12 次拾荒觉醒罗盘等所有空投物品，外出时优先进外出背包、在店里优先进主仓库/后柜台；若仓库暂满绝不再销毁，而是存入 F8 顶部「📦 领取空投箱」随时逐件领取！\n" +
            "• 【修复恶魔当票】选中「恶魔当票」现将真正连续触发 2 次额外海克斯三选一（且豁免上限、持久化防丢次数，弹窗醒目标注剩余次数）。\n" +
            "• 【体验细节打磨】F8 已选列表直接显示觉醒卡实时进度条（如 ⏳ 7/12）；浮动租约补全 2 天垫付金到期无息归还与 F8 到期提示；奇遇事件新增防连续重复冷却。\n\n" +
            "【v2.1.0 新增：8 大空间站互动奇遇事件 + 8 张专属像素风事件插画】\n" +
            "• 杀戮尖塔式互动抉择事件：每 5~6 天错峰触发（不与选卡撞车），含《走私船的滴油铁箱》《房东的“慈善”老虎机（5档大奖池，可反复偶遇）》《便衣治安官的“茶水费”》《发疯的军火测试员》《发蓝光的基因实验鼠》《海克斯核心过载（2天电费翻倍换芯片+刷新币）》《蒙面贵族的魔方对赌》《废土拾荒队的紧急求援》。\n" +
            "• 海克斯专属隐藏选项：持有对应海克斯（如全知义眼 / 空间站教父 / 疯狂科学家 / 基因突变师 / 潘多拉的当铺等）将在事件中解锁紫金光专属隐藏选项！\n" +
            "• 8 张 16-bit 深空暗废土像素风专属事件插画，通过官方 ModLoader 零权限自动加载（继续保持 caps=none 绿标）。\n\n" +
            "【v2.0.0 重磅大版本更新】\n" +
            "• 【紧急漏洞修复】彻底修复「珠光护手（法爆手套）」等交易卡把商品反复拖上拖下无中生有刷钱的恶性 Bug！每件物品现在均带唯一防刷标签。\n" +
            "• 【经济底座重构】新增单笔交易全局额外现金硬封顶（基础价 50% / 最高 500¢）、修复「恶魔当票 / 黄金年代」房租指数复利爆炸、「战争之王」每日上限 2 次（≥100¢ 触发）、「赛博信用透支」随房租成长且禁止负余额赊账刷新/重铸、「利滚利」按净现金计息。\n" +
            "• 【51 张海克斯符文】新增 5 张「任务觉醒」成长卡（鉴宝学徒 / 黑市新兵 / 弹药匠人 / 潘多拉信徒 / 拾荒学徒，完成实战目标当场觉醒并空投专属藏品）+ 3 张当铺灵魂原创卡（差价账簿 / 浮动租约 / 灰色仓储）。\n" +
            "• 【4 级棱彩终极羁绊 + 6 组隐藏双卡组合技】5 大流派全部扩展至 2 级黄金 → 4 级棱彩终极羁绊；同时拥有特定双卡自动激活隐藏联动（洞察弱点 / 军火教父 / 混沌熔炉 / 黑白通吃 / 黑灯工厂 / 深渊资本）。\n" +
            "• 【周期性市场事件 + F8 一键合成 + 跨档全图鉴】每 7 天轮换神秘海克斯行商（售卖流派纹章与「棱彩升阶券」）或 3 日行情异动；F8 新增固定配方一键合成与跨存档点亮全图鉴/里程碑成就。\n\n" +
            "---\n\n" +
            "Author: 汐  |  Version: 2.2.1  |  GitHub: https://github.com/xiongmaoyan12/Hextech-Augments\n" +
            "v2.2.1 Deep Reliability Overhaul: Fixed Anvil & Airdrop 'Not enough space' bug, fixed Appraisal Master Awakening infinite-cash exploit (sell-only + real tag validation + persistent UID guard), fixed hidden stat hooks & all 6-tab UI refresh! Native IMod, zero prerequisites, caps=none.";

        string enDesc =
            "Author: 汐  |  Version: 2.3.1  |  GitHub: https://github.com/xiongmaoyan12/Hextech-Augments\n\n" +
            "A full LOL-style Hextech Augments roguelike expansion for Probably Stolen (Free, native IMod, zero prerequisites, caps=none).\n\n" +
            "[v2.3.1 Hotfix]\n" +
            "• [Fixed Opening Screen Loop] Fixed a critical bug where the Day-1 Station Portal selection screen kept re-rolling every 0.7 seconds before you could click.\n\n" +
            "[v2.3.0 Major Update: Black-Market Auctions, Shop Rank, What's New Popup & 8 New Augments (59 Total)]\n" +
            "• [Timed Black-Market Auctions] Every 6 days a mystery lot spawns in F8 → Market against an AI rival! All-Seeing Eye peeks value; Godfather gets 20% discount.\n" +
            "• [4-Tier Shop Rank Progression] Street Pawn → Trusted Broker → Station Notable → Orbital Tycoon with permanent perks (cheaper rerolls, +1 max augment, weekly dividend).\n" +
            "• [What's New Popup] Automatically shows patch notes once per mod update (re-open anytime in F8 → Settings).\n" +
            "• [8 New Augments] Scratcher Pro, Vintage Cellar, Golden Breeder, Deconstructor Ace, Pellet Tycoon, Bank VIP, Devil's Loan (early payoff = bonus offer!), and Cassette Hub.\n\n" +
            "[v2.2.2 Mini-HUD Overlap Fix & Drag Support]\n" +
            "• [Fixed Credits Overlap] Moved the Pawnshop Pulse Mini-HUD out of the top-left corner to the bottom-right safe area above the floating Hextech button (auto-applied to existing saves), so it never covers player credits or overlaps top-right toasts.\n" +
            "• [Draggable + Reset Button] You can now drag the Mini-HUD anywhere on screen with saved per-run position and exact screen-edge clamping, plus a 'Reset HUD Pos' button in F8 Settings.\n\n" +
            "[v2.2.1 Deep Reliability & Polish Overhaul]\n" +
            "• [Fixed Anvils & Airdrops 'Not enough space' Bug] Fixed reversed GraphUtils.TryAcceptAll return-value check (0 = all placed successfully) that falsely reported 'Not enough space' even in an empty shop! Airdrops now deliver cleanly to Main Storage / Back Counter (never the customer counter), preserve full item data in the F8 Airdrop Box when full, and Anvils / Coins / Chips / Pardons / Cubes inside the Airdrop Box can now be used directly from F8!\n" +
            "• [Fixed Appraisal Master Awakening & Trade Infinite-Cash Exploit] Fixed EnableTag(skipValidate: true) never refreshing modifiedState and buy-side trades triggering Appraisal/Bounty payouts. Upgraded to a 4-layer anti-exploit lock (strict sell-only + real tag validation + persistent UID ledger + >=10¢ threshold).\n" +
            "• [Deep Under-the-Hood Polish] Fixed broken-machine repair tag refresh, fixed Scavenger/Landlord Tax falsely triggering on event/slot/Lord of War drops, wired missing Stat Anvil / Relic / Tier-4 Industry Synergy bonuses, fixed 6-tab F8 live refresh & layout overflow, added max-stack (10/10) Anvil toast, and completed EN/ZH Pandora UI localization.\n\n" +
            "[v2.2.0 Major Expansion: Landlord Augments, Weekly Contracts, Pulse Mini-HUD, Torn Slip Codex & Pixel Art Overhaul]\n" +
            "• Landlord Augments (toggleable in F8 Settings): Starting Week 2, the Landlord draws a weekly Rival Augment—bribe to downgrade, finish commissions to tear it up, or counter with Tier-4 Synergies!\n" +
            "• LOL Card Visual Overhaul: Radial rarity top glow, double-line gold borders, protruding top hex emblem, and live Synergy/Hidden Combo Resonance preview tags!\n" +
            "• Torn Pawn Slip Codex: 6 mystery torn slips in F8 Codex that seal upon discovering hidden duo combos.\n" +
            "• Plus Weekly Lease Contracts (3-slot + reroll), 3 Faction Short Commissions, Collapsible Pulse Mini-HUD & Weekly MVP Reports!\n\n" +
            "[v2.1.1 Hotfix & Polish]\n" +
            "• [Fixed Reforge Softlock] Reforging at max augments no longer blocks selection! Added persistent reforge state and a Cancel & Full Refund button.\n" +
            "• [Fixed Missing Airdrop Items] Overhauled item delivery: delivers to Scavenge Bag when outside or Main Storage/Back Counter in shop, and saves overflow to the new F8 Airdrop Box so items like the Scavenger Apprentice's Star Compass are never lost!\n" +
            "• [Fixed Devil's Ticket] Now reliably grants 2 consecutive bonus offers that bypass the augment cap, with persistent remaining count display.\n" +
            "• [Polish] Live Quest Awakening progress bars in F8, Floating Lease 2-day bridge repayment tracking, and story event anti-repeat cooldown.\n\n" +
            "[v2.1.0 New: 8 Interactive Station Story Events + 8 Pixel-Art Event Banners]\n" +
            "• Slay-the-Spire style interactive events every 5-6 days (never collides with Augment offers), including the 5-tier Repeatable Landlord's Slot Machine, Smuggler Crate (safe crime cap), Hextech Core Overload (2-day 2x power), Mutant Lab Rat, and more!\n" +
            "• Exclusive Augment Choices: Owning matching Hextech augments unlocks special Gold/Prismatic options in story events!\n\n" +
            "[v2.0.0 Major Update]\n" +
            "• [Critical Fix] Fixed the Jeweled Gauntlet drag-on/off infinite cash exploit! Every item now tracks a unique anti-exploit payout tag.\n" +
            "• [Balance Overhaul] Global single-trade bonus cap (min 50% base value / 500¢), linear rent scaling for Devil's Ticket & Golden Age, Lord of War cap (2/day, >=100¢), rent-scaled Overdraft with no debt rerolls/reforges.\n" +
            "• [51 Augments] Added 5 Quest Awakening augments that evolve mid-run and drop exclusive relics, plus 3 Pawnshop Soul augments (Spread Ledger, Floating Lease with 60¢ bridge fee, Gray Vault).\n" +
            "• [Tier-4 Prismatic Synergies & 6 Hidden Duo Combos] Upgrade all 5 traits to Tier-4 Prismatic, and unlock 6 hidden two-card combos.\n" +
            "• [Market Events, F8 Forge & Cross-Save Codex] Periodic Mystery Merchant (Trait Emblems & Prismatic Upgrade Scroll), 3-day Market Waves, F8 fixed-recipe crafting, and cross-save Codex & Milestones.";

        string changeNote = "v2.3.1 Hotfix: Fixed critical bug where the Day-1 Opening Portal / Hextech selection screen kept re-rolling every 0.7 seconds!";

        Environment.SetEnvironmentVariable("SteamAppId", AppId.ToString());
        if (!SteamAPI.Init())
        {
            Console.WriteLine("ERROR: SteamAPI.Init() failed.");
            return 1;
        }

        try
        {
            bool uploadContent = args.Length == 0 || args[0] == "content";
            bool syncMeta = args.Length == 0 || args[0] == "meta";

            if (uploadContent)
            {
                if (!SubmitUpdate("english", title, enDesc, contentDir, changeNote)) return 2;
            }
            if (syncMeta)
            {
                if (!SubmitUpdate("english", title, enDesc, null, changeNote)) return 3;
                if (!SubmitUpdate("schinese", title, zhDesc, null, changeNote)) return 4;
            }
            Console.WriteLine("ALL_DONE_OK");
            return 0;
        }
        finally
        {
            SteamAPI.Shutdown();
        }
    }

    private static bool SubmitUpdate(string lang, string title, string desc, string contentDir, string changeNote)
    {
        done = false;
        failed = false;
        UGCUpdateHandle_t handle = SteamUGC.StartItemUpdate(new AppId_t(AppId), new PublishedFileId_t(ExistingFileId));
        SteamUGC.SetItemUpdateLanguage(handle, lang);
        SteamUGC.SetItemTitle(handle, title);
        SteamUGC.SetItemDescription(handle, desc);
        if (!string.IsNullOrEmpty(contentDir))
        {
            SteamUGC.SetItemContent(handle, contentDir);
            string previewPath = @"d:\Antigravity\probably-stolen-hextech\workshop_release\preview.jpg";
            if (System.IO.File.Exists(previewPath))
                SteamUGC.SetItemPreview(handle, previewPath);
        }

        SteamAPICall_t call = SteamUGC.SubmitItemUpdate(handle, changeNote);
        CallResult<SubmitItemUpdateResult_t> cb = CallResult<SubmitItemUpdateResult_t>.Create((res, ioFail) =>
        {
            Console.WriteLine($"[{lang}] content={(contentDir != null)} => Result={res.m_eResult} ioFail={ioFail}");
            if (ioFail || res.m_eResult != EResult.k_EResultOK) failed = true;
            done = true;
        });
        cb.Set(call);

        int ticks = 0;
        while (!done && ticks < 2400)
        {
            SteamAPI.RunCallbacks();
            Thread.Sleep(50);
            ticks++;
        }
        return done && !failed;
    }
}
