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
            "作者：汐  |  版本：1.1.0  |  GitHub：https://github.com/xiongmaoyan12/Hextech-Augments\n\n" +
            "为《深空当铺：可能是偷的》加入 LOL 蓝金风格的海克斯随机强化符文玩法（完全免费，订阅即玩，无需任何前置）。\n\n" +
            "【v1.1.0 重磅更新】\n" +
            "• 5 大开局空间站奇遇（Portals）：标准空间站 / 棱彩狂潮 / 黄金年代 / 黑市自由港 / 废土淘金热。\n" +
            "• 43 个原创海克斯符文 + 全卡幽默旁白：新增枪匠造子弹专属 4 卡（巧手翻新 / 军工匠人 / 弹盒魔术师 / 战争之王）、LOL 斗魂竞技场魔改 5 卡（质变：混沌 / 珠光护手 / 不祥契约 / 契约杀手 / 财运锻造器）及高风险整活 3 卡。\n" +
            "• 11 件《深空当铺》画风专属像素物品：5 种功能消耗品（海克斯刷新币 / 时空重铸芯片 / 黑市豁免令 / 海克斯属性锻造器 / 棱彩盲盒魔方）+ 6 件带持有光环的潘多拉大爆稀世藏品！\n" +
            "• 海克斯重铸系统：每局 1 次付费重铸（300¢）+ 时空重铸芯片免费重铸，中后期轻松转流派凑齐 5 大羁绊。\n" +
            "• 保留原生 4×3 潘多拉拖拽突变柜、4 档差异化芯片音效、零敏感权限绿标、完整中英双语、支持多 Mod 共存与老存档无缝升级。\n\n" +
            "---\n\n" +
            "Author: 汐  |  Version: 1.1.0  |  GitHub: https://github.com/xiongmaoyan12/Hextech-Augments\n" +
            "43 LOL-style Hextech Augments with bilingual flavor text, 5 Day-1 Station Portals, 5 Trait Synergies, Augment Reforging, 11 Custom Pixel-Art Hextech Items & Relics, and Native 4x3 Pandora's Pawn Cabinet. Free, Zero BepInEx, Zero sensitive permissions.";

        string enDesc =
            "Author: 汐  |  Version: 1.1.0  |  GitHub: https://github.com/xiongmaoyan12/Hextech-Augments\n\n" +
            "Bring the iconic LOL Hextech Augments roguelike experience to Probably Stolen! Completely free, native Steam Workshop mod — no BepInEx required, zero sensitive permissions.\n\n" +
            "[What's New in v1.1.0]\n" +
            "• 5 Day-1 Station Portals: Standard Station, Prismatic Party, Golden Age, Black Market Free Port, and Wasteland Gold Rush.\n" +
            "• 43 Custom Augments + Bilingual Flavor Text: Added 4 Gunsmith/Reloading augments, 5 LOL Arena-inspired augments (Transmute: Chaos, Jeweled Gauntlet, Ominous Pact, Contract Killer, Fortune Anvil), and 3 high-risk augments.\n" +
            "• 11 Custom Pixel-Art Hextech Items: 5 utility consumables (Reroll Coin, Chrono Reforge Chip, Pardon Pass, Stat Anvil, Prismatic Mystery Cube) + 6 rare passive-aura relics dropped from Pandora's Pawn jackpots.\n" +
            "• Augment Reforging: 1 paid reforge (300¢) per run + free reforges via Chrono Reforge Chips.\n" +
            "• Native 4x3 Drag-and-Drop Pandora's Pawn Cabinet, 5 Trait Synergies, 100% CN/EN Localization, Multi-Mod friendly.";

        Environment.SetEnvironmentVariable("SteamAppId", AppId.ToString());
        if (!SteamAPI.Init())
        {
            Console.WriteLine("ERROR: SteamAPI.Init() failed.");
            return 2;
        }

        try
        {
            // 内容包已由 Steam 后台上传成功 (ManifestID 4120229739713015418)，现在仅秒同步中英文 v1.1.0 简介与 GitHub 链接
            if (!PushStep("english", "english", title, enDesc, null, "v1.1.0 Major Update: 43 Augments with Flavor Text, 5 Station Portals, Reforging, 11 Custom Pixel Items & Relics.")) return 4;
            if (!PushStep("schinese", "schinese", title, zhDesc, null, "v1.1.0 重磅更新：5 大开局奇遇、海克斯重铸、43 张含旁白符文、11 件深空像素专属物品与 GitHub 开源链接！")) return 5;
            Console.WriteLine("V1.1.0 WORKSHOP UPDATE COMPLETE!");
            return 0;
        }
        finally
        {
            SteamAPI.Shutdown();
        }
    }

    private static bool PushStep(string tag, string lang, string title, string desc, string contentDir, string note)
    {
        done = false;
        failed = false;
        AppId_t app = new AppId_t(AppId);
        PublishedFileId_t fileId = new PublishedFileId_t(ExistingFileId);
        UGCUpdateHandle_t handle = SteamUGC.StartItemUpdate(app, fileId);
        if (!string.IsNullOrEmpty(lang)) SteamUGC.SetItemUpdateLanguage(handle, lang);
        if (!string.IsNullOrEmpty(title)) SteamUGC.SetItemTitle(handle, title);
        if (!string.IsNullOrEmpty(desc)) SteamUGC.SetItemDescription(handle, desc);
        if (!string.IsNullOrEmpty(contentDir)) SteamUGC.SetItemContent(handle, contentDir);

        var submitCall = CallResult<SubmitItemUpdateResult_t>.Create((res, ioFail) =>
        {
            if (ioFail || res.m_eResult != EResult.k_EResultOK)
            {
                Console.WriteLine($"ERROR [{tag}]: ioFail={ioFail}, result={res.m_eResult}");
                failed = true;
            }
            else
            {
                Console.WriteLine($"OK [{tag}]: PublishedFileId = {res.m_nPublishedFileId.m_PublishedFileId}");
            }
            done = true;
        });

        submitCall.Set(SteamUGC.SubmitItemUpdate(handle, note));
        EItemUpdateStatus lastStatus = EItemUpdateStatus.k_EItemUpdateStatusInvalid;
        DateTime end = DateTime.UtcNow.AddSeconds(120);
        while (!done && DateTime.UtcNow < end)
        {
            SteamAPI.RunCallbacks();
            EItemUpdateStatus st = SteamUGC.GetItemUpdateProgress(handle, out ulong proc, out ulong tot);
            if (st != lastStatus)
            {
                Console.WriteLine($"  [{tag}] Status: {st} ({proc}/{tot})");
                lastStatus = st;
            }
            Thread.Sleep(50);
        }
        return done && !failed;
    }
}
