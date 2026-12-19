using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using HarmonyLib;
using UnityEngine;

namespace DeepSpaceHextech
{
    /// <summary>
    /// 《深空当铺：可能是偷的》原生 Steam 创意工坊入口（IMod，零 BepInEx 前置，零敏感权限）。
    /// </summary>
    public sealed class DeepSpaceHextechMod : IMod
    {
        public const string ModId = "deepspace.hextech";
        private GameObject hostObject;

        public void Init(ModManifest manifest)
        {
            HextechItems.RegisterHooks();
            HextechLog.Info("Hextech Augments v2.3.1 initialized.");
        }

        public void OnEnable()
        {
            try
            {
                HextechItems.RegisterHooks();
                if (hostObject != null) return;
                hostObject = new GameObject("DeepSpaceHextech.Host");
                UnityEngine.Object.DontDestroyOnLoad(hostObject);
                hostObject.AddComponent<DeepSpaceHextechPlugin>();
                HextechLog.Info("Hextech Augments enabled.");
            }
            catch (Exception ex)
            {
                HextechLog.Error("OnEnable failed.", ex);
            }
        }

        public void OnDisable()
        {
            try
            {
                HextechItems.UnregisterHooks();
                if (hostObject != null)
                {
                    UnityEngine.Object.Destroy(hostObject);
                    hostObject = null;
                }
                HextechLog.Info("Hextech Augments disabled.");
            }
            catch (Exception ex)
            {
                HextechLog.Error("OnDisable failed.", ex);
            }
        }
    }

    public sealed class DeepSpaceHextechPlugin : MonoBehaviour
    {
        private Harmony harmony;
        private float offerReadyAt;
        private bool offerQueued;
        private bool portalQueued;
        private bool portalShown;
        private bool storyEventQueued;
        private HextechStoryEvent pendingStoryEvent;
        private string pendingReforgeTargetId;

        public HextechSettings Settings { get; private set; }
        public static DeepSpaceHextechPlugin Instance { get; private set; }

        private void Awake()
        {
            Instance = this;
            try
            {
                ModConfig config = ModHelper.GetConfig(DeepSpaceHextechMod.ModId);
                Settings = new HextechSettings(config);
                HextechBalanceConfig.LoadOrCreate();
                if (PlayerStore.HasInstance)
                    HextechState.Load(PlayerStore.Instance, false);
                harmony = new Harmony("com.deepspace.hextech");
                harmony.PatchAll(Assembly.GetExecutingAssembly());
                HextechLog.Info("DeepSpaceHextech 1.0.0 loaded; Harmony patches installed.");
            }
            catch (Exception ex)
            {
                HextechLog.Error("Plugin initialization failed:", ex);
            }
        }

        private void Start()
        {
            try
            {
                HextechUI ui = gameObject.GetComponent<HextechUI>();
                if (ui == null) ui = gameObject.AddComponent<HextechUI>();
                ui.Initialize(this);
                ui.PandoraUnlockedProvider = delegate { return Has("prismatic_pandora_pawn"); };
                ui.PandoraStatusProvider = GetPandoraStatus;
                ui.StatusProvider = GetStatus;
                ui.PandoraItemsProvider = PandoraSystem.DepositChoices;
                ui.PandoraDepositItemRequested = delegate(GameItem item) { PandoraSystem.Deposit(item); };
                ui.PandoraWithdrawRequested = delegate { PandoraSystem.Withdraw(); };
            }
            catch (Exception ex) { HextechLog.Error("UI initialization failed.", ex); }
        }

        private void Update()
        {
            try
            {
                if (Settings == null) return;
                if (Input.GetKeyDown(Settings.Hotkey.Value) && HextechUI.Instance != null)
                    HextechUI.Instance.TogglePanel();
                if (PlayerStore.HasInstance && StoreStation.Instance != null)
                {
                    HextechState state = EnsureState();
                    int day = CurrentDay();
                    if (state != null && !state.PortalChosen && day == 1 && state.SelectedIds.Count == 0 && !portalQueued && !portalShown)
                    {
                        if (Settings.EnableOpeningPortal.Value)
                        {
                            portalQueued = true;
                            offerReadyAt = Time.unscaledTime + 0.7f;
                        }
                        else
                        {
                            state.PortalChosen = true;
                            state.PortalId = "portal_standard";
                            state.Save();
                        }
                    }
                    else if (state != null && state.PortalChosen && !state.OfferOpen && !offerQueued && CanOffer(day, state))
                    {
                        OpenNewOffer(state, day);
                        QueueOffer(0.8f);
                    }
                }
                TryOpenQueuedPortal();
                TryOpenQueuedOffer();
                TryOpenQueuedStoryEvent();
            }
            catch (Exception ex) { HextechLog.Error("Update failed safely.", ex); }
        }

        private void OnDestroy()
        {
            try
            {
                if (harmony != null) harmony.UnpatchAll("com.deepspace.hextech");
                if (Instance == this) Instance = null;
            }
            catch (Exception ex) { HextechLog.Error("Unpatch failed.", ex); }
        }

        internal void ConfigurePandoraUI(HextechUI ui)
        {
            if (ui == null) return;
            ui.PandoraItemsProvider = PandoraSystem.DepositChoices;
            ui.PandoraDepositItemRequested = delegate(GameItem item) { PandoraSystem.Deposit(item); };
            ui.PandoraWithdrawRequested = delegate { PandoraSystem.Withdraw(); };
        }

        public void OnNewGame()
        {
            try
            {
                HextechState.Load(PlayerStore.Instance, true);
                HextechState.Current.NextOfferDay = 1;
                HextechState.Current.Save();
                offerQueued = false;
                portalQueued = false;
                portalShown = false;
                if (HextechWhatsNew.ShouldShowForCurrentVersion() && HextechUI.Instance != null)
                {
                    HextechUI.Instance.ShowWhatsNewPopup();
                }
            }
            catch (Exception ex) { HextechLog.Error("New-run initialization failed.", ex); }
        }

