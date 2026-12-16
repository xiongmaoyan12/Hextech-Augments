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
            "作者：汐  |  版本：2.1.0  |  GitHub：https://github.com/xiongmaoyan12/Hextech-Augments\n\n" +
            "为《深空当铺：可能是偷的》加入纯正 LOL 蓝金风格的海克斯随机强化符文资料片（完全免费，订阅即玩，无需任何前置，零敏感权限绿标）。\n\n" +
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
            "Author: 汐  |  Version: 2.0.0  |  GitHub: https://github.com/xiongmaoyan12/Hextech-Augments\n" +
            "v2.0.0 Major Overhaul: Fixed Jeweled Gauntlet drag-on/off infinite cash exploit, full economy rebalance, 51 Augments (5 Quest Awakening Cards + 3 Pawnshop Soul Cards), Tier-4 Prismatic Synergies, 6 Hidden Duo Combos, Periodic Mystery Merchant & Market Waves, F8 One-Click Forge & Cross-Save Codex! Native IMod, zero prerequisites, caps=none.";

        string enDesc =
            "Author: 汐  |  Version: 2.1.0  |  GitHub: https://github.com/xiongmaoyan12/Hextech-Augments\n\n" +
            "A full LOL-style Hextech Augments roguelike expansion for Probably Stolen (Free, native IMod, zero prerequisites, caps=none).\n\n" +
            "[v2.1.0 New: 8 Interactive Station Story Events + 8 Pixel-Art Event Banners]\n" +
            "• Slay-the-Spire style interactive events every 5-6 days (never collides with Augment offers), including the 5-tier Repeatable Landlord's Slot Machine, Smuggler Crate (safe crime cap), Hextech Core Overload (2-day 2x power), Mutant Lab Rat, and more!\n" +
            "• Exclusive Augment Choices: Owning matching Hextech augments unlocks special Gold/Prismatic options in story events!\n\n" +
            "[v2.0.0 Major Update]\n" +
            "• [Critical Fix] Fixed the Jeweled Gauntlet drag-on/off infinite cash exploit! Every item now tracks a unique anti-exploit payout tag.\n" +
            "• [Balance Overhaul] Global single-trade bonus cap (min 50% base value / 500¢), linear rent scaling for Devil's Ticket & Golden Age, Lord of War cap (2/day, >=100¢), rent-scaled Overdraft with no debt rerolls/reforges.\n" +
            "• [51 Augments] Added 5 Quest Awakening augments that evolve mid-run and drop exclusive relics, plus 3 Pawnshop Soul augments (Spread Ledger, Floating Lease with 60¢ bridge fee, Gray Vault).\n" +
            "• [Tier-4 Prismatic Synergies & 6 Hidden Duo Combos] Upgrade all 5 traits to Tier-4 Prismatic, and unlock 6 hidden two-card combos.\n" +
            "• [Market Events, F8 Forge & Cross-Save Codex] Periodic Mystery Merchant (Trait Emblems & Prismatic Upgrade Scroll), 3-day Market Waves, F8 fixed-recipe crafting, and cross-save Codex & Milestones.";

        string changeNote = "v2.1.0: Added 8 Interactive Station Story Events with 8 custom 16-bit pixel-art event banners, Exclusive Augment Choices, 5-Tier Landlord Slot Machine, and safe crime/power tuning!";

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
            SteamUGC.SetItemContent(handle, contentDir);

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
