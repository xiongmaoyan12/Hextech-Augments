# Deep Space Hextech Augments (Probably Stolen) — MODLOG & Recon Report

## 1. Environment & Recon Summary
- **Game**: *Probably Stolen*（《深空当铺：可能是偷的》）, Steam AppID `4348910`
- **Install Path**: `D:\Steam\steamapps\common\Probably Stolen`
- **Engine**: Unity `2021.3.45f2` (Mono backend, `Assembly-CSharp.dll`, unobfuscated)
- **Anti-Cheat**: None
- **Saves**: `C:\Users\Administrator\AppData\LocalLow\Questing Goose Studio\Probably Stolen`
- **Backup Created**: `C:\Users\Administrator\.universal-modder\backups\probably-stolen-pre-mod\20261211-164224.zip` (108 files, 356.9 MB)
- **Mod Loader Installed**: BepInEx `v5.4.23.6` (win x64) extracted into game root (`winhttp.dll`, `doorstop_config.ini`, `BepInEx/`)
- **Decompiled Source (private, outside repo)**: `C:\Users\Administrator\.universal-modder\decomp\probably-stolen\` (947 `.cs` files via `ilspycmd 8.2.0.7535` + `.NET 8.0.428`)

## 2. Verified Game Interfaces (Hook Map)

| Subsystem | Key Classes & Members | Usage in Hextech Mod |
| :--- | :--- | :--- |
| **Save Persistence** | `PlayerStore.modData` (`Dictionary<string, string>`), `PlayerStore.ModData()`, `PlayerStore.StartNewGame()`, `PlayerStore.LoadGame()` | 原生自带 Mod 存档字典，直接序列化本局已选海克斯、刷新费用计数、豪赌倒计时、潘多拉槽物品，天然跟随存档与新档重置 |
| **Day / Week / Night Cycle** | `PlayerStore.BeginDay()`, `PlayerStore.DAY_IN_WEEK = 7`, `StartOfDayUIManager.ShowMorningReport()`, `EndOfDayUIManager.OnEndDayButtonClick()`, `PlayerStore.nightlyAction`, `PlayerStore.nightLogs` | 第 1 天 + 每 5~7 天触发三选一；每周五触发黑色星期五；每日播报拾荒运势；每日结算利息/维护费/突变/自动收货 |
| **Cash / Rent / Services** | `PlayerStore.playerCash`, `PlayerStore.rentValue`, `PlayerStore.dayUntilRent`, `PlayerStore.RentIncrease()`, `PlayerStore.UpdateServiceCost()`, `PlayerStore.storeService` (`List<StoreService>`), `PlayerStore.dayWithoutInsurance` | 利滚利、节能改造、房东克星、全知义眼维护费、赛博电网、豪赌一把动态资金与强制保护费翻倍 |
| **Appraisal & Bargain** | `AppraisalHelper.GetCorrectBaseValue`, `AppraisalHelper.CreateAppraisalTooltip`, `BargainUIManager.GetBargainSuccessChance`, `BargainUIManager.GetBargainLeaveChance`, `BargainUIManager.GetPreBargainValue` | 火眼金睛、开门红、砍价大师、鉴宝分红、全知义眼 |
| **Crime, Raid & Labeler** | `SecData.CommitCrime`, `SecData.ApplyCrimeModifier`, `SecData.GetTotalCrimeValue`, `SecData.IsOfficerPending`, `SecData.SendOfficer`, `LabelerHelper`, `VendingMachineHelper.IsMislabelled` | 抹除指纹、以假乱真、线人通风、空间站教父 |
| **Vending & Machines** | `VendingMachineHelper.GetSaleChance`, `VendingMachineHelper.GetVendingPrice`, `VendingMachineHelper.HandleNight`, `MachineProgressHelper.ContinueProgressTypeMachine`, `MachineProgressHelper.GetFinishedItem`, `MachineProgressHelper.ConsumeRequiredAdditionalItems`, `MachineFurnace` | 超级货架、工业超频、军火专家、自动化帝国、黑色星期五 |
| **Reputation & Clients** | `StoreReputation.ModReputation`, `StoreReputation.OnItemTraded`, `StoreClientManager`, `PlayerStore.GetNextClient`, `PlayerStore.QueueFuturClient` | 八面玲珑、VIP 客户、商业奇才 |
| **Scavenge & Salvage** | `ScavHelper.GetRandomScavengedItem`, `ScavHelper.SpawnDumpingGroundLoot`, `ScavHelper.ScavengeDumpingGrounds`, `SalvageHelper.TrySalvage` | 拾荒者 I / II / III、废料炼金 |
| **Starting Perks** | `PlayerStore.startingPerks`, `StartingPerkList` | 检测是否拥有「警觉」特性，自动过滤 `[银] 赛博电网` 防止废卡，以及处理 `[彩] 豪赌一把` 的强制保护费 |
| **Native Pixel UI & Grid** | `CustomUIBuilder`, `CustomUIManager`, `CustomUIWindow`, `VendingMachineHelper.CreateMachineInventoryWindow` (`PixelWindow` + `GameInventory`) | 构建赛博朋克像素风「海」字按钮、三选一弹窗、已选海克斯与设置面板（`F8`），以及 `[彩] 潘多拉的当铺` `4×3` 专属单槽 |

## 3. Next Step
- Hand off the C# BepInEx 5 plugin architecture & implementation to **Codex** (`codex_run_task`) in `d:\Antigravity\probably-stolen-hextech\`, targeting `netstandard2.0` / `net472`, referencing game Managed DLLs + BepInEx 5 DLLs.
- Build, deploy to `D:\Steam\steamapps\common\Probably Stolen\BepInEx\plugins\`, launch game to verify BepInEx initialization, UI rendering, save/load, and core augment hooks.