        public void OnGameLoaded()
        {
            try
            {
                if (!PlayerStore.HasInstance) return;
                HextechState.Load(PlayerStore.Instance, false);
                HextechState state = HextechState.Current;
                portalQueued = false;
                portalShown = false;
                int day = CurrentDay();
                if (state.OfferOpen && state.OfferIds.Count > 0)
                    QueueOffer(0.5f);
                else if (CanOffer(day, state))
                {
                    OpenNewOffer(state, day);
                    QueueOffer(0.8f);
                }
                if (HextechWhatsNew.ShouldShowForCurrentVersion() && HextechUI.Instance != null)
                {
                    HextechUI.Instance.ShowWhatsNewPopup();
                }
            }
            catch (Exception ex) { HextechLog.Error("Save load recovery failed.", ex); }
        }

        public void OnMorningUIOpened()
        {
            try
            {
                HextechState state = EnsureState();
                if (state == null) return;
                HextechEffects.OnMorning(state);
                int day = CurrentDay();
                if (state.OfferOpen && state.OfferIds.Count > 0)
                    QueueOffer(1.25f);
                else if (CanOffer(day, state))
                {
                    OpenNewOffer(state, day);
                    QueueOffer(1.25f);
                }
                state.Save();
            }
            catch (Exception ex) { HextechLog.Error("Morning processing failed safely.", ex); }
        }

        public void OnDayBegan()
        {
            try
            {
                HextechState state = EnsureState();
                if (state == null) return;
                int day = CurrentDay();
                HextechEffects.OnDayBegan(state, day);
                HextechWeeklyContracts.EnsureWeekInitialized(state, day);

                // v2.1.1 浮动租约：应急垫付金 2 天到期无息归还
                if (state.LeaseBridgeAmount > 0 && day >= state.LeaseExpireDay && PlayerStore.HasInstance)
                {
                    int repay = state.LeaseBridgeAmount;
                    PlayerStore.Instance.playerCash -= repay;
                    state.LeaseBridgeAmount = 0;
                    state.LeaseContractType = 0;
                    if (HextechUI.Instance != null)
                        HextechUI.Instance.ShowToast(
                            HextechLoc.T("浮动租约 · 归还垫付款", "Floating Lease · Bridge Repaid"),
                            HextechLoc.T($"2 天应急垫付到期，已无息归还房东 {repay}¢。", $"2-day rent bridge expired. Repaid {repay}¢ interest-free."),
                            new Color(0.28f, 0.82f, 0.96f));
                }

                // v2.1.1 若有待领空投物品且当前在店里，晨间自动尝试投递
                if (state.PendingDeliveryIds != null && state.PendingDeliveryIds.Count > 0)
                    HextechItems.ClaimPendingDeliveries(silentIfNone: true);

                // v2.1.1 若有恶魔当票残留未选完的额外三选一，优先恢复
                if (state.ExtraOffersRemaining > 0 && !state.OfferOpen)
                {
                    OpenNewOffer(state, day);
                    QueueOffer(1.0f);
                }
                else if (CanOffer(day, state) && !state.OfferOpen)
                {
                    OpenNewOffer(state, day);
                    QueueOffer(1.25f);
                }
                else if (Settings.EnableStoryEvents.Value && day >= state.NextStoryEventDay && day != state.NextOfferDay && !state.OfferOpen && !offerQueued && !portalQueued)
                {
                    HextechStoryEvent evt = HextechEvents.RollEvent(state);
                    if (evt != null)
                    {
                        state.NextStoryEventDay = day + UnityEngine.Random.Range(5, 7);
                        if (!evt.Repeatable && !state.SeenStoryEvents.Contains(evt.Id))
                            state.SeenStoryEvents.Add(evt.Id);
                        pendingStoryEvent = evt;
                        storyEventQueued = true;
                        offerReadyAt = Time.unscaledTime + 1.4f;
                    }
                }
                state.Save();
            }
            catch (Exception ex) { HextechLog.Error("Day-start effects failed safely.", ex); }
        }

        public void OnNightEnded()
        {
            try
            {
                HextechState state = EnsureState();
                if (state == null) return;
                HextechEffects.OnNightEnded(state, CurrentDay());
                if (PlayerStore.HasInstance) V23DailyHelper.OnNightEnded(state, PlayerStore.Instance, CurrentDay());
                state.Save();
            }
            catch (Exception ex) { HextechLog.Error("Night-settlement effects failed safely.", ex); }
        }

        public bool Has(string id)
        {
            HextechState state = HextechState.Current;
            return state != null && state.Has(id);
        }

