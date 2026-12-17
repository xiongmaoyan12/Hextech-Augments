using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace DeepSpaceHextech
{
    internal static class PandoraSystem
    {
        private static GameGridInventory storage;
        private static PixelWindow cabinetWindow;
        private static HashSet<string> candidates;

        public static bool IsUnlocked
        {
            get { return HextechState.Current != null && HextechState.Current.Has("prismatic_pandora_pawn"); }
        }

        public static void OpenCabinetWindow()
        {
            try
            {
                if (!IsUnlocked) return;
                GameGridInventory inv = Storage;
                if (inv == null) return;
                if (cabinetWindow == null)
                {
                    cabinetWindow = MachineHelper.CreateMachineryWindow(
                        true,
                        MachineHelper.Panel("潘多拉突变柜 (4x3 · 每夜质变1件)", inv, "pandora"));
                    cabinetWindow.closeCallback = delegate { SyncFromStorage(); };
                }
                if (HextechState.Current != null && HextechState.Current.PandoraHasUnclaimedPrize)
                {
                    HextechState.Current.PandoraHasUnclaimedPrize = false;
                    HextechState.Current.Save();
                }
                cabinetWindow.Center().Show();
            }
            catch (Exception ex)
            {
                HextechLog.Error("Failed to open Pandora native cabinet window.", ex);
            }
        }

        public static void SyncFromStorage()
        {
            try
            {
                HextechState state = HextechState.Current;
                if (!IsUnlocked || state == null || !PlayerStore.HasInstance || storage == null) return;
                PlayerStore store = PlayerStore.Instance;
                if (storage.childItems == null || storage.childItems.Count == 0)
                {
                    if (!string.IsNullOrEmpty(state.PandoraItemJson))
                    {
                        state.PandoraItemJson = string.Empty;
                        state.PandoraLog = "突变柜当前为空。拖入物品后，打烊时将自动质变第 1 件物品。";
                        state.Save(store);
                    }
                    return;
                }
                GameItem first = storage.childItems[0];
                if (first != null)
                {
                    string json = store.EncodeItem(first);
                    if (!string.IsNullOrEmpty(json))
                    {
                        state.PandoraItemJson = json;
                        string display = first.GetDisplayName(true);
                        int extra = storage.childItems.Count - 1;
                        state.PandoraLog = extra > 0
                            ? $"待质变：{display}（其余 {extra} 件安全保留不变）"
                            : $"待质变：{display}（打烊后自动质变）";
                        state.Save(store);
                    }
                }
            }
            catch (Exception ex)
            {
                HextechLog.Error("Pandora SyncFromStorage failed safely.", ex);
            }
        }

        public static GameGridInventory Storage
        {
            get
            {
                try
                {
                    if (storage == null) storage = new GameGridInventory(4, 3);
                    RestoreIfNeeded();
                    return storage;
                }
                catch (Exception ex) { HextechLog.Error("Pandora inventory initialization failed.", ex); return null; }
            }
        }

        public static IList<GameItem> DepositChoices()
        {
            try
            {
                if (!IsUnlocked || !string.IsNullOrEmpty(HextechState.Current.PandoraItemJson)) return new List<GameItem>();
                EmporiumEntry entry = EmporiumEntry.Instance;
                if (entry == null || entry.backInvinvElement == null) return new List<GameItem>();
                return entry.backInvinvElement.childItems.Where(delegate(GameItem item)
                {
                    return item != null && item.parentInventory == entry.backInvinvElement;
                }).Take(6).ToList();
            }
            catch (Exception ex) { HextechLog.Error("Could not list Pandora deposit choices.", ex); return new List<GameItem>(); }
        }

        public static bool Deposit(GameItem item)
        {
            try
            {
                HextechState state = HextechState.Current;
                PlayerStore store = PlayerStore.Instance;
                GameGridInventory target = Storage;
                EmporiumEntry entry = EmporiumEntry.Instance;
                if (!IsUnlocked || state == null || store == null || entry == null || item == null ||
                    target == null || target.childItems.Count > 0 || !string.IsNullOrEmpty(state.PandoraItemJson) ||
                    item.parentInventory != entry.backInvinvElement)
                    return false;

                // Build a complete private save-node representation before moving ownership.
                string json = store.EncodeItem(item);
                if (string.IsNullOrEmpty(json) || target.TryFindOneValidInventorySlot(item) == null) return false;
                if (GraphUtils.TryAccept(target, item) != 1) return false;
                state.PandoraItemJson = json;
                state.PandoraLog = "物品已托管，等待本日打烊突变。";
                state.Save(store);
                return true;
            }
            catch (Exception ex) { HextechLog.Error("Pandora deposit failed safely.", ex); return false; }
        }

        public static bool Withdraw()
        {
            try
            {
                HextechState state = HextechState.Current;
                EmporiumEntry entry = EmporiumEntry.Instance;
                GameGridInventory target = entry == null ? null : entry.backInvinvElement;
                GameGridInventory source = Storage;
                if (!IsUnlocked || state == null || string.IsNullOrEmpty(state.PandoraItemJson) ||
                    target == null || source == null || source.childItems.Count == 0) return false;
                GameItem item = source.childItems[0];
                if (item == null || target.TryFindOneValidInventorySlot(item) == null) return false;
                if (GraphUtils.TryAccept(target, item) != 1) return false;
                state.PandoraItemJson = string.Empty;
                state.PandoraLog = "已取回托管物品。";
                state.Save();
                return true;
            }
            catch (Exception ex) { HextechLog.Error("Pandora withdrawal failed safely.", ex); return false; }
        }

        public static string Status()
        {
            SyncFromStorage();
            HextechState state = HextechState.Current;
            if (state == null) return "等待载入存档。";
            if (storage != null && storage.childItems != null && storage.childItems.Count > 0 && storage.childItems[0] != null)
            {
                string name = storage.childItems[0].GetDisplayName(true);
                return $"柜内当前首件：{name}（估值 {storage.childItems[0].unitValue}）";
            }
            return string.IsNullOrEmpty(state.PandoraItemJson) ? "突变柜当前为空。" : "已托管一件物品。";
        }

        public static void MutateAtNight(HextechState state, int day)
        {
            try
            {
                SyncFromStorage();
                if (state == null || !state.Has("prismatic_pandora_pawn") ||
                    string.IsNullOrEmpty(state.PandoraItemJson) || state.LastPandoraMutationDay == day) return;
                GameGridInventory inventory = Storage;
                if (inventory == null || inventory.childItems.Count == 0) return;
                GameItem item = inventory.childItems[0];
                if (item == null) return;
                long oldValue = Math.Max(1L, item.unitValue);
                float roll = UnityEngine.Random.value;
                HextechBalanceConfig bal = HextechBalanceConfig.Current;
                float jackpotRate = bal.PandoraJackpotChance
                    + (HextechSynergy.IsActive(state, "syn_gambler") ? bal.PandoraSynergyJackpotBonus : 0f)
                    + (state.Has("quest_void_alchemist") ? 0.05f : 0f);
                bool voidAwakened = state.IsAwakened("quest_void_alchemist");
                float gainCutoff = jackpotRate + bal.PandoraGainChance;
                float lossCutoff = voidAwakened ? 1.01f : (gainCutoff + bal.PandoraLossChance);
                string outcome;
                HextechSfx sfx;
                Color toastColor;
                if (roll < jackpotRate)
                {
                    state.PandoraJackpotsRun++;
                    if (state.PandoraJackpotsRun >= 5)
                        HextechCodexStore.UnlockAchievement("ach_pandora_5", "单局潘多拉累计大爆 5 次", "Hit 5 Pandora Jackpots in one run");

                    float multiplier = UnityEngine.Random.Range(2.0f, 2.6f);
                    long targetVal = Math.Min(oldValue + 1500L, Math.Max(oldValue + 10L, (long)Mathf.RoundToInt(oldValue * multiplier)));
                    GameItem prize = null;
                    // 觉醒【虚空炼金师】必掉藏品或魔方；否则 35% 概率
                    if (voidAwakened || UnityEngine.Random.value < 0.35f)
                    {
                        string specialId = UnityEngine.Random.value < 0.28f
                            ? HextechItems.PrismCube
                            : HextechItems.AllRelics[UnityEngine.Random.Range(0, HextechItems.AllRelics.Length)];
                        prize = DirectoryMaster.Item(specialId);
                    }
                    if (prize == null) prize = CreateRarePrize(oldValue, multiplier);
                    if (prize != null)
                    {
                        if (prize.unitValue > targetVal && !prize.identifier.StartsWith("hextech_")) prize.SetValue(targetVal);
                        Replace(inventory, item, prize);
                        item = prize;
                    }
                    else
                    {
                        item.SetValue(targetVal);
                    }
                    // 隐藏组合技【混沌熔炉】：20% 概率双倍出货（额外空投 1 件稀世藏品或魔方）
                    if (HextechSynergy.IsComboActive(state, "combo_chaos_forge") && UnityEngine.Random.value < 0.20f)
                    {
                        HextechItems.SpawnRandomRelicToShop();
                    }
                    // 25% 额外附赠 1 枚时空重铸芯片到桌面
                    if (UnityEngine.Random.value < 0.25f) HextechItems.SpawnToShop(HextechItems.ReforgeChip);
                    outcome = HextechLoc.T($"★ 大爆！质变为高阶稀有品：{item.GetDisplayName(true)}（估值 {item.unitValue}¢）",
                        $"★ JACKPOT! Mutated into {item.GetDisplayName(true)} ({item.unitValue}¢)");
                    sfx = HextechSfx.PandoraJackpot;
                    toastColor = new Color(0.82f, 0.45f, 1f);
                }
                else if (roll < gainCutoff)
                {
                    float multiplier = UnityEngine.Random.Range(1.2f, 1.6f);
                    long targetVal = Math.Min(oldValue + 600L, Math.Max(oldValue + 5L, (long)Mathf.RoundToInt(oldValue * multiplier)));
                    item.SetValue(targetVal);
                    outcome = $"▲ 小赚！{item.GetDisplayName(true)} 升值至 {item.unitValue}¢";
                    sfx = HextechSfx.PandoraGain;
                    toastColor = new Color(0.18f, 0.92f, 0.88f);
                }
                else if (roll < lossCutoff)
                {
                    float multiplier = UnityEngine.Random.Range(0.6f, 0.9f);
                    item.unitValue = Math.Max(1L, (long)Mathf.RoundToInt(oldValue * multiplier));
                    outcome = $"▼ 小亏：{item.GetDisplayName(true)} 贬值至 {item.unitValue}¢";
                    sfx = HextechSfx.PandoraLoss;
                    toastColor = new Color(1f, 0.72f, 0.22f);
                }
                else
                {
                    GameItem scrap = DirectoryMaster.Item("scrap_metal");
                    if (scrap != null)
                    {
                        scrap.SetValue(UnityEngine.Random.Range(5, 20));
                        Replace(inventory, item, scrap);
                        item = scrap;
                    }
                    else
                    {
                        item.SetValue(Math.Max(1L, (long)Mathf.RoundToInt(oldValue * 0.2f)));
                    }
                    outcome = $"✕ 炼成废铁！可配合「废料炼金」拆解回收（估值 {item.unitValue}¢）";
                    sfx = HextechSfx.PandoraScrap;
                    toastColor = new Color(0.75f, 0.40f, 0.40f);
                }
                state.PandoraItemJson = PlayerStore.Instance.EncodeItem(item);
                state.PandoraLog = $"第 {day} 天开奖：{outcome}";
                state.LastPandoraMutationDay = day;
                state.PandoraHasUnclaimedPrize = true;
                state.RecordStat("prismatic_pandora_pawn", (int)(item.unitValue - oldValue));
                HextechQuests.Advance("quest_void_alchemist", 1);
                HextechWeeklyContracts.OnPandoraMutated(sfx == HextechSfx.PandoraJackpot);
                HextechAudio.Play(sfx);
                if (HextechUI.Instance != null) HextechUI.Instance.ShowToast("潘多拉突变柜", outcome, toastColor);
            }
            catch (Exception ex) { HextechLog.Error("Pandora mutation failed safely.", ex); }
        }

        private static void RestoreIfNeeded()
        {
            HextechState state = HextechState.Current;
            if (state == null || string.IsNullOrEmpty(state.PandoraItemJson) || storage.childItems.Count > 0) return;
            try
            {
                SaveState save = JsonUtility.FromJson<SaveState>(state.PandoraItemJson);
                if (save == null || save.saveItems == null) return;
                GameItem item = SaveManager.DecodeNodes(save.saveItems);
                if (item == null) return;
                if (storage.TryFindOneValidInventorySlot(item) != null && GraphUtils.TryAccept(storage, item) == 1)
                    return;
                // The modData snapshot remains authoritative if the grid cannot accept the item.
                if (item.parentInventory == null) item.Destroy();
            }
            catch (Exception ex) { HextechLog.Error("Pandora saved item could not be restored.", ex); }
        }

        private static void Replace(GameGridInventory inventory, GameItem oldItem, GameItem replacement)
        {
            if (inventory == null || oldItem == null || replacement == null) return;
            if (inventory.TryFindOneValidInventorySlot(replacement) == null)
            {
                if (replacement.parentInventory == null) replacement.Destroy();
                return;
            }
            inventory.Expel(oldItem);
            if (GraphUtils.TryAccept(inventory, replacement) == 1)
            {
                if (oldItem.parentInventory == null) oldItem.Destroy();
            }
            else
            {
                if (replacement.parentInventory == null) replacement.Destroy();
                if (oldItem.parentInventory == null && inventory.TryFindOneValidInventorySlot(oldItem) != null)
                    GraphUtils.TryAccept(inventory, oldItem);
            }
        }

        private static GameItem CreateRarePrize(long value, float multiplier)
        {
            try
            {
                if (candidates == null) BuildCandidateCache();
                if (candidates == null || candidates.Count == 0) return null;
                string[] ids = candidates.ToArray();
                string id = ids[UnityEngine.Random.Range(0, ids.Length)];
                GameItem item = DirectoryMaster.Item(id);
                if (item == null) return null;
                item.SetValue((long)Math.Round(value * multiplier));
                return item;
            }
            catch (Exception ex) { HextechLog.Error("Could not create a rare Pandora prize.", ex); return null; }
        }

        private static void BuildCandidateCache()
        {
            candidates = new HashSet<string>();
            try
            {
                string[] ids = DirectoryMaster.GetIdentifierList<GameItem>().ToArray();
                List<Tuple<string, long>> viable = new List<Tuple<string, long>>();
                for (int i = 0; i < ids.Length; i++)
                {
                    string id = ids[i];
                    if (string.IsNullOrEmpty(id) || !(id.IndexOf("luxury", StringComparison.OrdinalIgnoreCase) >= 0 ||
                        id.IndexOf("jewel", StringComparison.OrdinalIgnoreCase) >= 0 ||
                        id.IndexOf("gem", StringComparison.OrdinalIgnoreCase) >= 0 ||
                        id.IndexOf("antique", StringComparison.OrdinalIgnoreCase) >= 0 ||
                        id.IndexOf("artifact", StringComparison.OrdinalIgnoreCase) >= 0 ||
                        id.IndexOf("collectible", StringComparison.OrdinalIgnoreCase) >= 0)) continue;
                    GameItem prototype = DirectoryMaster.Create<GameItem>(id);
                    if (prototype == null) continue;
                    long value = prototype.unitValue;
                    prototype.Destroy();
                    if (value >= 100) viable.Add(Tuple.Create(id, value));
                }
                foreach (Tuple<string, long> row in viable.OrderByDescending(delegate(Tuple<string, long> p) { return p.Item2; }).Take(80))
                    candidates.Add(row.Item1);
            }
            catch (Exception ex) { HextechLog.Error("Rare item registry scan failed.", ex); }
        }
    }
}
