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
        string description =
            "作者：汐  |  版本：1.0.0\n\n" +
            "为《深空当铺：可能是偷的》加入 LOL 蓝金风格的海克斯随机强化符文玩法（完全免费，订阅即玩，无需任何前置）。\n\n" +
            "【玩法亮点】\n" +
            "• 31 个原创海克斯符文：白银 / 黄金 / 棱彩三阶，覆盖柜台鉴宝、黑市走私、工业枪匠育种、派系生存、经济赌狗、废土拾荒 6 大流派。\n" +
            "• 5 大流派羁绊：同流派凑齐 2 张及以上自动激活额外加成（鉴宝宗师 / 黑市霸主 / 工业巨擘 / 废土拾荒王 / 深空赌神）。\n" +
            "• 原生 4×3 潘多拉突变物品柜：直接用鼠标把物品拖进去，不占背包空间！每夜打烊自动质变 1 件物品（20% 大爆 / 50% 小赚 / 20% 小亏 / 10% 废铁），附带 4 档不同音效。\n" +
            "• 顺手的 LOL 海克斯体验：开局第 1 天 + 每隔 5~7 天（可自调）弹出同品质三选一悬浮卡牌；首次每张卡免费刷新 1 次，后续 50¢ 起步按轮 +10¢；按 F8 或点右下角金色六边形「海」字图标，随时查看已选符文、单局战绩统计、符文图鉴和无限叠加开关。\n" +
            "• 兼容与安全：零敏感权限警告，支持与其他 Mod 同时启用、不冲突，存档独立绑定、开新档自动重置，自动跟随游戏切换中英文。\n\n" +
            "---\n\n" +
            "Author: 汐  |  Version: 1.0.0\n\n" +
            "Bring the LOL Hextech Augments roguelike experience to Probably Stolen! Free, native Workshop mod — no BepInEx required, zero sensitive permissions.\n" +
            "• 31 Custom Augments across Silver, Gold & Prismatic tiers\n" +
            "• 5 Trait Synergies (2+ augments of the same archetype)\n" +
            "• Native 4x3 Drag-and-Drop Pandora's Pawn Cabinet with 4 distinct synthesized sound effects\n" +
            "• Auto CN/EN Localization, plays nicely alongside other mods.";

        Environment.SetEnvironmentVariable("SteamAppId", AppId.ToString());
        if (!SteamAPI.Init())
        {
            Console.WriteLine("ERROR: SteamAPI.Init() failed.");
            return 2;
        }

        try
        {
            AppId_t app = new AppId_t(AppId);
            PublishedFileId_t fileId = new PublishedFileId_t(ExistingFileId);
            UGCUpdateHandle_t handle = SteamUGC.StartItemUpdate(app, fileId);
            SteamUGC.SetItemDescription(handle, description);
            SteamUGC.SetItemUpdateLanguage(handle, "schinese");

            var submitCall = CallResult<SubmitItemUpdateResult_t>.Create((res, ioFail) =>
            {
                if (ioFail || res.m_eResult != EResult.k_EResultOK)
                {
                    Console.WriteLine($"ERROR: SubmitItemUpdate failed: ioFail={ioFail}, result={res.m_eResult}");
                    failed = true;
                }
                else
                {
                    Console.WriteLine($"UPDATED DESCRIPTION! PublishedFileId = {res.m_nPublishedFileId.m_PublishedFileId}");
                }
                done = true;
            });

            submitCall.Set(SteamUGC.SubmitItemUpdate(handle, "v1.0.0 Updated Workshop description and author credit."));
            DateTime end = DateTime.UtcNow.AddSeconds(60);
            while (!done && DateTime.UtcNow < end)
            {
                SteamAPI.RunCallbacks();
                Thread.Sleep(50);
            }
            return failed || !done ? 4 : 0;
        }
        finally
        {
            SteamAPI.Shutdown();
        }
    }
}