        public void OnChooseCard(string id)
        {
            try
            {
                HextechState state = EnsureState();
                HextechCard card = AugmentCatalog.Get(id);
                if (state == null || card == null || !state.OfferIds.Contains(id)) return;
                if (state.SelectedIds.Contains(id)) return;

                int replacementIndex = FindScavengerReplacement(state, id);
                // 兼容老内存字段与持久化字段：重铸是 1 换 1，恶魔当票额外选卡豁免上限，绝不被 MaxAugments 卡死！
                string reforgeTarget = !string.IsNullOrEmpty(state.PendingReforgeTargetId)
                    ? state.PendingReforgeTargetId
                    : pendingReforgeTargetId;
                bool isReforge = !string.IsNullOrEmpty(reforgeTarget);
                bool isExtraOffer = !isReforge && state.ExtraOffersRemaining > 0;

                if (!isReforge && !isExtraOffer && replacementIndex < 0 && !Settings.AllowInfiniteAugments.Value &&
                    state.SelectedIds.Count >= Settings.MaxAugments.Value + (state.ShopRankTier >= 2 ? 1 : 0)) return;

                List<SynergyInfo> beforeSynergies = HextechSynergy.GetActiveSynergies(state);

                if (isReforge)
                {
                    state.SelectedIds.Remove(reforgeTarget);
                    state.PendingReforgeTargetId = string.Empty;
                    state.PendingReforgePaidType = string.Empty;
                    pendingReforgeTargetId = null;
                    HextechWeeklyContracts.OnWorkshopAction();
                }
                else if (replacementIndex >= 0) state.SelectedIds.RemoveAt(replacementIndex);

                state.SelectedIds.Add(id);
                HextechCodexStore.MarkDiscovered(id);
                state.OfferOpen = false;
                state.OfferIds.Clear();
                state.OfferFreeRefreshes.Clear();
                state.FirstOfferPending = false;
                int day = CurrentDay();

                if (isExtraOffer)
                {
                    state.ExtraOffersRemaining = Math.Max(0, state.ExtraOffersRemaining - 1);
                }
                else if (!isReforge)
                {
                    state.OffersCompletedCount++;
                    state.NextOfferDay = day + Mathf.Clamp(Settings.TriggerIntervalDays.Value, 5, 7);
                }

                // [彩] 质变：混沌 — 全池纯随机直接获得 2 张其他海克斯（不占上限）
                if (id == "prismatic_transmute_chaos")
                {
                    List<HextechCard> chaosPool = GetAvailable(null, new HashSet<string>(state.SelectedIds));
                    Shuffle(chaosPool);
                    int granted = 0;
                    for (int k = 0; k < chaosPool.Count && granted < 2; k++)
                    {
                        HextechCard bonusCard = chaosPool[k];
                        if (bonusCard.Id == "prismatic_transmute_chaos" || bonusCard.Id == "prismatic_devil_pawn") continue;
                        state.SelectedIds.Add(bonusCard.Id);
                        HextechCodexStore.MarkDiscovered(bonusCard.Id);
                        HextechEffects.OnCardChosen(bonusCard, state, day);
                        granted++;
                        if (HextechUI.Instance != null)
                            HextechUI.Instance.ShowToast(HextechLoc.T("质变：混沌！", "Transmute: Chaos!"),
                                HextechLoc.T($"随机获得：{HextechLoc.CardName(bonusCard)}", $"Randomly gained: {HextechLoc.CardName(bonusCard)}"),
                                new Color(0.77f, 0.48f, 0.98f));
                    }
                    state.RecordStat("prismatic_transmute_chaos", 0);
                }

                // [彩] 恶魔当票 — 立刻连续额外触发 2 次三选一（真正连拿两张有效新卡且豁免上限！），房租线性 +15%
                if (id == "prismatic_devil_pawn")
                {
                    state.DevilPawnStacks++;
                    state.ExtraOffersRemaining += 2;
                    if (PlayerStore.HasInstance)
                        PlayerStore.Instance.rentValue = Mathf.RoundToInt(PlayerStore.Instance.rentValue * 1.15f);
                    state.RecordStat("prismatic_devil_pawn", 0);
                }
                bool triggerExtraOffer = !isReforge && state.ExtraOffersRemaining > 0;

                // [彩] 财运锻造器 / [银] 海克斯收藏家：选中时立即赠送首件专属道具
                if (id == "prismatic_fortune_anvil")
                {
                    state.LastAnvilGiftDay = day;
                    HextechItems.SpawnToShop(HextechItems.StatAnvil);
                }
                else if (id == "silver_hextech_collector")
                {
                    state.LastCollectorGiftDay = day;
                    HextechItems.SpawnToShop(HextechItems.RerollCoin);
                }

                // [彩] 镜像复制器：随机复制 1 个当前已拥有的白银或黄金海克斯
                if (id == "prismatic_mirror_cloner")
                {
                    List<HextechCard> mirrorPool = new List<HextechCard>();
                    foreach (string ownedId in state.SelectedIds)
                    {
                        if (ownedId == id) continue;
                        HextechCard c = AugmentCatalog.Get(ownedId);
                        if (c != null && (c.Quality == HextechQuality.Silver || c.Quality == HextechQuality.Gold))
                            mirrorPool.Add(c);
                    }
                    if (mirrorPool.Count > 0)
                    {
                        HextechCard picked = mirrorPool[UnityEngine.Random.Range(0, mirrorPool.Count)];
                        state.MirroredAugmentId = picked.Id;
                        state.RecordStat("prismatic_mirror_cloner", 0);
                        if (HextechUI.Instance != null)
                            HextechUI.Instance.ShowToast("镜像复制器", $"已复制「{picked.Name}」，核心收益直接翻倍！", new Color(0.82f, 0.45f, 1f));
                    }
                }

                HextechEffects.OnCardChosen(card, state, day);
                HextechSynergy.CheckNewCombosAndTier4(state);
                state.Save();
                HextechAudio.Play(HextechSfx.CardSelect);

                List<SynergyInfo> afterSynergies = HextechSynergy.GetActiveSynergies(state);
                foreach (SynergyInfo syn in afterSynergies)
                {
                    bool existed = beforeSynergies.Exists(delegate(SynergyInfo b) { return b.Id == syn.Id; });
                    if (!existed)
                    {
                        HextechAudio.Play(HextechSfx.SynergyActivate);
                        if (HextechUI.Instance != null)
                            HextechUI.Instance.ShowToast($"羁绊激活 · {syn.Name}", syn.Description, new Color(1f, 0.78f, 0.25f));
                    }
                }

                if (HextechUI.Instance != null)
                {
                    HextechUI.Instance.CloseOffer();
                    HextechUI.Instance.RefreshPanel();
                }
                if (triggerExtraOffer)
                {
                    OpenNewOffer(state, day);
                    QueueOffer(0.35f);
                }
            }
            catch (Exception ex) { HextechLog.Error("Card selection failed safely.", ex); }
        }

        public void OnRefreshCard(string id)
        {
            try
            {
                HextechState state = EnsureState();
                if (state == null || !state.OfferOpen) return;
                int index = state.OfferIds.IndexOf(id);
                if (index < 0) return;
                int free = index < state.OfferFreeRefreshes.Count ? state.OfferFreeRefreshes[index] : 0;
                bool paid = false;
                HextechCard current = AugmentCatalog.Get(id);
                if (current == null) return;
                HashSet<string> excluded = new HashSet<string>(state.SelectedIds);
                excluded.Add(id);
                for (int i = 0; i < state.OfferIds.Count; i++) if (i != index) excluded.Add(state.OfferIds[i]);
                List<HextechCard> candidates = GetAvailable(current.Quality, excluded);
                if (candidates.Count == 0) return;

                if (free > 0) state.OfferFreeRefreshes[index] = free - 1;
                else if (HextechItems.ConsumeOwnedItem(HextechItems.RerollCoin))
                {
                    if (HextechUI.Instance != null)
                        HextechUI.Instance.ShowToast(HextechLoc.T("海克斯刷新币", "Hextech Reroll Coin"),
                            HextechLoc.T("自动消耗 1 枚刷新币，本次刷新免费！", "Consumed 1 Reroll Coin for a free reroll!"),
                            new Color(0.78f, 0.67f, 0.43f));
                }
                else
                {
                    int today = CurrentDay();
                    if (state.RefreshLockedUntilDay >= today)
                    {
                        if (HextechUI.Instance != null)
                            HextechUI.Instance.ShowToast(HextechLoc.T("租约禁用刷新", "Reroll Locked"),
                                HextechLoc.T($"浮动租约生效中，第 {state.RefreshLockedUntilDay + 1} 天解锁刷新。", $"Lease active. Unlocks on Day {state.RefreshLockedUntilDay + 1}."),
                                new Color(0.95f, 0.45f, 0.35f));
                        return;
                    }
                    PlayerStore store = PlayerStore.Instance;
                    int cost = Mathf.Clamp(state.RefreshBaseCost, 50, 1000000);
                    if (HextechSynergy.IsTier4Active(state, "syn_gambler")) cost = Math.Max(25, cost / 2);
                    // 负余额禁止赊账付费刷新！
                    if (store == null || store.playerCash < cost)
                    {
                        if (HextechUI.Instance != null)
                            HextechUI.Instance.ShowToast(HextechLoc.T("净现金不足", "Need Positive Cash"),
                                HextechLoc.T($"需要 {cost}¢ 净现金（不可透支赊账刷新）。", $"Need {cost}¢ cash (no overdraft reroll)."),
                                new Color(0.95f, 0.35f, 0.35f));
                        return;
                    }
                    float waiveChance = 0f;
                    if (Has("prismatic_prism_ticket")) waiveChance += HextechBalanceConfig.Current.PrismTicketFreeRefreshChance;
                    if (HextechSynergy.IsActive(state, "syn_gambler")) waiveChance += 0.10f;
                    bool waived = waiveChance > 0f && UnityEngine.Random.value < waiveChance;
                    if (!waived) store.playerCash -= cost;
                    else
                    {
                        state.RecordStat("prismatic_prism_ticket", cost);
                        if (HextechUI.Instance != null)
                            HextechUI.Instance.ShowToast(HextechLoc.T("刷新免单！", "Free Reroll!"),
                                HextechLoc.T($"本次刷新免单，省下 {cost}¢", $"Saved {cost}¢ on reroll"),
                                new Color(0.82f, 0.45f, 1f));
                    }
                    paid = !waived;
                    if (paid) state.PaidRefreshThisOffer = true;
                }

                HextechCard replacement = candidates[UnityEngine.Random.Range(0, candidates.Count)];
                state.OfferIds[index] = replacement.Id;
                state.Save();
                HextechAudio.Play(HextechSfx.CardRefresh);
                if (HextechUI.Instance != null) HextechUI.Instance.ShowOffer(GetCurrentOffer(state));
            }
            catch (Exception ex) { HextechLog.Error("Single-card refresh failed safely.", ex); }
        }

        public string GetRefreshLabel(string id)
        {
            try
            {
                HextechState state = HextechState.Current;
                if (state == null) return "刷新";
                int index = state.OfferIds.IndexOf(id);
                if (index < 0) return "刷新";
                int free = index < state.OfferFreeRefreshes.Count ? state.OfferFreeRefreshes[index] : 0;
                if (free > 0) return "刷新（免费 ×" + free + "）";
                int cost = Mathf.Clamp(state.RefreshBaseCost, 50, 1000000);
                bool canPay = PlayerStore.Instance != null && PlayerStore.Instance.playerCash >= cost;
                return Has("prismatic_prism_ticket")
                    ? "刷新（" + cost + " 点 / 45% 免单）" : "刷新（" + cost + " 点" + (canPay ? "" : " · 余额不足") + "）";
            }
            catch (Exception ex) { HextechLog.Error("Refresh label failed.", ex); return "刷新"; }
        }

        private HextechState EnsureState()
        {
            if (!PlayerStore.HasInstance) return null;
            if (HextechState.Current == null) HextechState.Load(PlayerStore.Instance, false);
            return HextechState.Current;
        }

        private bool CanOffer(int day, HextechState state)
        {
            if (state == null || day < 1 || state.LastProcessedDay == day) return false;
            if (!Settings.AllowInfiniteAugments.Value && state.SelectedIds.Count >= Settings.MaxAugments.Value + (state.ShopRankTier >= 2 ? 1 : 0)) return false;
            return day >= Mathf.Max(1, state.NextOfferDay);
        }

        private void OpenNewOffer(HextechState state, int day)
        {
            if (state.PaidRefreshThisOffer)
                state.RefreshBaseCost = Mathf.Min(1000000, state.RefreshBaseCost + 10);
            state.PaidRefreshThisOffer = false;
            List<HextechCard> offer = BuildOffer(state, day);
            if (offer.Count == 0) return;
            state.OfferIds.Clear();
            state.OfferFreeRefreshes.Clear();
            int freebies = state.FirstOfferPending ? 1 : 0;
            if (state.Has("prismatic_prism_ticket")) freebies++;
            for (int i = 0; i < offer.Count; i++)
            {
                state.OfferIds.Add(offer[i].Id);
                state.OfferFreeRefreshes.Add(freebies);
            }
            state.OfferOpen = true;
            state.LastProcessedDay = day;
            state.Save();
        }

        private List<HextechCard> BuildOffer(HextechState state, int day)
        {
            List<HextechCard> eligible = GetAvailable(null, new HashSet<string>(state.SelectedIds));
            eligible.RemoveAll(delegate(HextechCard card) { return HextechBalanceConfig.Current.IsDisabled(card.Id); });
            if (StartingPerk.IsAlert())
                eligible.RemoveAll(delegate(HextechCard card) { return card.Id == "silver_cyber_grid"; });
            if (eligible.Count == 0) return new List<HextechCard>();

            HextechQuality quality = RollQuality(day, eligible);
            List<HextechCard> pool = eligible.Where(delegate(HextechCard c) { return c.Quality == quality; }).ToList();
            // Keep the three-card offer monochromatic. If a tier has fewer than three cards,
            // choose the next tier with enough remaining entries before drawing.
            if (pool.Count < Math.Min(3, eligible.Count))
            {
                foreach (HextechQuality fallback in new[] { HextechQuality.Silver, HextechQuality.Gold, HextechQuality.Prismatic })
                {
                    List<HextechCard> candidate = eligible.Where(delegate(HextechCard c) { return c.Quality == fallback; }).ToList();
                    if (candidate.Count >= Math.Min(3, eligible.Count)) { pool = candidate; break; }
                }
            }
            if (pool.Count == 0) pool = eligible;
            Shuffle(pool);
            return pool.Take(Math.Min(3, pool.Count)).ToList();
        }

        private HextechQuality RollQuality(int day, List<HextechCard> eligible)
        {
            HextechState state = HextechState.Current;
            // [奇遇] 棱彩狂潮：第 1 次与第 3 次海克斯必出棱彩！
            if (state != null && state.PortalId == "portal_prismatic_party" &&
                (state.OffersCompletedCount == 0 || state.OffersCompletedCount == 2) &&
                eligible.Any(delegate(HextechCard c) { return c.Quality == HextechQuality.Prismatic; }))
            {
                return HextechQuality.Prismatic;
            }

            int progress = Mathf.Max(0, day - 1);
            int silver = (state != null && state.PortalId == "portal_golden_age") ? 0 : Mathf.Clamp(70 - progress * 2, 20, 70);
            int prismatic = Mathf.Clamp(5 + progress, 5, 45);
            int gold = Math.Max(0, 100 - silver - prismatic);
            int roll = UnityEngine.Random.Range(0, 100);
            HextechQuality selected = roll < silver ? HextechQuality.Silver :
                roll < silver + gold ? HextechQuality.Gold : HextechQuality.Prismatic;
            if (eligible.Any(delegate(HextechCard c) { return c.Quality == selected; })) return selected;
            List<HextechQuality> available = eligible.Select(delegate(HextechCard c) { return c.Quality; }).Distinct().ToList();
            return available[UnityEngine.Random.Range(0, available.Count)];
        }

        private void TryOpenQueuedPortal()
        {
            if (!portalQueued || portalShown || Time.unscaledTime < offerReadyAt || HextechUI.Instance == null) return;
            HextechState state = EnsureState();
            if (state == null || state.PortalChosen) { portalQueued = false; return; }
            StartOfDayUIManager morning = StartOfDayUIManager.Instance;
            if (morning != null && morning.UIPanel != null && morning.UIPanel.activeInHierarchy) return;
            portalQueued = false;
            portalShown = true;
            HextechUI.Instance.ShowPortalOffer(PortalCatalog.RollThree());
            HextechAudio.Play(HextechSfx.OfferOpen);
        }

        private void TryOpenQueuedStoryEvent()
        {
            if (!storyEventQueued || pendingStoryEvent == null || Time.unscaledTime < offerReadyAt || HextechUI.Instance == null) return;
            StartOfDayUIManager morning = StartOfDayUIManager.Instance;
            if (morning != null && morning.UIPanel != null && morning.UIPanel.activeInHierarchy) return;
            storyEventQueued = false;
            HextechUI.Instance.ShowStoryEvent(pendingStoryEvent);
            HextechAudio.Play(HextechSfx.OfferOpen);
        }

        public void OnSelectStoryEventOption(HextechStoryEvent evt, HextechEventOption opt)
        {
            try
            {
                HextechState state = EnsureState();
                if (state == null || !PlayerStore.HasInstance || opt == null) return;
                if (!HextechEvents.IsOptionUnlocked(opt, state)) return;
                pendingStoryEvent = null;
                if (HextechUI.Instance != null) HextechUI.Instance.CloseOffer();
                if (opt.OnSelect != null) opt.OnSelect(state, PlayerStore.Instance, CurrentDay());
                state.Save();
            }
            catch (Exception ex) { HextechLog.Error("OnSelectStoryEventOption failed.", ex); }
        }

        public void OnChoosePortal(string portalId)
        {
            try
            {
                HextechState state = EnsureState();
                if (state == null) return;
                HextechPortal portal = PortalCatalog.Get(portalId);
                state.PortalId = portal.Id;
                state.PortalChosen = true;
                portalQueued = false;
                portalShown = false;
                state.Save();
                HextechAudio.Play(HextechSfx.CardSelect);
                if (HextechUI.Instance != null)
                {
                    HextechUI.Instance.CloseOffer();
                    HextechUI.Instance.ShowToast(HextechLoc.T("空间站奇遇已生效", "Station Portal Active"),
                        portal.Name, portal.Accent);
                }
                int day = CurrentDay();
                if (!state.OfferOpen && CanOffer(day, state))
                {
                    OpenNewOffer(state, day);
                    QueueOffer(0.35f);
                }
            }
            catch (Exception ex) { HextechLog.Error("OnChoosePortal failed.", ex); }
        }

        public bool CanReforgeCard(string id)
        {
            if (string.IsNullOrEmpty(id)) return false;
            // 一次性即时兑现类海克斯不可重铸，防白嫖
            if (id == "prismatic_all_in" || id == "prismatic_mirror_cloner" || id == "gold_landlord_bane"
                || id == "prismatic_transmute_chaos" || id == "prismatic_devil_pawn") return false;
            HextechState state = HextechState.Current;
            if (state == null || !state.Has(id) || state.OfferOpen) return false;
            if (HextechItems.CountOwnedItem(HextechItems.ReforgeChip) > 0) return true;
            // 负余额禁止赊账重铸，需持有 300¢ 净现金
            return state.ReforgesLeft > 0 && PlayerStore.HasInstance && PlayerStore.Instance.playerCash >= 300;
        }

        public void SignFloatingLease(int contractType)
        {
            try
            {
                HextechState state = EnsureState();
                if (state == null || !PlayerStore.HasInstance || !state.Has("prismatic_floating_lease")) return;
                int day = CurrentDay();
                if (state.LeaseSignedDay >= 0 && day - state.LeaseSignedDay < 7)
                {
                    if (HextechUI.Instance != null)
                        HextechUI.Instance.ShowToast(HextechLoc.T("本周已签约", "Already Signed"),
                            HextechLoc.T("每 7 天最多签署一次浮动租约。", "Can sign 1 Floating Lease every 7 days."),
                            new Color(0.95f, 0.45f, 0.35f));
                    return;
                }
                PlayerStore store = PlayerStore.Instance;
                if (contractType == 1)
                {
                    state.LeaseContractType = 1;
                    state.LeaseSignedDay = day;
                    if (HextechUI.Instance != null)
                        HextechUI.Instance.ShowToast(HextechLoc.T("浮动租约 · 锁租协议", "Floating Lease: Freeze"),
                            HextechLoc.T("下次涨租已锁定为 0%！", "Next rent hike locked at 0%!"),
                            new Color(0.32f, 0.88f, 0.72f));
                }
                else if (contractType == 2)
                {
                    state.LeaseContractType = 2;
                    state.LeaseSignedDay = day;
                    state.RefreshLockedUntilDay = day + 3;
                    if (HextechUI.Instance != null)
                        HextechUI.Instance.ShowToast(HextechLoc.T("浮动租约 · 减租 20%", "Floating Lease: -20% Rent"),
                            HextechLoc.T("下次租金减免 20%（代价：3 天内禁用付费刷新）", "-20% next rent (Cost: no paid rerolls for 3 days)"),
                            new Color(0.95f, 0.78f, 0.35f));
                }
                else if (contractType == 3)
                {
                    if (store.playerCash < 60)
                    {
                        if (HextechUI.Instance != null)
                            HextechUI.Instance.ShowToast(HextechLoc.T("手续费不足", "Need 60¢ Fee"),
                                HextechLoc.T("延期 2 天交租需要 60¢ 固定手续费。", "Delaying rent by 2 days costs a flat 60¢ fee."),
                                new Color(0.95f, 0.35f, 0.35f));
                        return;
                    }
                    store.playerCash -= 60;
                    int cushion = Mathf.Clamp(store.rentValue / 2, 100, 1500);
                    store.playerCash += cushion;
                    state.LeaseBridgeAmount += cushion;
                    state.LeaseContractType = 3;
                    state.LeaseExpireDay = day + 2;
                    state.LeaseSignedDay = day;
                    state.RecordStat("prismatic_floating_lease", -60);
                    if (HextechUI.Instance != null)
                        HextechUI.Instance.ShowToast(HextechLoc.T("浮动租约 · 应急垫付 2 天", "Floating Lease: 2d Bridge"),
                            HextechLoc.T($"支付 60¢ 手续费，房东先行垫付 {cushion}¢ 周转（2 天后无息归还）！",
                                $"Paid 60¢ fee. Received {cushion}¢ rent bridge (repaid in 2 days)!"),
                            new Color(0.28f, 0.82f, 0.96f));
                }
                HextechAudio.Play(HextechSfx.CardSelect);
                state.Save(store);
            }
            catch (Exception ex) { HextechLog.Error("SignFloatingLease failed.", ex); }
        }

        public void RedeemLedgerInsight()
        {
            try
            {
                HextechState state = EnsureState();
                if (state == null || !PlayerStore.HasInstance || state.LedgerInsightPoints <= 0) return;
                state.LedgerInsightPoints--;
                PlayerStore.Instance.playerCash += 100;
                state.RecordStat("gold_spread_ledger", 100);
                HextechAudio.Play(HextechSfx.PandoraGain);
                if (HextechUI.Instance != null)
                    HextechUI.Instance.ShowToast(HextechLoc.T("差价账簿兑现", "Spread Ledger Redeemed"),
                        HextechLoc.T($"消耗 1 点识破点，获得 +100¢（剩余 {state.LedgerInsightPoints}/3）", $"Spent 1 Insight for +100¢ ({state.LedgerInsightPoints}/3 left)"),
                        new Color(0.95f, 0.80f, 0.35f));
                state.Save();
            }
            catch (Exception ex) { HextechLog.Error("RedeemLedgerInsight failed.", ex); }
        }

        public void OnReforgeCard(string id)
        {
            try
            {
                HextechState state = EnsureState();
                HextechCard oldCard = AugmentCatalog.Get(id);
                if (state == null || oldCard == null || !CanReforgeCard(id)) return;

                // 先检查候选池非空，再扣费，绝不白扣重铸芯片！
                HashSet<string> excluded = new HashSet<string>(state.SelectedIds);
                List<HextechCard> pool = GetAvailable(oldCard.Quality, excluded);
                pool.RemoveAll(delegate(HextechCard c) { return HextechBalanceConfig.Current.IsDisabled(c.Id); });
                if (pool.Count == 0) pool = GetAvailable(null, excluded);
                if (pool.Count == 0)
                {
                    if (HextechUI.Instance != null)
                        HextechUI.Instance.ShowToast(HextechLoc.T("暂无可替换符文", "No Augments Left"),
                            HextechLoc.T("当前卡池已全部抽完，未扣除重铸芯片或费用。", "Augment pool exhausted; no chip or cash spent."),
                            new Color(0.95f, 0.45f, 0.35f));
                    return;
                }

                bool usedChip = HextechItems.ConsumeOwnedItem(HextechItems.ReforgeChip);
                if (!usedChip)
                {
                    if (state.ReforgesLeft <= 0 || !PlayerStore.HasInstance || PlayerStore.Instance.playerCash < 300) return;
                    PlayerStore.Instance.playerCash -= 300;
                    state.ReforgesLeft--;
                }

                Shuffle(pool);
                List<HextechCard> pick = pool.Take(Math.Min(3, pool.Count)).ToList();

                pendingReforgeTargetId = id;
                state.PendingReforgeTargetId = id;
                state.PendingReforgePaidType = usedChip ? "chip" : "cash";
                state.OfferIds.Clear();
                state.OfferFreeRefreshes.Clear();
                for (int i = 0; i < pick.Count; i++)
                {
                    state.OfferIds.Add(pick[i].Id);
                    state.OfferFreeRefreshes.Add(0);
                }
                state.OfferOpen = true;
                state.Save();
                HextechAudio.Play(HextechSfx.CardRefresh);
                if (HextechUI.Instance != null) HextechUI.Instance.ShowOffer(pick);
            }
            catch (Exception ex) { HextechLog.Error("OnReforgeCard failed.", ex); }
        }

        public void CancelReforgeAndRefund()
        {
            try
            {
                HextechState state = EnsureState();
                if (state == null) return;
                string paidType = state.PendingReforgePaidType;
                state.PendingReforgeTargetId = string.Empty;
                state.PendingReforgePaidType = string.Empty;
                pendingReforgeTargetId = null;
                state.OfferOpen = false;
                state.OfferIds.Clear();
                state.OfferFreeRefreshes.Clear();

                if (paidType == "chip")
                {
                    HextechItems.SpawnToShop(HextechItems.ReforgeChip);
                }
                else if (paidType == "cash" && PlayerStore.HasInstance)
                {
                    PlayerStore.Instance.playerCash += 300;
                    state.ReforgesLeft++;
                }

                state.Save();
                if (HextechUI.Instance != null)
                {
                    HextechUI.Instance.CloseOffer();
                    HextechUI.Instance.ShowToast(HextechLoc.T("已取消重铸", "Reforge Cancelled"),
                        HextechLoc.T("原海克斯已保留，消耗的芯片/现金已原路退还。", "Original augment kept; chip/cash refunded."),
                        new Color(0.28f, 0.85f, 0.92f));
                    HextechUI.Instance.RefreshPanel();
                }
            }
            catch (Exception ex) { HextechLog.Error("CancelReforgeAndRefund failed.", ex); }
        }

        public void UsePardonPass()
        {
            try
            {
                if (!PlayerStore.HasInstance || !HextechItems.ConsumeOwnedItem(HextechItems.PardonPass)) return;
                SecData sec = PlayerStore.Instance.secData;
                if (sec != null && sec.crimeAmount != null)
                {
                    for (int i = 0; i < sec.crimeAmount.Count; i++)
                        sec.crimeAmount[i] = Mathf.Max(0, sec.crimeAmount[i] / 2);
                }
                HextechAudio.Play(HextechSfx.CardSelect);
                if (HextechUI.Instance != null)
                {
                    HextechUI.Instance.ShowToast(HextechLoc.T("黑市豁免令生效", "Pardon Pass Used"),
                        HextechLoc.T("已抹除 50% 当前犯罪证据！", "Erased 50% of current crime evidence!"),
                        new Color(0.92f, 0.78f, 0.45f));
                    HextechUI.Instance.RefreshPanel();
                }
            }
            catch (Exception ex) { HextechLog.Error("UsePardonPass failed.", ex); }
        }

        public void UseStatAnvil()
        {
            try
            {
                HextechState state = EnsureState();
                if (state == null) return;
                if (state.AnvilStacks >= 10)
                {
                    if (HextechUI.Instance != null)
                        HextechUI.Instance.ShowToast(HextechLoc.T("属性锻造已达上限 (10/10)", "Stat Anvil Maxed (10/10)"),
                            HextechLoc.T("本局锻造属性已满 10 层，多余锻造器可直接出售换取信用点。", "Max 10 stacks reached this run; extra Anvils can be sold for credits."),
                            new Color(0.92f, 0.78f, 0.45f));
                    return;
                }
                if (!HextechItems.ConsumeOwnedItem(HextechItems.StatAnvil)) return;
                state.AnvilStacks++;
                int roll = UnityEngine.Random.Range(0, 4);
                string msg;
                if (roll == 0) { state.AnvilSaleBonus += 0.03f; msg = HextechLoc.T("永久货架成交率 +3%", "Permanent Vending Sale +3%"); }
                else if (roll == 1) { state.AnvilBargainBonus += 2; msg = HextechLoc.T("永久砍价成功率 +2%", "Permanent Bargain +2%"); }
                else if (roll == 2) { state.AnvilPowerReduction += 0.03f; msg = HextechLoc.T("永久电费减免 +3%", "Permanent Power Discount +3%"); }
                else { state.AnvilScavLuckBonus += 2; msg = HextechLoc.T("永久拾荒运势 +2%", "Permanent Scav Luck +2%"); }
                state.Save();
                HextechAudio.Play(HextechSfx.SynergyActivate);
                if (HextechUI.Instance != null)
                {
                    HextechUI.Instance.ShowToast(HextechLoc.T($"锻造成功 ({state.AnvilStacks}/10)", $"Anvil Forged ({state.AnvilStacks}/10)"),
                        msg, new Color(0.77f, 0.48f, 0.98f));
                    HextechUI.Instance.RefreshPanel();
                }
            }
            catch (Exception ex) { HextechLog.Error("UseStatAnvil failed.", ex); }
        }

        public void UsePrismCube()
        {
            try
            {
                if (!PlayerStore.HasInstance || !HextechItems.ConsumeOwnedItem(HextechItems.PrismCube)) return;
                HextechAudio.Play(HextechSfx.PandoraJackpot);
                if (UnityEngine.Random.value < 0.55f)
                {
                    GameItem relic = HextechItems.SpawnRandomRelicToShop();
                    string rName = relic != null ? relic.GetDisplayName(true) : "Relic";
                    if (HextechUI.Instance != null)
                        HextechUI.Instance.ShowToast(HextechLoc.T("棱彩盲盒开启！", "Prismatic Cube Opened!"),
                            HextechLoc.T($"开出稀世藏品：{rName}！", $"Found Rare Relic: {rName}!"),
                            new Color(0.77f, 0.48f, 0.98f));
                }
                else
                {
                    int cash = UnityEngine.Random.Range(350, 751);
                    PlayerStore.Instance.playerCash += cash;
                    if (HextechUI.Instance != null)
                        HextechUI.Instance.ShowToast(HextechLoc.T("棱彩盲盒开启！", "Prismatic Cube Opened!"),
                            HextechLoc.T($"爆出巨额信用点 +{cash}¢！", $"Jackpot Cash +{cash}¢!"),
                            new Color(0.92f, 0.78f, 0.45f));
                }
                if (HextechUI.Instance != null) HextechUI.Instance.RefreshPanel();
            }
            catch (Exception ex) { HextechLog.Error("UsePrismCube failed.", ex); }
        }

        private static List<HextechCard> GetAvailable(HextechQuality? quality, HashSet<string> excluded)
        {
            List<HextechCard> list = new List<HextechCard>();
            foreach (HextechCard card in AugmentCatalog.All)
            {
                if (excluded.Contains(card.Id)) continue;
                if (quality.HasValue && card.Quality != quality.Value) continue;
                if (card.Id == "silver_scavenger_1" && excluded.Contains("gold_scavenger_2")) continue;
                if (card.Id == "silver_scavenger_1" && excluded.Contains("prismatic_scavenger_3")) continue;
                if (card.Id == "gold_scavenger_2" && excluded.Contains("prismatic_scavenger_3")) continue;
                list.Add(card);
            }
            return list;
        }

        private List<HextechCard> GetCurrentOffer(HextechState state)
        {
            List<HextechCard> result = new List<HextechCard>();
            foreach (string id in state.OfferIds)
            {
                HextechCard card = AugmentCatalog.Get(id);
                if (card != null) result.Add(card);
            }
            return result;
        }

        private static int FindScavengerReplacement(HextechState state, string id)
        {
            string[] chain = { "silver_scavenger_1", "gold_scavenger_2", "prismatic_scavenger_3" };
            int target = Array.IndexOf(chain, id);
            if (target < 0) return -1;
            for (int i = 0; i < target; i++)
            {
                int existing = state.SelectedIds.IndexOf(chain[i]);
                if (existing >= 0) return existing;
            }
            return -1;
        }

        private static void Shuffle<T>(IList<T> values)
        {
            for (int i = values.Count - 1; i > 0; i--)
            {
                int j = UnityEngine.Random.Range(0, i + 1);
                T item = values[i]; values[i] = values[j]; values[j] = item;
            }
        }

        private void QueueOffer(float delay)
        {
            offerQueued = true;
            offerReadyAt = Time.unscaledTime + Mathf.Max(0f, delay);
        }

        private void TryOpenQueuedOffer()
        {
            if (!offerQueued || Time.unscaledTime < offerReadyAt || HextechUI.Instance == null) return;
            StartOfDayUIManager morning = StartOfDayUIManager.Instance;
            if (morning != null && morning.UIPanel != null && morning.UIPanel.activeInHierarchy) return;
            HextechState state = EnsureState();
            if (state == null || !state.OfferOpen || state.OfferIds.Count == 0) { offerQueued = false; return; }
            List<HextechCard> cards = GetCurrentOffer(state);
            if (cards.Count == 0) { offerQueued = false; return; }
            HextechUI.Instance.ShowOffer(cards);
            HextechAudio.Play(HextechSfx.OfferOpen);
            offerQueued = false;
        }

        private static int CurrentDay()
        {
            return StoreStation.Instance == null ? 0 : Mathf.Max(0, StoreStation.Instance.dayCounter);
        }

        private string GetStatus()
        {
            HextechState state = HextechState.Current;
            if (state == null) return "海克斯增幅 · 等待载入店铺";
            return "已选 " + state.SelectedIds.Count + " 个增幅 · 今日拾荒运势 +" + state.ScavengerLuck + "% · 豪赌保护剩余 " + state.AllInDaysRemaining + " 天";
        }

        private string GetPandoraStatus()
        {
            HextechState state = HextechState.Current;
            if (state == null) return "等待载入店铺。";
            string held = string.IsNullOrEmpty(state.PandoraItemJson) ? "保管槽当前为空。" : "已托管一件物品。";
            return held + "\n\n" + (string.IsNullOrEmpty(state.PandoraLog) ? "每天打烊后突变，次日可取回。" : state.PandoraLog);
        }

    }
}
