using System;
using System.Collections.Generic;
using System.Text;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace DeepSpaceHextech
{
    /// <summary>Owns only the Hextech overlay; gameplay and item custody remain with the plugin.</summary>
    public sealed class HextechUI : MonoBehaviour
    {
        public static HextechUI Instance;

        // Optional data/action bindings let the overlay show game state without owning it.
        public Func<IList<HextechCard>> SelectedCardsProvider;
        public Func<string> StatusProvider;
        public Func<bool> PandoraUnlockedProvider;
        public Func<string> PandoraStatusProvider;
        public Func<IList<GameItem>> PandoraItemsProvider;
        public Action PandoraDepositRequested;
        public Action<GameItem> PandoraDepositItemRequested;
        public Action PandoraWithdrawRequested;

        private DeepSpaceHextechPlugin owner;
        private Canvas canvas;
        private CanvasScaler scaler;
        private RectTransform canvasRect;
        private RectTransform mainPanel;
        private RectTransform offerPanel;
        private RectTransform whatsNewPanel;
        private RectTransform backdrop;
        private RectTransform body;
        private RectTransform floatingButton;
        private Text statusText;
        private Font font;
        private bool ownsFont;
        private EventSystem fallbackEvents;
        private Image floatingNotifyDot;
        private RectTransform miniHudRoot;
        private Text miniHudTitle;
        private Text miniHudBody;
        private Image miniHudDot;
        private float offerAnimStart = -10f;
        private readonly List<ToastItem> activeToasts = new List<ToastItem>();
        private readonly List<HextechCard> offer = new List<HextechCard>();
        private readonly List<Text> refreshLabels = new List<Text>();
        private readonly List<Button> tabButtons = new List<Button>();
        private readonly List<Button> offerButtons = new List<Button>();
        private int currentTab;
        private bool dispatching;
        private float nextRefresh;
        private float lastWarning = -10f;
        private string panelFingerprint;
        private float appearanceScale = 1f;
        private bool floatingVisible = true;
        private string appearanceFingerprint;

        private sealed class ToastItem
        {
            public RectTransform Rect;
            public CanvasGroup Group;
            public float CreatedAt;
            public float Duration;
        }

        // LOL 海克斯科技经典蓝金配色
        private static readonly Color Background = new Color(0.038f, 0.075f, 0.145f, 0.96f);
        private static readonly Color Surface = new Color(0.065f, 0.115f, 0.195f, 0.96f);
        private static readonly Color PanelHeader = new Color(0.048f, 0.088f, 0.165f, 0.98f);
        private static readonly Color Ink = new Color(0.94f, 0.90f, 0.82f);        // LOL 经典羊皮纸象牙白 #F0E6D2
        private static readonly Color Muted = new Color(0.63f, 0.61f, 0.55f);      // LOL 暖灰 #A09B8C
        private static readonly Color Cyan = new Color(0.78f, 0.67f, 0.43f);       // LOL 主鎏金 #C8AA6E
        private static readonly Color Amber = new Color(0.92f, 0.78f, 0.45f);      // 亮鎏金
        private static readonly Color Purple = new Color(0.77f, 0.48f, 0.98f);     // 棱彩紫金
        private static readonly Color MetalDark = new Color(0.028f, 0.052f, 0.100f, 0.96f);
        private static readonly Color HexBlue = new Color(0.18f, 0.74f, 0.86f);    // 海克斯能量青

        public void Initialize(DeepSpaceHextechPlugin pluginOwner)
        {
            Guard(delegate
            {
                if (pluginOwner == null) throw new ArgumentNullException("pluginOwner");
                if (canvas != null) return;
                owner = pluginOwner;
                Instance = this;
                font = Font.CreateDynamicFontFromOSFont(
                    new[] { "Microsoft YaHei", "Microsoft YaHei UI", "SimHei", "Arial" }, 20);
                ownsFont = font != null;
                if (font == null) font = Resources.GetBuiltinResource<Font>("Arial.ttf");

                GameObject root = new GameObject("DeepSpaceHextech.Canvas", typeof(RectTransform),
                    typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
                root.transform.SetParent(transform, false);
                canvas = root.GetComponent<Canvas>();
                canvas.renderMode = RenderMode.ScreenSpaceOverlay;
                canvas.sortingOrder = 5000;
                canvasRect = root.GetComponent<RectTransform>();
                scaler = root.GetComponent<CanvasScaler>();
                scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
                scaler.referenceResolution = new Vector2(1440, 900);
                scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
                scaler.matchWidthOrHeight = 0.5f;

                // Reuse the game's input module. A fallback is created only when none exists.
                if (EventSystem.current == null && FindObjectOfType<EventSystem>() == null)
                {
                    GameObject events = new GameObject("DeepSpaceHextech.EventSystem",
                        typeof(EventSystem), typeof(StandaloneInputModule));
                    events.transform.SetParent(transform, false);
                    fallbackEvents = events.GetComponent<EventSystem>();
                }

                backdrop = MakeBox(canvasRect, "暗化遮罩", new Color(0.015f, 0.032f, 0.068f, 0.78f), true);
                Stretch(backdrop, 0, 0, 0, 0);
                backdrop.gameObject.SetActive(false);
                CreateFloatingButton();
                CreateMiniHud();
                CreateMainPanel();
                mainPanel.gameObject.SetActive(false);
                CreateOfferPanel();
                offerPanel.gameObject.SetActive(false);
                SyncAppearance();
            });
        }

        public void ShowToast(string title, string message, Color accent)
        {
            Guard(delegate
            {
                if (canvasRect == null) return;
                if (owner != null && owner.Settings != null && !owner.Settings.EnableToastNotifications.Value) return;
                while (activeToasts.Count >= 3)
                {
                    if (activeToasts[0].Rect != null) Destroy(activeToasts[0].Rect.gameObject);
                    activeToasts.RemoveAt(0);
                }
                RectTransform box = MakeBox(canvasRect, "播报条", Background, false);
                box.anchorMin = box.anchorMax = new Vector2(1f, 1f);
                box.pivot = new Vector2(1f, 1f);
                box.sizeDelta = new Vector2(360, 74);
                Border(box, accent);
                Place(MakeBox(box, "左侧彩条", accent, false), 3, 3, 6, 68);
                Label(box, title, 16, accent, 18, 8, 330, 24);
                Text bodyText = Label(box, message, 14, Ink, 18, 34, 330, 34);
                bodyText.resizeTextForBestFit = true;
                bodyText.resizeTextMinSize = 11;
                bodyText.resizeTextMaxSize = 14;
                CanvasGroup cg = box.gameObject.AddComponent<CanvasGroup>();
                cg.blocksRaycasts = false;
                cg.interactable = false;
                activeToasts.Add(new ToastItem { Rect = box, Group = cg, CreatedAt = Time.unscaledTime, Duration = 3.2f });
                LayoutToasts();
                HextechAudio.Play(HextechSfx.ToastPing);
            });
        }

        private void LayoutToasts()
        {
            for (int i = 0; i < activeToasts.Count; i++)
            {
                if (activeToasts[i].Rect != null)
                {
                    activeToasts[i].Rect.anchoredPosition = new Vector2(-22f, -22f - i * 84f);
                    activeToasts[i].Rect.SetAsLastSibling();
                }
            }
        }

        private void UpdateToasts()
        {
            bool changed = false;
            for (int i = activeToasts.Count - 1; i >= 0; i--)
            {
                ToastItem t = activeToasts[i];
                float age = Time.unscaledTime - t.CreatedAt;
                if (age >= t.Duration || t.Rect == null)
                {
                    if (t.Rect != null) Destroy(t.Rect.gameObject);
                    activeToasts.RemoveAt(i);
                    changed = true;
                }
                else if (t.Group != null)
                {
                    float remain = t.Duration - age;
                    t.Group.alpha = remain < 0.5f ? Mathf.Clamp01(remain / 0.5f) : Mathf.Clamp01(age / 0.15f);
                }
            }
            if (changed) LayoutToasts();
        }

        public void ShowPortalOffer(IList<HextechPortal> portals)
        {
            Guard(delegate
            {
                if (canvas == null || portals == null || portals.Count == 0) return;
                mainPanel.gameObject.SetActive(false);
                ClearChildren(offerPanel);
                refreshLabels.Clear();
                offerButtons.Clear();

                Color theme = Cyan;
                Text head = Label(offerPanel, HextechLoc.T("选择本局空间站奇遇", "SELECT STATION PORTAL"), 30, Ink, 0, 6, 1040, 42);
                head.alignment = TextAnchor.MiddleCenter;
                Place(MakeBox(offerPanel, "左金线", new Color(theme.r, theme.g, theme.b, 0.55f), false), 220, 56, 260, 1.5f);
                Place(MakeBox(offerPanel, "右金线", new Color(theme.r, theme.g, theme.b, 0.55f), false), 560, 56, 260, 1.5f);
                RectTransform star = MakeRect(offerPanel, "中心星芒");
                Place(star, 513, 50, 14, 14);
                Image starImg = star.gameObject.AddComponent<Image>();
                starImg.sprite = HextechPixelArt.Diamond;
                starImg.color = theme;
                starImg.raycastTarget = false;

                float cardWidth = 296;
                float cardHeight = 424;
                float gap = 36;
                float left = (1040 - portals.Count * cardWidth - (portals.Count - 1) * gap) / 2f;

                for (int i = 0; i < portals.Count; i++)
                {
                    HextechPortal portal = portals[i];
                    string pid = portal.Id;
                    Color acc = portal.Accent;

                    RectTransform frame = MakeRect(offerPanel, "奇遇_" + pid);
                    Place(frame, left + i * (cardWidth + gap), 88, cardWidth, cardHeight);
                    Image bgImg = frame.gameObject.AddComponent<Image>();
                    bgImg.sprite = HextechPixelArt.CardFrame;
                    bgImg.color = Color.white;
                    bgImg.raycastTarget = true;

                    Button btn = frame.gameObject.AddComponent<Button>();
                    ColorBlock cb = btn.colors;
                    cb.normalColor = Color.white;
                    cb.highlightedColor = new Color(1.16f, 1.16f, 1.22f, 1f);
                    cb.pressedColor = new Color(0.86f, 0.88f, 0.94f, 1f);
                    btn.colors = cb;
                    btn.onClick.AddListener(delegate { Dispatch(delegate { owner.OnChoosePortal(pid); }); });
                    offerButtons.Add(btn);

                    Border(frame, acc);
                    Place(MakeBox(frame, "顶条", acc, false), 0, 0, cardWidth, 3);

                    RectTransform hexFill = MakeRect(frame, "六边形底");
                    Place(hexFill, (cardWidth - 84) / 2f, 34, 84, 84);
                    Image hf = hexFill.gameObject.AddComponent<Image>();
                    hf.sprite = HextechPixelArt.HexEmblem;
                    hf.raycastTarget = false;
                    RectTransform hexRim = MakeRect(hexFill, "六边形环");
                    Stretch(hexRim, 0, 0, 0, 0);
                    Image hr = hexRim.gameObject.AddComponent<Image>();
                    hr.sprite = HextechPixelArt.HexOutline;
                    hr.color = acc;
                    hr.raycastTarget = false;

                    Text title = Label(frame, portal.Name, 23, Ink, 20, 136, cardWidth - 40, 34);
                    title.alignment = TextAnchor.MiddleCenter;

                    Place(MakeBox(frame, "左线", new Color(acc.r, acc.g, acc.b, 0.45f), false), 46, 178, 88, 1);
                    Place(MakeBox(frame, "右线", new Color(acc.r, acc.g, acc.b, 0.45f), false), 162, 178, 88, 1);

                    Text desc = Label(frame, portal.Description, 16, new Color(0.88f, 0.86f, 0.80f), 24, 198, cardWidth - 48, 118);
                    desc.alignment = TextAnchor.UpperCenter;
                    desc.resizeTextForBestFit = true;
                    desc.resizeTextMinSize = 13;
                    desc.resizeTextMaxSize = 16;

                    Text fl = Label(frame, portal.Flavor, 13, Muted, 22, 322, cardWidth - 44, 52);
                    fl.alignment = TextAnchor.UpperCenter;
                    fl.fontStyle = FontStyle.Italic;
                    fl.resizeTextForBestFit = true;
                    fl.resizeTextMinSize = 11;
                    fl.resizeTextMaxSize = 13;

                    Text foot = Label(frame, HextechLoc.T("全局奇遇 · 贯穿整局", "RUN PORTAL · ALL RUN"), 12, acc, 20, 384, cardWidth - 40, 22);
                    foot.alignment = TextAnchor.MiddleCenter;
                }

                Label(offerPanel, HextechLoc.T("点击任意空间站奇遇开启本局之旅", "Click a Portal to begin your run"), 13, Muted, 0, 540, 1040, 24).alignment = TextAnchor.MiddleCenter;
                offerAnimStart = Time.unscaledTime;
                if (backdrop != null) { backdrop.gameObject.SetActive(true); backdrop.SetAsLastSibling(); }
                offerPanel.gameObject.SetActive(true);
                offerPanel.SetAsLastSibling();
                if (whatsNewPanel != null && whatsNewPanel.gameObject.activeSelf) whatsNewPanel.SetAsLastSibling();
                floatingButton.SetAsLastSibling();
                FitPanels();
            });
        }

        public void ShowStoryEvent(HextechStoryEvent evt)
        {
            Guard(delegate
            {
                if (canvas == null || evt == null) return;
                mainPanel.gameObject.SetActive(false);
                ClearChildren(offerPanel);
                refreshLabels.Clear();
                offerButtons.Clear();

                HextechState st = HextechState.Current;
                RectTransform box = MakePixelBox(offerPanel, "奇遇弹窗", Color.white, true, HextechPixelArt.PanelFrame);
                Place(box, 180, 14, 680, 592);
                Border(box, Amber);
                Place(MakeBox(box, "顶条", Amber, false), 0, 0, 680, 3);

                Text head = Label(box, HextechLoc.T($"★ 空间站奇遇 · {evt.TitleZh}", $"★ STATION EVENT · {evt.TitleEn}"), 23, Amber, 20, 12, 640, 34);
                head.alignment = TextAnchor.MiddleCenter;

                // 顶部专属像素风事件插画框
                RectTransform artFrame = MakeBox(box, "事件插画框", MetalDark, false);
                Place(artFrame, 34, 52, 612, 198);
                Border(artFrame, Cyan);
                Sprite artSprite = HextechEvents.GetEventSprite(evt.TextureKey);
                if (artSprite != null)
                {
                    RectTransform imgRect = MakeRect(artFrame, "事件插画");
                    Stretch(imgRect, 3, 3, 3, 3);
                    Image img = imgRect.gameObject.AddComponent<Image>();
                    img.sprite = artSprite;
                    img.preserveAspect = false;
                    img.raycastTarget = false;
                }

                // 剧情文本
                Text bodyTxt = Label(box, HextechLoc.T(evt.BodyZh, evt.BodyEn), 15, Ink, 34, 260, 612, 68);
                bodyTxt.alignment = TextAnchor.UpperLeft;
                bodyTxt.resizeTextForBestFit = true;
                bodyTxt.resizeTextMinSize = 12;
                bodyTxt.resizeTextMaxSize = 15;

                // 抉择按钮（普通选项 + 海克斯专属金/紫光隐藏选项）
                for (int i = 0; i < evt.Options.Count && i < 3; i++)
                {
                    HextechEventOption opt = evt.Options[i];
                    bool isExclusive = !string.IsNullOrEmpty(opt.RequiredAugmentId);
                    bool unlocked = HextechEvents.IsOptionUnlocked(opt, st);
                    Color accent = !unlocked ? Muted : (isExclusive ? (opt.IsPrismaticStyle ? Purple : Amber) : Cyan);

                    RectTransform row = MakeBox(box, "选项_" + i, unlocked ? Surface : MetalDark, true);
                    Place(row, 34, 340 + i * 78, 612, 68);
                    Border(row, accent);

                    Button btn = row.gameObject.AddComponent<Button>();
                    ColorBlock cb = btn.colors;
                    cb.normalColor = Color.white;
                    cb.highlightedColor = new Color(1.16f, 1.16f, 1.22f, 1f);
                    cb.pressedColor = new Color(0.86f, 0.88f, 0.94f, 1f);
                    btn.colors = cb;
                    btn.interactable = unlocked;
                    btn.onClick.AddListener(delegate { Dispatch(delegate { owner.OnSelectStoryEventOption(evt, opt); }); });
                    offerButtons.Add(btn);

                    string lbl = HextechLoc.T(opt.LabelZh, opt.LabelEn);
                    string hint = HextechLoc.T(opt.HintZh, opt.HintEn);
                    if (isExclusive && !unlocked)
                    {
                        HextechCard reqCard = AugmentCatalog.Get(opt.RequiredAugmentId);
                        string reqName = reqCard == null ? opt.RequiredAugmentId : HextechLoc.CardName(reqCard);
                        lbl = HextechLoc.T($"🔒 [未解锁] 持有「{reqName}」可解锁专属隐藏选项", $"🔒 [Locked] Requires [{reqName}]");
                        hint = HextechLoc.T("专属海克斯将提供降维打击式的隐藏回报！", "Owning this augment unlocks a special high-reward choice!");
                    }

                    Label(row, lbl, 16, accent, 16, 8, 580, 26);
                    Text hTxt = Label(row, hint, 13, unlocked ? Ink : Muted, 16, 36, 580, 24);
                    hTxt.resizeTextForBestFit = true;
                    hTxt.resizeTextMinSize = 11;
                    hTxt.resizeTextMaxSize = 13;
                }

                offerAnimStart = Time.unscaledTime;
                if (backdrop != null) { backdrop.gameObject.SetActive(true); backdrop.SetAsLastSibling(); }
                offerPanel.gameObject.SetActive(true);
                offerPanel.SetAsLastSibling();
                floatingButton.SetAsLastSibling();
                FitPanels();
            });
        }

        public void ShowOffer(IList<HextechCard> cards)
        {
            Guard(delegate
            {
                if (canvas == null || cards == null) return;
                offer.Clear();
                for (int i = 0; i < cards.Count && i < 3; i++)
                    if (cards[i] != null) offer.Add(cards[i]);
                if (offer.Count == 0) { CloseOffer(); return; }
                mainPanel.gameObject.SetActive(false);
                RenderOffer();
                offerAnimStart = Time.unscaledTime;
                if (backdrop != null) { backdrop.gameObject.SetActive(true); backdrop.SetAsLastSibling(); }
                offerPanel.gameObject.SetActive(true);
                offerPanel.SetAsLastSibling();
                if (whatsNewPanel != null && whatsNewPanel.gameObject.activeSelf) whatsNewPanel.SetAsLastSibling();
                floatingButton.SetAsLastSibling();
            });
        }

        public void CloseOffer()
        {
            Guard(delegate
            {
                if (offerPanel != null) offerPanel.gameObject.SetActive(false);
                if (backdrop != null && (mainPanel == null || !mainPanel.gameObject.activeSelf)
                    && (whatsNewPanel == null || !whatsNewPanel.gameObject.activeSelf))
                    backdrop.gameObject.SetActive(false);
                offer.Clear();
                refreshLabels.Clear();
                offerButtons.Clear();
            });
        }

        public void TogglePanel()
        {
            Guard(delegate
            {
                if (mainPanel == null) return;
                // A pending choice stays visible until the owner resolves it.
                if (whatsNewPanel != null && whatsNewPanel.gameObject.activeSelf)
                {
                    whatsNewPanel.SetAsLastSibling();
                    return;
                }
                if (offerPanel != null && offerPanel.gameObject.activeSelf)
                {
                    offerPanel.SetAsLastSibling();
                    return;
                }
                bool visible = !mainPanel.gameObject.activeSelf;
                mainPanel.gameObject.SetActive(visible);
                if (backdrop != null)
                {
                    backdrop.gameObject.SetActive(visible);
                    if (visible) backdrop.SetAsLastSibling();
                }
                if (visible)
                {
                    panelFingerprint = null;
                    RefreshPanel();
                    mainPanel.SetAsLastSibling();
                    floatingButton.SetAsLastSibling();
                }
            });
        }

        public void RefreshPanel()
        {
            Guard(delegate
            {
                if (body == null || owner == null) return;
                string status = StatusProvider == null ? GetDefaultStatus() : StatusProvider();
                if (statusText != null) statusText.text = status ?? "";
                bool pandora = IsPandoraUnlocked();
                SetTabColors(pandora);
                string fingerprint = GetPanelFingerprint(pandora);
                if (fingerprint == panelFingerprint) return;
                panelFingerprint = fingerprint;
                ClearChildren(body);
                if (currentTab == 0) RenderSelected();
                else if (currentTab == 1) RenderWeeklyContractsAndReports();
                else if (currentTab == 2) RenderMarketAndForge();
                else if (currentTab == 3) RenderPandora(pandora);
                else if (currentTab == 4) RenderCodex();
                else RenderSettings();
            });
        }

        /// <summary>Call after appearance config changes. Position is normalized within the canvas.</summary>
        public void SetAppearance(float scale, bool showFloatingButton, Vector2 normalizedPosition)
        {
            Guard(delegate
            {
                appearanceScale = Mathf.Clamp(scale, 0.65f, 1.6f);
                floatingVisible = showFloatingButton;
                ApplyAppearance();
                if (floatingButton == null) return;
                Vector2 p = new Vector2(Mathf.Clamp01(normalizedPosition.x), Mathf.Clamp01(normalizedPosition.y));
                floatingButton.anchorMin = p;
                floatingButton.anchorMax = p;
                floatingButton.anchoredPosition = Vector2.zero;
                ClampFloatingButton();
            });
        }

        private void Update()
        {
            Guard(delegate
            {
                if (canvas == null) return;
                FitPanels();
                ClampFloatingButton();
                ClampMiniHud();
                UpdateToasts();
                if (floatingNotifyDot != null)
                {
                    HextechState st = HextechState.Current;
                    bool alert = st != null && (st.PandoraHasUnclaimedPrize || st.OfferOpen
                        || (st.PendingDeliveryIds != null && st.PendingDeliveryIds.Count > 0)
                        || HextechWeeklyContracts.CountUnclaimedRewards(st) > 0);
                    floatingNotifyDot.gameObject.SetActive(alert);
                    if (alert)
                    {
                        float pulse = 0.55f + 0.45f * Mathf.Sin(Time.unscaledTime * 5f);
                        floatingNotifyDot.color = new Color(Purple.r, Purple.g, Purple.b, pulse);
                    }
                }
                if (Time.unscaledTime < nextRefresh) return;
                nextRefresh = Time.unscaledTime + 0.35f;
                SyncAppearance();
                SyncFallbackEvents();
                RefreshMiniHud();
                if (mainPanel.gameObject.activeSelf) RefreshPanel();
                if (offerPanel.gameObject.activeSelf) RefreshOfferLabels();
            });
        }

        private void CreateFloatingButton()
        {
            RectTransform rect = MakeRect(canvasRect, "海克斯核心");
            floatingButton = rect;
            floatingButton.anchorMin = floatingButton.anchorMax = new Vector2(0.955f, 0.12f);
            floatingButton.sizeDelta = new Vector2(58, 58);
            Image image = rect.gameObject.AddComponent<Image>();
            image.sprite = HextechPixelArt.HaiBadge;
            image.color = Color.white;
            image.type = Image.Type.Simple;
            image.raycastTarget = true;
            Button button = rect.gameObject.AddComponent<Button>();
            ColorBlock cb = button.colors;
            cb.normalColor = Color.white;
            cb.highlightedColor = new Color(1.12f, 1.08f, 0.96f, 1f);
            cb.pressedColor = new Color(0.85f, 0.80f, 0.70f, 1f);
            button.colors = cb;
            button.onClick.AddListener(delegate { Guard(TogglePanel); });
            RectTransform dotRect = MakeRect(floatingButton, "提醒点");
            dotRect.anchorMin = dotRect.anchorMax = new Vector2(1f, 1f);
            dotRect.pivot = new Vector2(1f, 1f);
            dotRect.anchoredPosition = new Vector2(-2, -2);
            dotRect.sizeDelta = new Vector2(13, 13);
            floatingNotifyDot = dotRect.gameObject.AddComponent<Image>();
            floatingNotifyDot.sprite = HextechPixelArt.Diamond;
            floatingNotifyDot.color = Purple;
            floatingNotifyDot.raycastTarget = false;
            floatingNotifyDot.gameObject.SetActive(false);
            HextechFloatingDrag drag = button.gameObject.AddComponent<HextechFloatingDrag>();
            drag.Initialize(floatingButton, canvasRect, canvas);
            drag.PositionChanged = delegate(Vector2 position)
            {
                Guard(delegate
                {
                    if (owner == null) return;
                    owner.Settings.ButtonX.Set(position.x);
                    owner.Settings.ButtonY.Set(position.y);
                    appearanceFingerprint = null;
                    SyncAppearance();
                });
            };
        }

        private void CreateMainPanel()
        {
            mainPanel = MakePixelBox(canvasRect, "主面板", Color.white, true, HextechPixelArt.PanelFrame);
            Center(mainPanel, 940, 680);
            Border(mainPanel, Cyan);
            AddHextechHeader(mainPanel, HextechLoc.T("海克斯强化符文", "HEXTECH AUGMENTS"), Cyan, 940);
            Button close = MakeButton(mainPanel, "关闭", "×", delegate { mainPanel.gameObject.SetActive(false); if (backdrop != null) backdrop.gameObject.SetActive(false); }, Cyan);
            Place(close.GetComponent<RectTransform>(), 884, 18, 36, 36);
            string[] names = {
                HextechLoc.T("已选强化", "Active"),
                HextechLoc.T("租约财报", "Contracts"),
                HextechLoc.T("市场合成", "Market"),
                HextechLoc.T("潘多拉槽", "Pandora"),
                HextechLoc.T("符文图鉴", "Codex"),
                HextechLoc.T("设置", "Settings")
            };
            for (int i = 0; i < names.Length; i++)
            {
                int tab = i;
                Button button = MakeButton(mainPanel, names[i], names[i], delegate
                {
                    currentTab = tab;
                    panelFingerprint = null;
                    RefreshPanel();
                }, Cyan);
                Place(button.GetComponent<RectTransform>(), 28 + i * 148, 78, 142, 38);
                tabButtons.Add(button);
            }
            body = MakeRect(mainPanel, "内容");
            Stretch(body, 28, 132, 28, 56);
            statusText = Label(mainPanel, "", 13, Muted, 28, 0, 884, 36);
            RectTransform sr = statusText.GetComponent<RectTransform>();
            sr.anchorMin = sr.anchorMax = new Vector2(0, 0);
            sr.pivot = new Vector2(0, 0);
            sr.anchoredPosition = new Vector2(28, 16);
            statusText.alignment = TextAnchor.LowerLeft;
        }

        private void CreateOfferPanel()
        {
            // 纯正 LOL 海克斯布局：无外层大黑框，三张卡片直接悬浮在柔和暗化背景之上！
            offerPanel = MakeRect(canvasRect, "三选一");
            Center(offerPanel, 1040, 620);
        }

        private void RenderOffer()
        {
            ClearChildren(offerPanel);
            refreshLabels.Clear();
            offerButtons.Clear();
            Color theme = offer.Count > 0 ? QualityColor(offer[0]) : Cyan;

            // 顶部极简 LOL 鎏金标题（支持重铸/恶魔当票状态明示）
            HextechState stOffer = HextechState.Current;
            string headText = HextechLoc.T("选择一项强化符文", "SELECT AN AUGMENT");
            bool isReforging = stOffer != null && !string.IsNullOrEmpty(stOffer.PendingReforgeTargetId);
            if (isReforging)
            {
                HextechCard oldC = AugmentCatalog.Get(stOffer.PendingReforgeTargetId);
                string oldN = oldC == null ? stOffer.PendingReforgeTargetId : HextechLoc.CardName(oldC);
                headText = HextechLoc.T($"正在重铸「{oldN}」· 选择新符文替换", $"REFORGING [{oldN}] · PICK REPLACEMENT");
            }
            else if (stOffer != null && stOffer.ExtraOffersRemaining > 0)
            {
                headText = HextechLoc.T($"★ 恶魔当票额外选卡（剩余 {stOffer.ExtraOffersRemaining} 次）", $"★ DEVIL'S TICKET BONUS OFFER ({stOffer.ExtraOffersRemaining} LEFT)");
            }
            Text head = Label(offerPanel, headText, 27, Ink, 0, 6, 1040, 42);
            head.alignment = TextAnchor.MiddleCenter;
            Place(MakeBox(offerPanel, "左金线", new Color(theme.r, theme.g, theme.b, 0.55f), false), 220, 56, 260, 1.5f);
            Place(MakeBox(offerPanel, "右金线", new Color(theme.r, theme.g, theme.b, 0.55f), false), 560, 56, 260, 1.5f);
            RectTransform star = MakeRect(offerPanel, "中心星芒");
            Place(star, 513, 50, 14, 14);
            Image starImg = star.gameObject.AddComponent<Image>();
            starImg.sprite = HextechPixelArt.Diamond;
            starImg.color = theme;
            starImg.raycastTarget = false;

            float cardWidth = 296;
            float cardHeight = 424;
            float gap = 36;
            float left = (1040 - offer.Count * cardWidth - (offer.Count - 1) * gap) / 2f;

            for (int i = 0; i < offer.Count; i++)
            {
                HextechCard card = offer[i];
                string id = card.Id;
                Color quality = QualityColor(card);

                // 整张修长竖卡本身就是一个可点击按钮（点击即选中，完全还原 LOL 体验）
                RectTransform frame = MakeRect(offerPanel, "卡牌_" + id);
                Place(frame, left + i * (cardWidth + gap), 88, cardWidth, cardHeight);
                Image bgImg = frame.gameObject.AddComponent<Image>();
                bgImg.sprite = HextechPixelArt.CardFrame;
                bgImg.color = Color.white;
                bgImg.raycastTarget = true;

                Button cardBtn = frame.gameObject.AddComponent<Button>();
                ColorBlock cb = cardBtn.colors;
                cb.normalColor = Color.white;
                cb.highlightedColor = new Color(1.16f, 1.16f, 1.22f, 1f);
                cb.pressedColor = new Color(0.86f, 0.88f, 0.94f, 1f);
                cardBtn.colors = cb;
                Navigation nav = cardBtn.navigation;
                nav.mode = Navigation.Mode.None;
                cardBtn.navigation = nav;
                cardBtn.onClick.AddListener(delegate { Dispatch(delegate { owner.OnChooseCard(id); }); });
                offerButtons.Add(cardBtn);

                // 精致双层金属细边框（外层品质色 2px + 内缩 4px 暗金细线 1px）+ 顶部径向稀有度光晕
                RectTransform glowRect = MakeRect(frame, "顶部光晕");
                Place(glowRect, (cardWidth - 220) / 2f, -38, 220, 170);
                Image glowImg = glowRect.gameObject.AddComponent<Image>();
                glowImg.sprite = HextechPixelArt.RadialGlow;
                glowImg.color = new Color(quality.r, quality.g, quality.b, 0.18f);
                glowImg.raycastTarget = false;

                Border(frame, quality);
                RectTransform innerRim = MakeRect(frame, "内金框");
                Stretch(innerRim, 5, 5, 5, 5);
                Border(innerRim, new Color(Cyan.r, Cyan.g, Cyan.b, 0.32f));
                Place(MakeBox(frame, "顶部光条", quality, false), 0, 0, cardWidth, 3);

                // 顶部居中正六边形海克斯徽章（一半压出卡片上沿，优先展示精绘 16-bit 蓝金徽章！）
                bool hasArtEmblem = HextechPixelArt.HasCustomEmblem(card.Category);
                RectTransform hexFill = MakeRect(frame, "六边形底");
                Place(hexFill, (cardWidth - 94) / 2f, -26, 94, 94);
                if (hasArtEmblem)
                {
                    Image artImg = hexFill.gameObject.AddComponent<Image>();
                    artImg.sprite = HextechPixelArt.GetCategoryIcon(card.Category);
                    artImg.color = Color.white;
                    artImg.raycastTarget = false;
                }
                else
                {
                    Image hfImg = hexFill.gameObject.AddComponent<Image>();
                    hfImg.sprite = HextechPixelArt.HexEmblem;
                    hfImg.color = Color.white;
                    hfImg.raycastTarget = false;

                    RectTransform hexRim = MakeRect(hexFill, "六边形光环");
                    Stretch(hexRim, 0, 0, 0, 0);
                    Image hrImg = hexRim.gameObject.AddComponent<Image>();
                    hrImg.sprite = HextechPixelArt.HexOutline;
                    hrImg.color = quality;
                    hrImg.raycastTarget = false;

                    RectTransform iconRect = MakeRect(hexFill, "符文图标");
                    Place(iconRect, 24, 24, 46, 46);
                    Image iconImg = iconRect.gameObject.AddComponent<Image>();
                    iconImg.sprite = HextechPixelArt.GetCategoryIcon(card.Category);
                    iconImg.color = Color.Lerp(quality, Ink, 0.35f);
                    iconImg.raycastTarget = false;
                }

                // 居中大标题（象牙白，上移配合半压出六边形）
                Text title = Label(frame, HextechLoc.CardName(card), 22, Ink, 20, 82, cardWidth - 40, 34);
                title.alignment = TextAnchor.MiddleCenter;
                title.resizeTextForBestFit = true;
                title.resizeTextMinSize = 17;
                title.resizeTextMaxSize = 22;

                // 细金短分割线 + 居中菱形点
                Place(MakeBox(frame, "左细线", new Color(quality.r, quality.g, quality.b, 0.45f), false), 46, 126, 88, 1);
                Place(MakeBox(frame, "右细线", new Color(quality.r, quality.g, quality.b, 0.45f), false), 162, 126, 88, 1);
                RectTransform dot = MakeRect(frame, "菱点");
                Place(dot, (cardWidth - 8) / 2f, 122, 8, 8);
                Image dImg = dot.gameObject.AddComponent<Image>();
                dImg.sprite = HextechPixelArt.Diamond;
                dImg.color = quality;
                dImg.raycastTarget = false;

                // 大留白居中正文（暖灰降噪，突出标题与关键预览）
                Text description = Label(frame, HextechLoc.CardDesc(card), 15, new Color(0.84f, 0.82f, 0.76f), 24, 140, cardWidth - 48, 118);
                description.alignment = TextAnchor.UpperCenter;
                description.resizeTextForBestFit = true;
                description.resizeTextMinSize = 12;
                description.resizeTextMaxSize = 15;

                // 卡片趣味旁白（暖灰斜体）
                string flavor = HextechLoc.CardFlavor(card);
                if (!string.IsNullOrEmpty(flavor))
                {
                    Text fl = Label(frame, flavor, 12, Muted, 22, 266, cardWidth - 44, 48);
                    fl.alignment = TextAnchor.UpperCenter;
                    fl.fontStyle = FontStyle.Italic;
                    fl.resizeTextForBestFit = true;
                    fl.resizeTextMinSize = 10;
                    fl.resizeTextMaxSize = 12;
                }

                // v2.2.0 选卡实时羁绊变化预览 + 隐藏双卡共鸣提示（Claude Opus 5.5 建议）
                string previewLine = BuildCardPreviewTag(card, stOffer);
                if (!string.IsNullOrEmpty(previewLine))
                {
                    bool hasComboHint = previewLine.Contains("✦");
                    Text pv = Label(frame, previewLine, 12, hasComboHint ? Purple : HexBlue, 18, 336, cardWidth - 36, 36);
                    pv.alignment = TextAnchor.MiddleCenter;
                    pv.resizeTextForBestFit = true;
                    pv.resizeTextMinSize = 10;
                    pv.resizeTextMaxSize = 12;
                }

                // 底部极简品质与流派标注
                Text footer = Label(frame, QualityLabel(card) + "  ·  " + HextechLoc.CardCategory(card), 12, quality, 20, 384, cardWidth - 40, 24);
                footer.alignment = TextAnchor.MiddleCenter;

                // 次级描边风格刷新按钮（收紧为卡片 60% 宽度，视觉主次分明）
                Button refresh = MakeButton(offerPanel, "刷新_" + id, "↻ 刷新", delegate
                {
                    Dispatch(delegate { owner.OnRefreshCard(id); });
                }, Cyan);
                Place(refresh.GetComponent<RectTransform>(), left + i * (cardWidth + gap) + (cardWidth - 178) / 2f, 526, 178, 36);
                refreshLabels.Add(refresh.GetComponentInChildren<Text>());
                offerButtons.Add(refresh);
            }

            if (isReforging)
            {
                Button cancelRf = MakeButton(offerPanel, "取消重铸", HextechLoc.T("✕ 取消重铸（原路退还芯片/费用）", "✕ Cancel Reforge (Full Refund)"),
                    delegate { Dispatch(owner.CancelReforgeAndRefund); }, Amber);
                Place(cancelRf.GetComponent<RectTransform>(), 370, 580, 300, 34);
                offerButtons.Add(cancelRf);
            }
            else
            {
                Label(offerPanel, HextechLoc.T("点击任意符文卡牌即可选择  ·  按 F8 随时查看已选强化与羁绊", "Click a card to select  ·  Press F8 anytime for panel"), 13, Muted, 0, 586, 1040, 24).alignment = TextAnchor.MiddleCenter;
            }
            RefreshOfferLabels();
            FitPanels();
        }

        private void RefreshOfferLabels()
        {
            if (owner == null) return;
            for (int i = 0; i < offer.Count && i < refreshLabels.Count; i++)
            {
                Text label = refreshLabels[i];
                if (label != null) label.text = owner.GetRefreshLabel(offer[i].Id) ?? "刷新";
            }
        }

        private void RenderSelected()
        {
            HextechState state = HextechState.Current;
            // 顶部 5 大流派羁绊进度条（精准对齐 884 宽度，左右对称 10px 留白）
            RectTransform synBar = MakeBox(body, "羁绊栏", MetalDark, false);
            Place(synBar, 0, 0, 884, 62);
            Border(synBar, new Color(0.25f, 0.38f, 0.48f, 0.8f));
            for (int i = 0; i < HextechSynergy.All.Length; i++)
            {
                SynergyInfo syn = HextechSynergy.All[i];
                int cnt = HextechSynergy.GetCount(state, syn.CategoryKey);
                bool tier4 = cnt >= 4;
                bool active = cnt >= syn.RequiredCount;
                Color c = tier4 ? Purple : (active ? Amber : Muted);
                RectTransform chip = MakeBox(synBar, "羁绊_" + syn.Id,
                    tier4 ? new Color(0.22f, 0.10f, 0.28f, 0.96f) : (active ? new Color(0.22f, 0.16f, 0.05f, 0.95f) : Surface), false);
                Place(chip, 10 + i * 174, 8, 168, 46);
                Border(chip, c);
                string badge = tier4 ? HextechLoc.T("★ 4级彩绊", "★ TIER-4") : (active ? HextechLoc.T("● 2级激活", "● TIER-2") : HextechLoc.T("未激活", "Inactive"));
                Label(chip, HextechLoc.SynergyName(syn) + $" ({cnt}/4)", 12, c, 8, 4, 152, 20);
                Label(chip, badge, 11, tier4 ? Purple : (active ? Cyan : Muted), 8, 24, 152, 18);
            }

            // 顶部：空间站奇遇 + 专属道具快捷栏（支持 5 种快捷按钮同时显示不重叠）
            HextechPortal curPortal = PortalCatalog.Get(state == null ? "portal_standard" : state.PortalId);
            int coins = HextechItems.CountOwnedItem(HextechItems.RerollCoin);
            int chips = HextechItems.CountOwnedItem(HextechItems.ReforgeChip);
            int pardons = HextechItems.CountOwnedItem(HextechItems.PardonPass);
            int anvils = HextechItems.CountOwnedItem(HextechItems.StatAnvil);
            int cubes = HextechItems.CountOwnedItem(HextechItems.PrismCube);

            RectTransform infoBar = MakeBox(body, "奇遇道具栏", MetalDark, false);
            Place(infoBar, 0, 68, 884, 38);
            Border(infoBar, new Color(Cyan.r, Cyan.g, Cyan.b, 0.45f));
            Text infoTxt = Label(infoBar, HextechLoc.T($"奇遇：{curPortal.Name} | 币×{coins} 芯×{chips}",
                $"Portal: {curPortal.Name} | C×{coins} R×{chips}"), 12, Ink, 10, 9, 322, 22);
            infoTxt.resizeTextForBestFit = true;
            infoTxt.resizeTextMinSize = 10;
            infoTxt.resizeTextMaxSize = 12;

            float bx = 336;
            int pendingDrops = (state == null || state.PendingDeliveryIds == null) ? 0 : state.PendingDeliveryIds.Count;
            if (pendingDrops > 0)
            {
                Button b = MakeButton(infoBar, "领空投", HextechLoc.T($"📦领空投({pendingDrops})", $"📦Drops({pendingDrops})"),
                    delegate { Dispatch(delegate { HextechItems.ClaimPendingDeliveries(false); panelFingerprint = null; RefreshPanel(); }); }, Amber);
                Place(b.GetComponent<RectTransform>(), bx, 4, 106, 30); bx += 110;
            }
            if (pardons > 0 && bx <= 776)
            {
                Button b = MakeButton(infoBar, "用豁免", HextechLoc.T($"豁免令({pardons})", $"Pardon({pardons})"),
                    delegate { Dispatch(delegate { owner.UsePardonPass(); panelFingerprint = null; RefreshPanel(); }); }, Amber);
                Place(b.GetComponent<RectTransform>(), bx, 4, 102, 30); bx += 106;
            }
            if (anvils > 0 && bx <= 776)
            {
                Button b = MakeButton(infoBar, "用锻造", HextechLoc.T($"锻造({anvils})", $"Anvil({anvils})"),
                    delegate { Dispatch(delegate { owner.UseStatAnvil(); panelFingerprint = null; RefreshPanel(); }); }, Purple);
                Place(b.GetComponent<RectTransform>(), bx, 4, 100, 30); bx += 104;
            }
            if (cubes > 0 && bx <= 776)
            {
                Button b = MakeButton(infoBar, "开魔方", HextechLoc.T($"魔方({cubes})", $"Cube({cubes})"),
                    delegate { Dispatch(delegate { owner.UsePrismCube(); panelFingerprint = null; RefreshPanel(); }); }, Purple);
                Place(b.GetComponent<RectTransform>(), bx, 4, 100, 30); bx += 104;
            }
            if (state != null && state.LedgerInsightPoints > 0 && bx <= 772)
            {
                Button b = MakeButton(infoBar, "兑账簿", HextechLoc.T($"兑+100¢({state.LedgerInsightPoints})", $"+100¢({state.LedgerInsightPoints})"),
                    delegate { Dispatch(delegate { owner.RedeemLedgerInsight(); panelFingerprint = null; RefreshPanel(); }); }, Amber);
                Place(b.GetComponent<RectTransform>(), bx, 4, 106, 30);
            }

            IList<HextechCard> selected = GetSelectedCards();
            if (selected == null || selected.Count == 0)
            {
                Label(body, HextechLoc.T("尚未选择强化符文", "No Augments Yet"), 24, Ink, 24, 140, 836, 46).alignment = TextAnchor.MiddleCenter;
                Label(body, HextechLoc.T("新一天开始时，将有机会选择新的海克斯强化符文。", "New Hextech augments will appear at the start of eligible days."), 16, Muted,
                    24, 194, 836, 56).alignment = TextAnchor.MiddleCenter;
                return;
            }
            RectTransform listRoot = MakeRect(body, "列表容器");
            Stretch(listRoot, 0, 114, 0, 0);
            RectTransform content = MakeScroll(listRoot, "已选列表");
            int row = 0;
            foreach (HextechCard card in selected)
            {
                if (card == null) continue;
                string cid = card.Id;
                RectTransform frame = MakePixelBox(content, "已选_" + cid, Surface, false, HextechPixelArt.CardFrame);
                frame.anchorMin = new Vector2(0, 1);
                frame.anchorMax = new Vector2(1, 1);
                frame.pivot = new Vector2(0.5f, 1);
                frame.anchoredPosition = new Vector2(0, -row * 136);
                frame.sizeDelta = new Vector2(-16, 124);
                Color quality = QualityColor(card);
                Border(frame, quality);
                RectTransform icBox = MakePixelBox(frame, "小图标底", MetalDark, false, HextechPixelArt.CardFrame);
                Place(icBox, 14, 16, 48, 48);
                Border(icBox, quality);
                RectTransform icRect = MakeRect(icBox, "小图标");
                Place(icRect, 8, 8, 32, 32);
                    Image icImg = icRect.gameObject.AddComponent<Image>();
                    icImg.sprite = HextechPixelArt.GetCategoryIcon(card.Category);
                    icImg.color = HextechPixelArt.HasCustomEmblem(card.Category) ? Color.white : quality;
                    icImg.raycastTarget = false;
                bool mirrored = state != null && state.MirroredAugmentId == cid;
                string titleText = mirrored ? HextechLoc.CardName(card) + HextechLoc.T("  【镜像强化】", "  [CLONED]") : HextechLoc.CardName(card);
                Label(frame, titleText, 19, quality, 74, 10, 460, 28);
                Label(frame, HextechLoc.CardCategory(card) + "  ·  " + QualityLabel(card), 12, Muted, 74, 41, 380, 22);
                string stat = state == null ? string.Empty : state.GetStatSummary(cid);
                QuestDefinition qDef = HextechQuests.GetDef(cid);
                if (qDef != null && state != null)
                {
                    QuestProgressEntry qEntry = state.GetOrCreateQuest(cid);
                    stat = qEntry.Awakened
                        ? HextechLoc.T("★ 已觉醒 · 终极形态生效中", "★ AWAKENED · Active")
                        : HextechLoc.T($"⏳ 觉醒进度：{qEntry.Progress}/{qDef.Target} {qDef.ShortGoalZh}", $"⏳ Quest: {qEntry.Progress}/{qDef.Target} {qDef.ShortGoalEn}");
                }
                if (!string.IsNullOrEmpty(stat))
                {
                    Text statLabel = Label(frame, stat, 13, qDef != null ? Cyan : Amber, 440, 12, 290, 24);
                    statLabel.alignment = TextAnchor.MiddleRight;
                }
                if (owner != null && owner.CanReforgeCard(cid))
                {
                    string rLabel = chips > 0 ? HextechLoc.T("芯片重铸", "Free Reforge") : HextechLoc.T("重铸 300¢", "Reforge 300¢");
                    Button rf = MakeButton(frame, "重铸_" + cid, rLabel, delegate { Dispatch(delegate { owner.OnReforgeCard(cid); }); }, Cyan);
                    Place(rf.GetComponent<RectTransform>(), 742, 10, 112, 30);
                }
                Text text = Label(frame, HextechLoc.CardDesc(card), 15, Ink, 74, 68, 780, 46);
                text.resizeTextForBestFit = true;
                text.resizeTextMinSize = 12;
                text.resizeTextMaxSize = 15;
                row++;
            }
            content.sizeDelta = new Vector2(0, row * 136);
        }

        private void CreateMiniHud()
        {
            miniHudRoot = MakeBox(canvasRect, "当票脉搏HUD", new Color(0.038f, 0.075f, 0.145f, 0.88f), true);
            // 默认停靠右下角「海」字球上方安全区，绝不遮挡左上角原版信用点/天数栏，也不撞右上角 Toast 播报条
            miniHudRoot.anchorMin = new Vector2(1f, 0f);
            miniHudRoot.anchorMax = new Vector2(1f, 0f);
            miniHudRoot.pivot = new Vector2(1f, 0f);
            miniHudRoot.anchoredPosition = new Vector2(-18f, 162f);
            miniHudRoot.sizeDelta = new Vector2(236f, 88f);
            Border(miniHudRoot, Cyan);

            RectTransform dot = MakeBox(miniHudRoot, "脉搏灯", HexBlue, false);
            Place(dot, 10, 10, 8, 8);
            miniHudDot = dot.GetComponent<Image>();

            miniHudTitle = Label(miniHudRoot, HextechLoc.T("海克斯当票 · 第 1 周", "Hextech · Week 1"), 13, Amber, 24, 5, 172, 20);
            Button foldBtn = MakeButton(miniHudRoot, "折叠HUD", "—", delegate
            {
                HextechState st = HextechState.Current;
                if (st != null) { st.MiniHudCollapsed = !st.MiniHudCollapsed; st.Save(); }
                RefreshMiniHud();
            }, Cyan);
            Place(foldBtn.GetComponent<RectTransform>(), 202, 4, 26, 20);

            miniHudBody = Label(miniHudRoot, "", 12, Ink, 10, 28, 216, 52);
            miniHudBody.resizeTextForBestFit = true;
            miniHudBody.resizeTextMinSize = 10;
            miniHudBody.resizeTextMaxSize = 12;

            Button jump = miniHudRoot.gameObject.AddComponent<Button>();
            jump.transition = Selectable.Transition.None;
            jump.onClick.AddListener(delegate
            {
                currentTab = 1;
                if (mainPanel != null && !mainPanel.gameObject.activeSelf) TogglePanel();
                else { panelFingerprint = null; RefreshPanel(); }
            });

            HextechFloatingDrag drag = miniHudRoot.gameObject.AddComponent<HextechFloatingDrag>();
            drag.Initialize(miniHudRoot, canvasRect, canvas, true);
            drag.PositionChanged = delegate(Vector2 position)
            {
                Guard(delegate
                {
                    HextechState st = HextechState.Current;
                    if (st == null) return;
                    st.MiniHudCustomPos = true;
                    st.MiniHudX = Mathf.Clamp01(position.x);
                    st.MiniHudY = Mathf.Clamp01(position.y);
                    st.Save();
                });
            };

            miniHudRoot.gameObject.SetActive(false);
        }

        private void ApplyMiniHudPosition(HextechState st)
        {
            if (miniHudRoot == null) return;
            if (st != null && st.MiniHudCustomPos)
            {
                Vector2 p = new Vector2(Mathf.Clamp01(st.MiniHudX), Mathf.Clamp01(st.MiniHudY));
                miniHudRoot.anchorMin = p;
                miniHudRoot.anchorMax = p;
                miniHudRoot.pivot = new Vector2(1f, 0f);
                miniHudRoot.anchoredPosition = Vector2.zero;
            }
            else
            {
                miniHudRoot.anchorMin = new Vector2(1f, 0f);
                miniHudRoot.anchorMax = new Vector2(1f, 0f);
                miniHudRoot.pivot = new Vector2(1f, 0f);
                miniHudRoot.anchoredPosition = new Vector2(-18f, 162f);
            }
            ClampMiniHud();
        }

        private void ClampMiniHud()
        {
            if (miniHudRoot == null || canvasRect == null || !miniHudRoot.gameObject.activeSelf) return;
            Vector2 size = canvasRect.rect.size;
            if (size.x <= 0f || size.y <= 0f) return;
            Vector2 r = miniHudRoot.rect.size;
            Vector2 pv = miniHudRoot.pivot;
            Vector2 a = miniHudRoot.anchorMin;
            Vector2 p = miniHudRoot.anchoredPosition;
            float leftExt = r.x * pv.x + 8f;
            float rightExt = r.x * (1f - pv.x) + 8f;
            float botExt = r.y * pv.y + 8f;
            float topExt = r.y * (1f - pv.y) + 8f;
            p.x = Mathf.Clamp(p.x, leftExt - size.x * a.x, size.x * (1f - a.x) - rightExt);
            p.y = Mathf.Clamp(p.y, botExt - size.y * a.y, size.y * (1f - a.y) - topExt);
            miniHudRoot.anchoredPosition = p;
        }

        private void RefreshMiniHud()
        {
            if (miniHudRoot == null || owner == null) return;
            HextechState st = HextechState.Current;
            bool show = owner.Settings.ShowMiniHud.Value && PlayerStore.HasInstance && st != null
                && (offerPanel == null || !offerPanel.gameObject.activeSelf)
                && (mainPanel == null || !mainPanel.gameObject.activeSelf);
            miniHudRoot.gameObject.SetActive(show);
            if (!show) return;

            ApplyMiniHudPosition(st);
            HextechWeeklyContracts.EnsureWeekInitialized(st, StoreStation.GetDayCounter());
            int daysLeft = PlayerStore.Instance.GetRentDayCounter();
            int unclaimed = HextechWeeklyContracts.CountUnclaimedRewards(st);
            int drops = st.PendingDeliveryIds == null ? 0 : st.PendingDeliveryIds.Count;

            miniHudTitle.text = HextechLoc.T($"第{st.WeekIndex}周 · 距交租 {daysLeft}天", $"W{st.WeekIndex} · Rent in {daysLeft}d");
            if (miniHudDot != null)
                miniHudDot.color = (unclaimed > 0 || drops > 0) ? Amber : (st.MiniHudCollapsed ? Muted : HexBlue);

            if (st.MiniHudCollapsed)
            {
                miniHudRoot.sizeDelta = new Vector2(236f, 28f);
                miniHudBody.gameObject.SetActive(false);
                ClampMiniHud();
                return;
            }

            miniHudRoot.sizeDelta = new Vector2(236f, 88f);
            miniHudBody.gameObject.SetActive(true);
            ClampMiniHud();

            string line1 = HextechLoc.T("周约：暂无", "Contract: None");
            if (st.WeeklyChallenges != null && st.WeeklyChallenges.Count > 0)
            {
                WeeklyChallengeRuntime main = st.WeeklyChallenges[0];
                WeeklyChallengeDef def = HextechWeeklyContracts.GetDef(main.DefinitionId);
                if (def != null)
                    line1 = main.Completed
                        ? HextechLoc.T($"★ 主约达成：{def.TitleZh}", $"★ Done: {def.TitleEn}")
                        : HextechLoc.T($"主约：{def.TitleZh} ({main.Progress}/{main.Target})", $"Main: {def.TitleEn} ({main.Progress}/{main.Target})");
            }
            string line2 = (unclaimed > 0 || drops > 0)
                ? HextechLoc.T($"🎁 待领奖×{unclaimed}  📦 空投×{drops}（点击打开）", $"🎁 Rewards:{unclaimed}  📦 Drops:{drops}")
                : HextechLoc.T($"本周成交 {st.WeeklyTradeCount} 笔 · 点击查看财报", $"Week Sales: {st.WeeklyTradeCount} · Click for Report");
            miniHudBody.text = line1 + "\n" + line2;
        }

        private void RenderWeeklyContractsAndReports()
        {
            HextechState state = HextechState.Current;
            if (state == null) return;
            HextechWeeklyContracts.EnsureWeekInitialized(state, StoreStation.GetDayCounter());

            RectTransform left = MakeBox(body, "租约区", MetalDark, false);
            Place(left, 0, 0, 456, 470);
            Border(left, Cyan);

            int unclaimed = HextechWeeklyContracts.CountUnclaimedRewards(state);
            Label(left, HextechLoc.T($"第 {state.WeekIndex} 周租约挑战（失败零惩罚）", $"Week {state.WeekIndex} Contracts (No Failure Penalty)"), 16, Amber, 12, 10, 290, 24);
            if (unclaimed > 0)
            {
                Button claimAll = MakeButton(left, "领周约奖", HextechLoc.T($"🎁 领取全部({unclaimed})", $"🎁 Claim ({unclaimed})"), delegate
                {
                    Dispatch(delegate { HextechWeeklyContracts.ClaimAllRewards(state); panelFingerprint = null; RefreshPanel(); });
                }, Amber);
                Place(claimAll.GetComponent<RectTransform>(), 312, 6, 134, 30);
            }

            string[] slotTagsZh = { "主租约", "副租约", "暗票" };
            string[] slotTagsEn = { "MAIN", "SIDE", "DARK" };
            for (int i = 0; i < state.WeeklyChallenges.Count && i < 3; i++)
            {
                WeeklyChallengeRuntime ch = state.WeeklyChallenges[i];
                WeeklyChallengeDef def = HextechWeeklyContracts.GetDef(ch.DefinitionId);
                if (def == null) continue;
                RectTransform card = MakeBox(left, "周约_" + i, Surface, false);
                Place(card, 12, 42 + i * 68, 432, 60);
                Border(card, ch.Completed ? Amber : new Color(Cyan.r, Cyan.g, Cyan.b, 0.55f));
                string tag = HextechLoc.T(slotTagsZh[i], slotTagsEn[i]);
                string title = $"[{tag}] {HextechLoc.T(def.TitleZh, def.TitleEn)}  ({ch.Progress}/{ch.Target})";
                Label(card, title, 14, ch.Completed ? Amber : Ink, 10, 6, 330, 22);
                Label(card, HextechLoc.T($"{def.RuleZh} → +{def.CashReward}¢", $"{def.RuleEn} -> +{def.CashReward}¢"), 11, Muted, 10, 30, 330, 22);

                if (i == 1 && !ch.Completed && HextechWeeklyContracts.CanRerollSecondary(state))
                {
                    Button rr = MakeButton(card, "重抽副约", HextechLoc.T("↻ 重抽", "↻ Reroll"), delegate
                    {
                        Dispatch(delegate { HextechWeeklyContracts.RerollSecondaryChallenge(state); panelFingerprint = null; RefreshPanel(); });
                    }, Cyan);
                    Place(rr.GetComponent<RectTransform>(), 346, 14, 76, 32);
                }
                else
                {
                    Text stTxt = Label(card, ch.Completed ? HextechLoc.T("★ 达成", "★ DONE") : HextechLoc.T("进行中", "ACTIVE"),
                        12, ch.Completed ? Amber : HexBlue, 344, 18, 78, 22);
                    stTxt.alignment = TextAnchor.MiddleRight;
                }
            }

            Place(MakeBox(left, "分割线", new Color(Cyan.r, Cyan.g, Cyan.b, 0.25f), false), 12, 254, 432, 1);
            Label(left, HextechLoc.T("势力短委托（共用本入口 · 零新货币负担）", "Faction Commissions (Shared Hub)"), 15, HexBlue, 12, 262, 432, 22);
            for (int i = 0; i < state.FactionCommissions.Count && i < 3; i++)
            {
                FactionCommissionRuntime cm = state.FactionCommissions[i];
                RectTransform card = MakeBox(left, "委托_" + i, Surface, false);
                Place(card, 12, 290 + i * 58, 432, 50);
                Border(card, cm.Completed ? Amber : new Color(HexBlue.r, HexBlue.g, HexBlue.b, 0.5f));
                Label(card, $"{HextechWeeklyContracts.GetCommissionTitle(cm.FactionKey)}  ({cm.Progress}/{cm.Target})", 13, cm.Completed ? Amber : Ink, 10, 5, 340, 20);
                Label(card, HextechWeeklyContracts.GetCommissionDesc(cm.FactionKey), 11, Muted, 10, 26, 412, 18);
            }

            RectTransform right = MakeBox(body, "财报区", MetalDark, false);
            Place(right, 466, 0, 418, 470);
            Border(right, Purple);

            // 顶部：本周房东海克斯（锈红对手卡面，可贿赂降级 / 委托撕毁 / 4级彩绊自动免疫）
            float reportStartY = 10f;
            if (HextechLandlord.IsEnabled() && !string.IsNullOrEmpty(state.LandlordAugmentId))
            {
                LandlordAugmentDef ll = HextechLandlord.Get(state.LandlordAugmentId);
                if (ll != null)
                {
                    Color rustRed = new Color(0.55f, 0.18f, 0.18f, 1f);
                    bool immune = HextechLandlord.IsImmuneBySynergy(state);
                    bool neutralized = state.LandlordTorn || immune;
                    RectTransform llBox = MakeBox(right, "房东卡", neutralized ? Surface : new Color(0.16f, 0.05f, 0.06f, 0.96f), false);
                    Place(llBox, 12, 10, 394, 78);
                    Border(llBox, neutralized ? Cyan : rustRed);
                    float llTextX = 10f;
                    Sprite llPortrait = HextechEvents.GetEventSprite("emblem_landlord");
                    if (llPortrait != null)
                    {
                        RectTransform pRect = MakeRect(llBox, "房东头像");
                        Place(pRect, 8, 9, 60, 60);
                        Image pImg = pRect.gameObject.AddComponent<Image>();
                        pImg.sprite = llPortrait;
                        pImg.raycastTarget = false;
                        llTextX = 76f;
                    }
                    string llTag = state.LandlordTorn ? HextechLoc.T("【已撕毁】", "[TORN]")
                        : (immune ? HextechLoc.T("【4级彩绊已识破免疫】", "[IMMUNE]")
                        : (state.LandlordDowngraded ? HextechLoc.T("【已贿赂降级】", "[BRIBED]") : HextechLoc.T("【房东海克斯】", "[LANDLORD]")));
                    Label(llBox, $"{llTag} {HextechLoc.T(ll.NameZh, ll.NameEn)}", 13, neutralized ? Cyan : new Color(0.95f, 0.45f, 0.45f), llTextX, 6, 214, 22);
                    string llDesc = state.LandlordDowngraded ? HextechLoc.T(ll.DowngradedZh, ll.DowngradedEn) : HextechLoc.T(ll.EffectZh, ll.EffectEn);
                    Label(llBox, llDesc, 11, Ink, llTextX, 32, 214, 38);
                    if (!neutralized && !state.LandlordDowngraded)
                    {
                        Button bribeBtn = MakeButton(llBox, "贿赂房东", HextechLoc.T($"贿赂 {ll.BribeCost}¢", $"Bribe {ll.BribeCost}¢"), delegate
                        {
                            Dispatch(delegate { HextechLandlord.TryBribe(state); panelFingerprint = null; RefreshPanel(); });
                        }, Amber);
                        Place(bribeBtn.GetComponent<RectTransform>(), 292, 20, 92, 36);
                    }
                    reportStartY = 96f;
                }
            }

            Label(right, HextechLoc.T("★ 本周海克斯财报 & 封档当票", "★ Weekly Hextech Report"), 15, Purple, 14, reportStartY, 390, 22);

            RectTransform liveBox = MakeBox(right, "本周实时", Surface, false);
            Place(liveBox, 12, reportStartY + 26, 394, 110);
            Border(liveBox, Cyan);
            Label(liveBox, HextechLoc.T($"进行中：第 {state.WeekIndex} 周经营速览", $"Live: Week {state.WeekIndex} Summary"), 13, Amber, 12, 6, 370, 20);
            Label(liveBox, HextechLoc.T(
                $"• 有效成交：{state.WeeklyTradeCount} 笔  |  海克斯增收：+{state.WeeklyBonusCash}¢\n" +
                $"• 商业暴击：{state.WeeklyCritCount} 次  |  潘多拉大爆：{state.WeeklyPandoraJackpots} 次\n" +
                $"• 空投签收：{state.WeeklyAirdrops} 次  |  待领周约奖：{unclaimed} 份",
                $"• Valid Sales: {state.WeeklyTradeCount}  |  Hextech Bonus: +{state.WeeklyBonusCash}¢\n" +
                $"• Crits: {state.WeeklyCritCount}  |  Pandora Jackpots: {state.WeeklyPandoraJackpots}\n" +
                $"• Airdrops: {state.WeeklyAirdrops}  |  Unclaimed Rewards: {unclaimed}"),
                12, Ink, 12, 28, 370, 76);

            float arcY = reportStartY + 144;
            Label(right, HextechLoc.T("历史封档财报（每周交租自动生成）", "Sealed Weekly Archives"), 13, Cyan, 14, arcY, 390, 20);
            if (state.WeeklyReports == null || state.WeeklyReports.Count == 0)
            {
                Label(right, HextechLoc.T("完成本周交租后，将自动封档生成《本周海克斯财报》并评选本周 MVP 符文与 S/A/B 构筑评级！",
                    "Complete this week's rent to seal your first Hextech Report with MVP Augment & S/A/B Rating!"),
                    12, Muted, 16, arcY + 26, 386, 70);
            }
            else
            {
                for (int i = 0; i < state.WeeklyReports.Count && i < 2; i++)
                {
                    WeeklyReportSnapshot r = state.WeeklyReports[i];
                    RectTransform box = MakeBox(right, "周报_" + i, Surface, false);
                    Place(box, 12, arcY + 24 + i * 74, 394, 66);
                    Color rc = r.Rating == "S" ? Purple : (r.Rating == "A" ? Amber : Cyan);
                    Border(box, rc);
                    HextechCard mvpCard = AugmentCatalog.Get(r.MvpAugmentId);
                    string mvpName = mvpCard == null ? HextechLoc.T("暂无", "None") : HextechLoc.CardName(mvpCard);
                    Label(box, HextechLoc.T($"第 {r.WeekIndex} 周封档  ·  评级 [{r.Rating}]  ·  MVP：{mvpName}",
                        $"Week {r.WeekIndex}  ·  Rank [{r.Rating}]  ·  MVP: {mvpName}"), 13, rc, 10, 6, 374, 20);
                    string sealsStr = (r.Seals != null && r.Seals.Count > 0) ? string.Join(" / ", r.Seals) : HextechLoc.T("无印章", "No Seals");
                    Label(box, HextechLoc.T($"成交 {r.TradesCompleted} 笔 · 增收 +{r.BonusCashEarned}¢ · 暴击 {r.CritCount} · {sealsStr}",
                        $"Sales {r.TradesCompleted} · +{r.BonusCashEarned}¢ · Crits {r.CritCount} · {sealsStr}"), 11, Muted, 10, 32, 374, 26);
                }
            }
        }

        private string BuildCardPreviewTag(HextechCard card, HextechState st)
        {
            if (card == null || st == null) return string.Empty;
            List<string> parts = new List<string>();
            foreach (SynergyInfo s in HextechSynergy.All)
            {
                int cur = HextechSynergy.GetCount(st, s.CategoryKey);
                bool matches = (s.CategoryKey == "鉴宝流" && (card.Category.Contains("鉴宝") || card.Category.Contains("柜台")))
                    || (s.CategoryKey == "黑市流" && (card.Category.Contains("黑市") || card.Category.Contains("走私")))
                    || (s.CategoryKey == "产线流" && (card.Category.Contains("工业") || card.Category.Contains("产线") || card.Category.Contains("枪匠") || card.Category.Contains("育种")))
                    || (s.CategoryKey == "拾荒流" && (card.Category.Contains("拾荒") || card.Category.Contains("废料")))
                    || (s.CategoryKey == "经济赌狗流" && (card.Category.Contains("经济") || card.Category.Contains("赌狗") || card.Category.Contains("整活") || card.Category.Contains("豪赌")));
                if (matches)
                {
                    int next = cur + 1;
                    string milestone = next == 2 ? HextechLoc.T("（即将激活！）", " (ACTIVATE!)")
                        : (next == 4 ? HextechLoc.T("（★4级彩绊！）", " (★TIER-4!)") : "");
                    parts.Add($"▲ {HextechLoc.SynergyName(s)} {cur}→{next}{milestone}");
                    break;
                }
            }
            foreach (ComboInfo c in HextechSynergy.Combos)
            {
                if ((c.CardA == card.Id && st.Has(c.CardB)) || (c.CardB == card.Id && st.Has(c.CardA)))
                {
                    parts.Add(HextechLoc.T("✦ 与已选符文存在隐藏共鸣！", "✦ Hidden Combo Resonance!"));
                    break;
                }
            }
            return string.Join("\n", parts);
        }

        private void RenderMarketAndForge()
        {
            HextechState state = HextechState.Current;
            // 左侧：空间站周期性行情 + 神秘海克斯行商 + 浮动租约签约（收紧至 402px 高，给底部全宽栏留足空间）
            RectTransform left = MakeBox(body, "市场区", MetalDark, false);
            Place(left, 0, 0, 434, 402);
            Border(left, Cyan);

            string evtTitle = HextechMarketEvents.GetActiveEventTitle(state == null ? 0 : state.ActiveMarketEvent);
            string evtDesc = HextechMarketEvents.GetActiveEventDesc(state == null ? 0 : state.ActiveMarketEvent);
            Label(left, HextechLoc.T("空间站行情异动", "Station Market Shift"), 16, Cyan, 14, 8, 400, 22);
            Text evtTxt = Label(left, $"{evtTitle}：{evtDesc}", 12, Ink, 14, 32, 406, 36);
            evtTxt.resizeTextForBestFit = true; evtTxt.resizeTextMinSize = 10; evtTxt.resizeTextMaxSize = 12;

            Place(MakeBox(left, "线1", new Color(Cyan.r, Cyan.g, Cyan.b, 0.25f), false), 14, 72, 406, 1);
            Label(left, HextechLoc.T("神秘海克斯行商（每 7 天轮换）", "Mystery Hextech Merchant (Every 7d)"), 16, Amber, 14, 78, 400, 22);
            if (state != null && state.MerchantAvailable && state.MerchantStockIds.Count > 0)
            {
                for (int i = 0; i < state.MerchantStockIds.Count; i++)
                {
                    int idx = i;
                    string sName = HextechMarketEvents.GetStockDisplayName(state.MerchantStockIds[i]);
                    int price = state.MerchantStockPrices[i];
                    bool bought = state.MerchantStockBought[i];
                    RectTransform row = MakeBox(left, "货_" + i, Surface, false);
                    Place(row, 14, 106 + i * 48, 406, 42);
                    Border(row, bought ? Muted : Amber);
                    Label(row, sName, 13, bought ? Muted : Ink, 10, 9, 270, 24);
                    Button buyBtn = MakeButton(row, "买_" + i, bought ? HextechLoc.T("已售罄", "SOLD") : $"{price}¢", delegate
                    {
                        Dispatch(delegate { HextechMarketEvents.BuyMerchantStock(idx); panelFingerprint = null; RefreshPanel(); });
                    }, bought ? Muted : Amber);
                    Place(buyBtn.GetComponent<RectTransform>(), 292, 5, 104, 32);
                    buyBtn.interactable = !bought;
                }
            }
            else
            {
                int nextDay = state == null ? 7 : state.NextMarketEventDay;
                Label(left, HextechLoc.T($"行商当前不在港，下次市场节点预计在第 {nextDay} 天。", $"Merchant away. Next market event around Day {nextDay}."),
                    13, Muted, 14, 124, 406, 48);
            }

            // 浮动租约签约区（3 按钮横排 1 行，彻底杜绝重叠）
            Place(MakeBox(left, "线2", new Color(Purple.r, Purple.g, Purple.b, 0.35f), false), 14, 306, 406, 1);
            bool hasLease = state != null && state.Has("prismatic_floating_lease");
            string leaseHeader = HextechLoc.T("浮动租约 · 周对赌协议", "Floating Lease · Weekly Pact");
            if (state != null && state.LeaseBridgeAmount > 0)
                leaseHeader += HextechLoc.T($"（待还 {state.LeaseBridgeAmount}¢ · D{state.LeaseExpireDay}）", $" (Due {state.LeaseBridgeAmount}¢ D{state.LeaseExpireDay})");
            Label(left, leaseHeader, 14, hasLease ? Purple : Muted, 14, 314, 406, 22);
            if (hasLease)
            {
                Button b1 = MakeButton(left, "租约1", HextechLoc.T("锁租不涨", "Freeze Rent"),
                    delegate { Dispatch(delegate { owner.SignFloatingLease(1); panelFingerprint = null; RefreshPanel(); }); }, Cyan);
                Place(b1.GetComponent<RectTransform>(), 14, 344, 130, 40);
                Button b2 = MakeButton(left, "租约2", HextechLoc.T("减20%(禁刷)", "-20%(NoRoll)"),
                    delegate { Dispatch(delegate { owner.SignFloatingLease(2); panelFingerprint = null; RefreshPanel(); }); }, Amber);
                Place(b2.GetComponent<RectTransform>(), 152, 344, 130, 40);
                Button b3 = MakeButton(left, "租约3", HextechLoc.T("垫付2天60¢", "Bridge 60¢"),
                    delegate { Dispatch(delegate { owner.SignFloatingLease(3); panelFingerprint = null; RefreshPanel(); }); }, Purple);
                Place(b3.GetComponent<RectTransform>(), 290, 344, 130, 40);
            }
            else
            {
                Label(left, HextechLoc.T("获得「[彩] 浮动租约」后解锁每周 3 选 1 租约对赌。", "Unlock by picking [Prismatic] Floating Lease."),
                    12, Muted, 14, 344, 406, 36);
            }

            // 右侧：F8 固定配方一键合成（6 配方精准适配 402px 高度）
            RectTransform right = MakeBox(body, "合成区", MetalDark, false);
            Place(right, 446, 0, 438, 402);
            Border(right, Amber);
            string curEmblem = (state == null || string.IsNullOrEmpty(state.ActiveEmblemCategory))
                ? HextechLoc.T("无", "None") : state.ActiveEmblemCategory;
            Label(right, HextechLoc.T($"海克斯一键合成  ·  当前纹章：{curEmblem}", $"Hextech Forge  ·  Emblem: {curEmblem}"), 15, Amber, 14, 8, 412, 22);

            for (int i = 0; i < HextechMarketEvents.Recipes.Length; i++)
            {
                CraftRecipe rec = HextechMarketEvents.Recipes[i];
                bool can = HextechMarketEvents.CanCraft(rec);
                RectTransform card = MakeBox(right, "配方_" + rec.Id, Surface, false);
                Place(card, 12, 36 + i * 59, 414, 53);
                Border(card, can ? Cyan : new Color(0.28f, 0.34f, 0.40f, 0.8f));
                Label(card, HextechLoc.T(rec.NameZh, rec.NameEn), 13, can ? Ink : Muted, 10, 5, 300, 20);
                Text rd = Label(card, HextechLoc.T(rec.DescZh, rec.DescEn), 11, Muted, 10, 27, 300, 20);
                rd.resizeTextForBestFit = true; rd.resizeTextMinSize = 9; rd.resizeTextMaxSize = 11;
                Button craftBtn = MakeButton(card, "合_" + rec.Id, HextechLoc.T("合成", "Craft"), delegate
                {
                    Dispatch(delegate { HextechMarketEvents.TryCraft(rec); panelFingerprint = null; RefreshPanel(); });
                }, can ? Cyan : Muted);
                Place(craftBtn.GetComponent<RectTransform>(), 320, 10, 84, 32);
                craftBtn.interactable = can;
            }

            // 底部全宽独立栏：v2.3.0 商店评级晋升 + 恶魔贷款提前清偿 + 限时黑市盲拍（绝不与上方重叠！）
            RectTransform v23Bar = MakeBox(body, "v23底栏", MetalDark, false);
            Place(v23Bar, 0, 410, 884, 74);
            Border(v23Bar, Purple);
            if (state != null)
            {
                int rk = state.ShopRankTier;
                Label(v23Bar, HextechLoc.T($"★ 商店评级：{HextechShopRankSystem.GetRankTitle(rk)}（{HextechShopRankSystem.GetRankPerk(rk)}）",
                    $"★ Rank: {HextechShopRankSystem.GetRankTitle(rk)} ({HextechShopRankSystem.GetRankPerk(rk)})"),
                    13, Amber, 14, 10, 460, 22);
                Label(v23Bar, HextechShopRankSystem.GetNextGoalText(state), 11, Muted, 14, 38, 360, 22);
                if (state.DevilLoanDebt > 0)
                {
                    Button repayBtn = MakeButton(v23Bar, "提前还贷", HextechLoc.T($"还贷 {state.DevilLoanDebt}¢", $"Pay {state.DevilLoanDebt}¢"),
                        delegate { Dispatch(delegate { V23DailyHelper.TryRepayDevilLoanEarly(state); panelFingerprint = null; RefreshPanel(); }); }, Purple);
                    Place(repayBtn.GetComponent<RectTransform>(), 378, 34, 114, 28);
                }

                Place(MakeBox(v23Bar, "竖分", new Color(Purple.r, Purple.g, Purple.b, 0.35f), false), 500, 10, 1, 54);
                if (state.AuctionActive)
                {
                    HextechAuctionSystem.LotDef lot = HextechAuctionSystem.Lots[Mathf.Clamp(state.AuctionLotType, 0, HextechAuctionSystem.Lots.Length - 1)];
                    int bidRaw = state.AuctionCurrentBid + 60;
                    int bidCost = HextechAuctionSystem.GetEffectivePrice(state, bidRaw);
                    int buyRaw = Mathf.Max(state.AuctionRivalBid + 40, state.AuctionCurrentBid + 120);
                    int buyCost = HextechAuctionSystem.GetEffectivePrice(state, buyRaw);
                    string peek = state.Has("prismatic_all_seeing_eye") ? HextechLoc.T($" [义眼 {lot.MinEst}~{lot.MaxEst}¢]", $" [Eye {lot.MinEst}-{lot.MaxEst}¢]") : "";
                    Label(v23Bar, HextechLoc.T($"★ 盲拍：{lot.NameZh}{peek}", $"★ Auction: {lot.NameEn}{peek}"), 13, Purple, 512, 10, 358, 22);
                    Button bidBtn = MakeButton(v23Bar, "竞拍加价", HextechLoc.T($"+60 ({bidCost}¢)", $"Bid {bidCost}¢"),
                        delegate { Dispatch(delegate { HextechAuctionSystem.PlaceBid(state, false); panelFingerprint = null; RefreshPanel(); }); }, Cyan);
                    Place(bidBtn.GetComponent<RectTransform>(), 512, 36, 174, 28);
                    Button buyNow = MakeButton(v23Bar, "一口价", HextechLoc.T($"截胡 ({buyCost}¢)", $"Buyout {buyCost}¢"),
                        delegate { Dispatch(delegate { HextechAuctionSystem.PlaceBid(state, true); panelFingerprint = null; RefreshPanel(); }); }, Amber);
                    Place(buyNow.GetComponent<RectTransform>(), 696, 36, 174, 28);
                }
                else
                {
                    Label(v23Bar, HextechLoc.T($"★ 限时黑市盲拍 · 下次开拍：第 {state.NextAuctionDay} 天", $"★ Black-Market Auction · Next: Day {state.NextAuctionDay}"), 13, HexBlue, 512, 14, 358, 22);
                    Label(v23Bar, HextechLoc.T("每 6 天刷新神秘拍品，全知义眼可偷看估值，教父享 8 折！", "Mystery lot every 6d. Eye peeks value; Godfather -20%!"), 11, Muted, 512, 40, 358, 20);
                }
            }
        }

        private void RenderCodex()
        {
            HextechState state = HextechState.Current;
            IList<HextechCard> all = AugmentCatalog.All;
            int ownedCount = state == null ? 0 : state.SelectedIds.Count;
            int discCount = HextechCodexStore.DiscoveredCount();
            int achCount = HextechCodexStore.AchievementCount();
            Label(body, HextechLoc.T(
                $"海克斯全图鉴（共 {all.Count} 张 · 生涯已点亮 {discCount}/{all.Count} · 本局 {ownedCount} 张 · 里程碑 {achCount}）",
                $"Hextech Codex ({all.Count} Total · Discovered {discCount}/{all.Count} · Run {ownedCount} · Milestones {achCount})"),
                19, Cyan, 12, 4, 870, 32);

            // 顶部：6 张「残缺当票」隐藏双卡组合技图鉴（未解锁展示半句悬念线索，解锁后补全盖章！）
            string[] cluesZh = { "义眼看穿……暴击手套", "战争补给……满装魔术", "潘多拉柜……混沌双生", "地下教父……线人密报", "黑灯工厂……机器超频", "信用深渊……不祥契约" };
            string[] cluesEn = { "All-Seeing... + Crit Glove", "Lord of War... + Ammo Trick", "Pandora... + Chaos", "Godfather... + Informant", "Automation... + Overclock", "Overdraft... + Ominous" };
            for (int cIdx = 0; cIdx < HextechSynergy.Combos.Length && cIdx < 6; cIdx++)
            {
                ComboInfo cb = HextechSynergy.Combos[cIdx];
                bool unlocked = HextechSynergy.IsComboActive(state, cb.Id) || (state != null && state.NotifiedCombos.Contains(cb.Id));
                int col = cIdx % 3;
                int rw = cIdx / 3;
                RectTransform slip = MakeBox(body, "当票_" + cb.Id, unlocked ? new Color(0.16f, 0.08f, 0.24f, 0.95f) : MetalDark, false);
                Place(slip, col * 296, 38 + rw * 38, 288, 32);
                Border(slip, unlocked ? Purple : new Color(Cyan.r, Cyan.g, Cyan.b, 0.35f));
                string txt = unlocked
                    ? HextechLoc.T($"★【已补全】{cb.NameZh}", $"★ [SEALED] {cb.NameEn}")
                    : HextechLoc.T($"残缺当票：{cluesZh[cIdx]}", $"Torn Slip: {cluesEn[cIdx]}");
                Label(slip, txt, 11, unlocked ? Purple : Muted, 8, 6, 272, 20);
            }

            RectTransform listRoot = MakeRect(body, "图鉴容器");
            Stretch(listRoot, 0, 118, 0, 0);
            RectTransform content = MakeScroll(listRoot, "图鉴滚动");
            int row = 0;
            for (int i = 0; i < all.Count; i++)
            {
                HextechCard card = all[i];
                if (card == null) continue;
                bool owned = state != null && state.Has(card.Id);
                bool disc = owned || HextechCodexStore.IsDiscovered(card.Id);
                bool disabled = HextechBalanceConfig.Current.IsDisabled(card.Id);
                RectTransform frame = MakeBox(content, "图鉴_" + card.Id, owned ? new Color(0.11f, 0.16f, 0.22f, 0.98f) : MetalDark, false);
                frame.anchorMin = new Vector2(0, 1);
                frame.anchorMax = new Vector2(1, 1);
                frame.pivot = new Vector2(0.5f, 1);
                frame.anchoredPosition = new Vector2(0, -row * 96);
                frame.sizeDelta = new Vector2(-16, 86);
                Color q = disabled ? Muted : QualityColor(card);
                Border(frame, owned ? q : new Color(q.r * 0.45f, q.g * 0.45f, q.b * 0.45f, 0.7f));
                string tag = owned ? HextechLoc.T("【本局已拥有】", "[OWNED]")
                    : (disc ? HextechLoc.T("【已点亮】", "[SEEN]") : HextechLoc.T("【未发现】", "[???]"));
                Label(frame, $"{HextechLoc.CardName(card)}  {tag}", 17, owned ? q : (disc ? Ink : Muted), 16, 8, 560, 26);
                Text meta = Label(frame, $"{HextechLoc.CardCategory(card)} · {QualityLabel(card)}", 12, q, 580, 10, 300, 22);
                meta.alignment = TextAnchor.MiddleRight;
                Text desc = Label(frame, HextechLoc.CardDesc(card), 14, Muted, 16, 38, 860, 40);
                desc.resizeTextForBestFit = true;
                desc.resizeTextMinSize = 11;
                desc.resizeTextMaxSize = 14;
                row++;
            }
            content.sizeDelta = new Vector2(0, row * 96);
        }

        private void RenderPandora(bool unlocked)
        {
            Label(body, HextechLoc.T("潘多拉的当铺 · 4×3 专属突变物品柜", "Pandora's Pawnshop · 4×3 Mutation Cabinet"), 24, unlocked ? Purple : Muted, 22, 6, 840, 40);
            Label(body, unlocked
                ? HextechLoc.T("直接打开游戏原生像素物品柜，用鼠标把仓库里的物品拖进去即可！每夜打烊自动质变柜内第 1 件物品。",
                    "Open the native 4×3 cabinet window and drag any item inside! The first item mutates every night at close.")
                : HextechLoc.T("在海克斯三选一中获得「[彩] 潘多拉的当铺」后解锁此专属物品柜。",
                    "Unlock this dedicated cabinet by choosing [Prismatic] Pandora's Pawnshop."), 15, Muted, 22, 48, 860, 42);

            // 左侧 4x3 像素柜视觉预览 + 打开原生拖拽柜主按钮
            RectTransform leftCard = MakeBox(body, "潘多拉主卡片", Surface, false);
            Place(leftCard, 22, 100, 410, 330);
            Border(leftCard, unlocked ? Purple : Muted);

            RectTransform slot = MakeBox(leftCard, "潘多拉格", MetalDark, false);
            Place(slot, 61, 20, 288, 180);
            Border(slot, unlocked ? Purple : Muted);
            for (int x = 1; x < 4; x++)
                Place(MakeBox(slot, "竖线", new Color(0.45f, 0.32f, 0.65f, 0.45f), false), x * 72, 0, 2, 180);
            for (int y = 1; y < 3; y++)
                Place(MakeBox(slot, "横线", new Color(0.45f, 0.32f, 0.65f, 0.45f), false), 0, y * 60, 288, 2);
            Label(slot, unlocked ? HextechLoc.T("4 × 3 原生拖拽柜\n（不占背包空间）", "4 × 3 Native Cabinet\n(Extra Storage)") : HextechLoc.T("尚未解锁", "LOCKED"),
                18, unlocked ? Purple : Muted, 10, 56, 268, 72).alignment = TextAnchor.MiddleCenter;

            Button openCabinet = MakeButton(leftCard, "打开原生柜", HextechLoc.T("▶ 打开 4×3 潘多拉物品柜（直接拖拽）", "▶ Open 4×3 Pandora Cabinet"), delegate
            {
                if (mainPanel != null) mainPanel.gameObject.SetActive(false);
                if (backdrop != null) backdrop.gameObject.SetActive(false);
                PandoraSystem.OpenCabinetWindow();
            }, unlocked ? Purple : Muted);
            Place(openCabinet.GetComponent<RectTransform>(), 24, 218, 362, 52);
            openCabinet.interactable = unlocked;

            Button withdraw = MakeButton(leftCard, "取回物品", HextechLoc.T("一键取回首件到仓库", "Withdraw First Item to Storage"), delegate
            {
                Dispatch(delegate { if (PandoraWithdrawRequested != null) PandoraWithdrawRequested(); });
            }, Cyan);
            Place(withdraw.GetComponent<RectTransform>(), 24, 278, 362, 36);
            withdraw.interactable = unlocked && PandoraWithdrawRequested != null;

            // 右侧状态与质变概率面板
            RectTransform rightCard = MakeBox(body, "潘多拉状态卡", Surface, false);
            Place(rightCard, 452, 100, 430, 330);
            Border(rightCard, Cyan);
            Label(rightCard, HextechLoc.T("当前突变柜状态", "Cabinet Status"), 18, Cyan, 18, 14, 394, 30);
            string state = PandoraStatusProvider == null ? GetDefaultPandoraStatus() : PandoraStatusProvider();
            Text statusBox = Label(rightCard, state, 15, Ink, 18, 48, 394, 118);
            statusBox.resizeTextForBestFit = true;
            statusBox.resizeTextMinSize = 13;
            statusBox.resizeTextMaxSize = 16;

            Place(MakeBox(rightCard, "分割", new Color(0.18f, 0.92f, 0.88f, 0.25f), false), 18, 174, 394, 2);
            bool gamblerSyn = HextechSynergy.IsActive("syn_gambler");
            Label(rightCard, gamblerSyn ? HextechLoc.T("每夜打烊质变概率（深空赌神已加成！）", "Nightly Odds (Gambler Boosted!)") : HextechLoc.T("每夜打烊质变概率分布", "Nightly Mutation Odds"), 15, Amber, 18, 186, 394, 26);
            Label(rightCard, gamblerSyn ? HextechLoc.T("• 25% 大爆：质变为 2.0x ~ 3.0x 高阶稀有品", "• 25% Jackpot: 2.0x ~ 3.0x rare item") : HextechLoc.T("• 20% 大爆：质变为 2.0x ~ 3.0x 高阶稀有品", "• 20% Jackpot: 2.0x ~ 3.0x rare item"), 14, Purple, 20, 218, 392, 24);
            Label(rightCard, gamblerSyn ? HextechLoc.T("• 45% 小赚：质变为 1.2x ~ 1.8x 进阶物品", "• 45% Gain: 1.2x ~ 1.8x upgraded item") : HextechLoc.T("• 50% 小赚：质变为 1.2x ~ 1.8x 进阶物品", "• 50% Gain: 1.2x ~ 1.8x upgraded item"), 14, Cyan, 20, 244, 392, 24);
            Label(rightCard, HextechLoc.T("• 20% 小亏：变为 0.6x ~ 0.9x 普通物品", "• 20% Loss: 0.6x ~ 0.9x lower item"), 14, Amber, 20, 270, 392, 24);
            Label(rightCard, HextechLoc.T("• 10% 废铁：变为废料（可配合废料炼金回收）", "• 10% Scrap: turns into scrap (salvageable)"), 14, Muted, 20, 296, 392, 24);
        }

        private void RenderSettings()
        {
            Label(body, HextechLoc.T("强化符文设置", "Augment Settings"), 25, Cyan, 20, 6, 850, 38);
            Label(body, HextechLoc.T("设置会自动保存。快捷键：", "Settings save automatically. Hotkey: ") + owner.Settings.Hotkey.Value, 14, Muted, 22, 48, 850, 26);
            Label(body, HextechLoc.T("触发周期", "Offer Interval"), 19, Ink, 22, 92, 230, 32);
            Label(body, HextechLoc.T("每隔几天获得新一轮三选一", "Days between Hextech offers"), 13, Muted, 23, 126, 420, 24);
            int interval = owner.Settings.TriggerIntervalDays.Value;
            for (int i = 5; i <= 7; i++)
            {
                int value = i;
                Button button = MakeButton(body, "周期_" + i, i + HextechLoc.T(" 天", " d"), delegate
                {
                    owner.Settings.TriggerIntervalDays.Set(value);
                    panelFingerprint = null;
                    RefreshPanel();
                }, interval == i ? Cyan : Muted);
                Place(button.GetComponent<RectTransform>(), 470 + (i - 5) * 124, 96, 110, 40);
            }
            Label(body, HextechLoc.T("单局上限", "Max Per Run"), 19, Ink, 22, 178, 300, 32);
            Label(body, HextechLoc.T("上位替代与混沌不额外占格", "Upgrades & Chaos ignore cap"), 13, Muted, 23, 212, 420, 24);
            int limit = owner.Settings.MaxAugments.Value;
            for (int i = 6; i <= 8; i++)
            {
                int value = i;
                Button button = MakeButton(body, "上限_" + i, i + HextechLoc.T(" 个", ""), delegate
                {
                    owner.Settings.MaxAugments.Set(value);
                    panelFingerprint = null;
                    RefreshPanel();
                }, limit == i ? Cyan : Muted);
                Place(button.GetComponent<RectTransform>(), 470 + (i - 6) * 124, 182, 110, 40);
            }
            Label(body, HextechLoc.T("无限叠加", "Infinite Stacking"), 19, Ink, 22, 264, 300, 32);
            Label(body, HextechLoc.T("开启后可突破单局上限继续抽取", "Allow augments beyond max limit"), 13, Muted, 23, 298, 420, 24);
            bool infinite = owner.Settings.AllowInfiniteAugments.Value;
            Button toggle = MakeButton(body, "无限叠加开关", infinite ? HextechLoc.T("已开启  ●", "ON  ●") : HextechLoc.T("已关闭  ○", "OFF  ○"), delegate
            {
                owner.Settings.AllowInfiniteAugments.Set(!owner.Settings.AllowInfiniteAugments.Value);
                panelFingerprint = null;
                RefreshPanel();
            }, infinite ? Cyan : Muted);
            Place(toggle.GetComponent<RectTransform>(), 470, 268, 358, 40);

            Label(body, HextechLoc.T("开局奇遇 & 房东海克斯", "Portals & Landlord Augments"), 18, Ink, 22, 336, 360, 30);
            bool portalOn = owner.Settings.EnableOpeningPortal.Value;
            Button portalBtn = MakeButton(body, "奇遇开关", portalOn ? HextechLoc.T("开局奇遇：开 ●", "Portals: ON ●") : HextechLoc.T("开局奇遇：关 ○", "Portals: OFF ○"), delegate
            {
                owner.Settings.EnableOpeningPortal.Set(!owner.Settings.EnableOpeningPortal.Value);
                panelFingerprint = null;
                RefreshPanel();
            }, portalOn ? Cyan : Muted);
            Place(portalBtn.GetComponent<RectTransform>(), 470, 334, 174, 36);

            bool landlordOn = owner.Settings.EnableLandlordAugments.Value;
            Button llBtn = MakeButton(body, "房东开关", landlordOn ? HextechLoc.T("房东海克斯：开 ●", "Landlord: ON ●") : HextechLoc.T("房东海克斯：关 ○", "Landlord: OFF ○"), delegate
            {
                owner.Settings.EnableLandlordAugments.Set(!owner.Settings.EnableLandlordAugments.Value);
                panelFingerprint = null;
                RefreshPanel();
            }, landlordOn ? Amber : Muted);
            Place(llBtn.GetComponent<RectTransform>(), 654, 334, 174, 36);

            Label(body, HextechLoc.T("互动奇遇 & 迷你 HUD", "Story Events & Mini-HUD"), 18, Ink, 22, 384, 360, 30);
            bool storyOn = owner.Settings.EnableStoryEvents.Value;
            Button storyBtn = MakeButton(body, "事件开关", storyOn ? HextechLoc.T("奇遇事件：开 ●", "Events: ON ●") : HextechLoc.T("奇遇事件：关 ○", "Events: OFF ○"), delegate
            {
                owner.Settings.EnableStoryEvents.Set(!owner.Settings.EnableStoryEvents.Value);
                panelFingerprint = null;
                RefreshPanel();
            }, storyOn ? Cyan : Muted);
            Place(storyBtn.GetComponent<RectTransform>(), 470, 382, 174, 36);

            bool hudOn = owner.Settings.ShowMiniHud.Value;
            Button hudBtn = MakeButton(body, "HUD开关", hudOn ? HextechLoc.T("脉搏HUD：开 ●", "Mini-HUD: ON ●") : HextechLoc.T("脉搏HUD：关 ○", "Mini-HUD: OFF ○"), delegate
            {
                owner.Settings.ShowMiniHud.Set(!owner.Settings.ShowMiniHud.Value);
                RefreshMiniHud();
                panelFingerprint = null;
                RefreshPanel();
            }, hudOn ? HexBlue : Muted);
            Place(hudBtn.GetComponent<RectTransform>(), 654, 382, 174, 36);

            Button resetHudBtn = MakeButton(body, "复位HUD", HextechLoc.T("复位HUD位置", "Reset HUD Pos"), delegate
            {
                HextechState st = HextechState.Current;
                if (st != null)
                {
                    st.MiniHudCustomPos = false;
                    st.MiniHudX = 0.985f;
                    st.MiniHudY = 0.21f;
                    st.Save();
                }
                ApplyMiniHudPosition(st);
                ShowToast(HextechLoc.T("脉搏 HUD 已复位", "Mini-HUD Reset"),
                    HextechLoc.T("已恢复到右侧安全区（可随时按住自由拖动）", "Restored to bottom-right safe area (draggable anytime)."), HexBlue);
            }, Cyan);
            Place(resetHudBtn.GetComponent<RectTransform>(), 470, 44, 154, 32);

            Label(body, HextechLoc.T("音效与实时播报", "SFX & Trigger Toasts"), 18, Ink, 22, 432, 320, 30);
            bool sfxOn = owner.Settings.EnableSoundEffects.Value;
            Button sfxBtn = MakeButton(body, "音效开关", sfxOn ? HextechLoc.T("音效：开 ●", "SFX: ON ●") : HextechLoc.T("音效：关 ○", "SFX: OFF ○"), delegate
            {
                owner.Settings.EnableSoundEffects.Set(!owner.Settings.EnableSoundEffects.Value);
                if (owner.Settings.EnableSoundEffects.Value) HextechAudio.Play(HextechSfx.CardSelect);
                panelFingerprint = null;
                RefreshPanel();
            }, sfxOn ? Cyan : Muted);
            Place(sfxBtn.GetComponent<RectTransform>(), 470, 430, 174, 36);

            bool toastOn = owner.Settings.EnableToastNotifications.Value;
            Button toastBtn = MakeButton(body, "播报开关", toastOn ? HextechLoc.T("播报：开 ●", "Toast: ON ●") : HextechLoc.T("播报：关 ○", "Toast: OFF ○"), delegate
            {
                owner.Settings.EnableToastNotifications.Set(!owner.Settings.EnableToastNotifications.Value);
                panelFingerprint = null;
                RefreshPanel();
            }, toastOn ? Cyan : Muted);
            Place(toastBtn.GetComponent<RectTransform>(), 654, 430, 174, 36);

            Button notesBtn = MakeButton(body, "更新日志", HextechLoc.T($"查看 v{HextechWhatsNew.CurrentVersion} 更新公告", $"v{HextechWhatsNew.CurrentVersion} Notes"), delegate
            {
                if (mainPanel != null) mainPanel.gameObject.SetActive(false);
                ShowWhatsNewPopup();
            }, Amber);
            Place(notesBtn.GetComponent<RectTransform>(), 634, 44, 194, 32);
        }

        public void ShowWhatsNewPopup()
        {
            Guard(delegate
            {
                if (canvasRect == null) return;
                if (whatsNewPanel != null) Destroy(whatsNewPanel.gameObject);
                whatsNewPanel = MakePixelBox(canvasRect, "更新公告", Color.white, true, HextechPixelArt.PanelFrame);
                Center(whatsNewPanel, 640, 480);
                Border(whatsNewPanel, Amber);
                Place(MakeBox(whatsNewPanel, "顶条", Amber, false), 0, 0, 640, 3);

                Text title = Label(whatsNewPanel, HextechWhatsNew.GetTitle(), 22, Amber, 22, 16, 596, 36);
                title.alignment = TextAnchor.MiddleCenter;

                RectTransform scrollWrap = MakeBox(whatsNewPanel, "公告底", MetalDark, false);
                Place(scrollWrap, 24, 62, 592, 344);
                Border(scrollWrap, new Color(Cyan.r, Cyan.g, Cyan.b, 0.45f));
                Text bodyTxt = Label(scrollWrap, HextechWhatsNew.GetBody(), 14, Ink, 16, 12, 560, 320);
                bodyTxt.alignment = TextAnchor.UpperLeft;
                bodyTxt.resizeTextForBestFit = true;
                bodyTxt.resizeTextMinSize = 11;
                bodyTxt.resizeTextMaxSize = 14;

                Button okBtn = MakeButton(whatsNewPanel, "知道了", HextechLoc.T("知道了，不再提示此版本", "Got it, don't show again"), delegate
                {
                    HextechWhatsNew.MarkCurrentVersionSeen();
                    if (whatsNewPanel != null) { Destroy(whatsNewPanel.gameObject); whatsNewPanel = null; }
                    if (backdrop != null && (mainPanel == null || !mainPanel.gameObject.activeSelf) && (offerPanel == null || !offerPanel.gameObject.activeSelf))
                        backdrop.gameObject.SetActive(false);
                }, Cyan);
                Place(okBtn.GetComponent<RectTransform>(), 170, 420, 300, 42);

                if (backdrop != null) { backdrop.gameObject.SetActive(true); backdrop.SetAsLastSibling(); }
                whatsNewPanel.SetAsLastSibling();
                HextechAudio.Play(HextechSfx.OfferOpen);
            });
        }

        private string GetPanelFingerprint(bool pandora)
        {
            HextechState st = HextechState.Current;
            StringBuilder key = new StringBuilder().Append(currentTab).Append(':').Append(pandora).Append(':').Append(HextechLoc.IsChinese);
            if (currentTab == 0)
            {
                if (st != null)
                {
                    key.Append('|').Append(st.PortalId).Append('|').Append(st.ActiveEmblemCategory)
                       .Append('|').Append(st.MirroredAugmentId).Append('|').Append(st.LedgerInsightPoints)
                       .Append('|').Append(st.AnvilStacks).Append('|').Append(st.ReforgesLeft)
                       .Append('|').Append(st.PendingDeliveryIds == null ? 0 : st.PendingDeliveryIds.Count);
                    if (st.QuestProgress != null)
                        for (int i = 0; i < st.QuestProgress.Count; i++)
                            key.Append(',').Append(st.QuestProgress[i].AugmentId).Append(':').Append(st.QuestProgress[i].Progress).Append(':').Append(st.QuestProgress[i].Awakened);
                    if (st.Stats != null)
                        for (int i = 0; i < st.Stats.Count; i++)
                            key.Append(';').Append(st.Stats[i].AugmentId).Append(':').Append(st.Stats[i].Triggers).Append(':').Append(st.Stats[i].CashEarned);
                }
                key.Append('|').Append(HextechItems.CountOwnedItem(HextechItems.RerollCoin))
                   .Append('/').Append(HextechItems.CountOwnedItem(HextechItems.ReforgeChip))
                   .Append('/').Append(HextechItems.CountOwnedItem(HextechItems.PardonPass))
                   .Append('/').Append(HextechItems.CountOwnedItem(HextechItems.StatAnvil))
                   .Append('/').Append(HextechItems.CountOwnedItem(HextechItems.PrismCube));
                IList<HextechCard> cards = GetSelectedCards();
                if (cards != null)
                    foreach (HextechCard card in cards)
                        if (card != null) key.Append('|').Append(card.Id);
            }
            else if (currentTab == 1)
            {
                if (st != null)
                {
                    key.Append('|').Append(st.WeekIndex).Append('|').Append(st.WeeklyTradeCount)
                       .Append('|').Append(st.WeeklyBonusCash).Append('|').Append(st.WeeklyCritCount)
                       .Append('|').Append(st.WeeklyPandoraJackpots).Append('|').Append(st.WeeklyAirdrops)
                       .Append('|').Append(st.LandlordAugmentId).Append('|').Append(st.LandlordDowngraded).Append('|').Append(st.LandlordTorn)
                       .Append('|').Append(HextechLandlord.IsEnabled()).Append('|').Append(HextechLandlord.IsImmuneBySynergy(st))
                       .Append('|').Append(st.WeeklyReports == null ? 0 : st.WeeklyReports.Count);
                    if (st.WeeklyChallenges != null)
                        for (int i = 0; i < st.WeeklyChallenges.Count; i++)
                            key.Append(',').Append(st.WeeklyChallenges[i].DefinitionId).Append(':').Append(st.WeeklyChallenges[i].Progress).Append(':').Append(st.WeeklyChallenges[i].Completed).Append(':').Append(st.WeeklyChallenges[i].RewardGranted);
                    if (st.FactionCommissions != null)
                        for (int i = 0; i < st.FactionCommissions.Count; i++)
                            key.Append(';').Append(st.FactionCommissions[i].FactionKey).Append(':').Append(st.FactionCommissions[i].Progress).Append(':').Append(st.FactionCommissions[i].Completed).Append(':').Append(st.FactionCommissions[i].RewardGranted);
                    key.Append('|').Append(HextechWeeklyContracts.CountUnclaimedRewards(st));
                }
            }
            else if (currentTab == 2)
            {
                int cash = PlayerStore.HasInstance ? PlayerStore.Instance.playerCash : 0;
                key.Append('|').Append(cash);
                if (st != null)
                {
                    key.Append('|').Append(st.ActiveMarketEvent).Append('|').Append(st.MerchantAvailable)
                       .Append('|').Append(st.ActiveEmblemCategory).Append('|').Append(st.LeaseBridgeAmount)
                       .Append('|').Append(st.LeaseSignedDay).Append('|').Append(st.Has("prismatic_floating_lease"))
                       .Append('|').Append(st.AuctionActive).Append('|').Append(st.AuctionLotType).Append('|').Append(st.AuctionCurrentBid).Append('|').Append(st.NextAuctionDay)
                       .Append('|').Append(st.ShopRankTier).Append('|').Append(st.TotalTradesLifetime).Append('|').Append(st.TotalRevenueLifetime)
                       .Append('|').Append(st.DevilLoanDebt);
                    if (st.MerchantStockBought != null)
                        for (int i = 0; i < st.MerchantStockBought.Count; i++)
                            key.Append(',').Append(st.MerchantStockBought[i]);
                }
                for (int i = 0; i < HextechMarketEvents.Recipes.Length; i++)
                    key.Append(':').Append(HextechMarketEvents.CanCraft(HextechMarketEvents.Recipes[i]));
            }
            else if (currentTab == 3)
            {
                key.Append('|').Append(PandoraStatusProvider == null ? GetDefaultPandoraStatus() : PandoraStatusProvider())
                   .Append('|').Append(PandoraWithdrawRequested != null)
                   .Append('|').Append(HextechSynergy.IsActive("syn_gambler"));
            }
            else if (currentTab == 4)
            {
                key.Append('|').Append(HextechCodexStore.DiscoveredCount())
                   .Append('|').Append(HextechCodexStore.AchievementCount());
                if (st != null)
                {
                    key.Append('|').Append(st.SelectedIds == null ? 0 : st.SelectedIds.Count)
                       .Append('|').Append(st.NotifiedCombos == null ? 0 : st.NotifiedCombos.Count);
                }
            }
            else
            {
                key.Append('|').Append(owner.Settings.TriggerIntervalDays.Value)
                   .Append(':').Append(owner.Settings.MaxAugments.Value)
                   .Append(':').Append(owner.Settings.AllowInfiniteAugments.Value)
                   .Append(':').Append(owner.Settings.EnableOpeningPortal.Value)
                   .Append(':').Append(owner.Settings.EnableLandlordAugments.Value)
                   .Append(':').Append(owner.Settings.EnableStoryEvents.Value)
                   .Append(':').Append(owner.Settings.ShowMiniHud.Value)
                   .Append(':').Append(owner.Settings.EnableSoundEffects.Value)
                   .Append(':').Append(owner.Settings.EnableToastNotifications.Value)
                   .Append(':').Append(owner.Settings.Hotkey.Value);
            }
            return key.ToString();
        }

        private IList<HextechCard> GetSelectedCards()
        {
            if (SelectedCardsProvider != null) return SelectedCardsProvider();
            List<HextechCard> cards = new List<HextechCard>();
            HextechState state = HextechState.Current;
            if (state == null || state.SelectedIds == null) return cards;
            foreach (string id in state.SelectedIds)
            {
                HextechCard card = AugmentCatalog.Get(id);
                if (card != null) cards.Add(card);
            }
            return cards;
        }

        private bool IsPandoraUnlocked()
        {
            if (PandoraUnlockedProvider != null) return PandoraUnlockedProvider();
            HextechState state = HextechState.Current;
            return state != null && state.SelectedIds != null && state.SelectedIds.Contains("prismatic_pandora_pawn");
        }

        private string GetDefaultStatus()
        {
            HextechState state = HextechState.Current;
            if (state == null) return "海克斯增幅 · 等待载入店铺";
            int count = state.SelectedIds == null ? 0 : state.SelectedIds.Count;
            string luck = state.ScavengerLuck > 0 ? "  |  今日拾荒好运 +" + state.ScavengerLuck + "%" : "";
            string allIn = state.AllInDaysRemaining > 0 ? "  |  豪赌保护费剩余 " + state.AllInDaysRemaining + " 天" : "";
            string log = string.IsNullOrEmpty(state.PandoraLog) ? "" : "\n潘多拉：" + state.PandoraLog;
            return "已选 " + count + " 个增幅" + luck + allIn + log;
        }

        private string GetDefaultPandoraStatus()
        {
            HextechState state = HextechState.Current;
            if (state == null) return "等待载入店铺。";
            string held = string.IsNullOrEmpty(state.PandoraItemJson) ? "保管槽当前为空。" : "已托管一件物品。";
            return held + "\n\n" + (string.IsNullOrEmpty(state.PandoraLog)
                ? "每日打烊时突变，次日可取回。" : state.PandoraLog);
        }

        private void SyncAppearance()
        {
            if (owner == null) return;
            float scale = owner.Settings.UiScale.Value;
            bool show = owner.Settings.ShowFloatingButton.Value;
            float x = owner.Settings.ButtonX.Value;
            float y = owner.Settings.ButtonY.Value;
            string key = scale + ":" + show + ":" + x + ":" + y;
            if (key == appearanceFingerprint) return;
            appearanceFingerprint = key;
            SetAppearance(scale, show, new Vector2(x, y));
        }

        private void SyncFallbackEvents()
        {
            if (fallbackEvents == null) return;
            bool hasOther = false;
            foreach (EventSystem events in FindObjectsOfType<EventSystem>())
                if (events != fallbackEvents && events.isActiveAndEnabled) { hasOther = true; break; }
            // If a scene creates its own EventSystem after initialization, yield input ownership.
            fallbackEvents.enabled = !hasOther;
            StandaloneInputModule module = fallbackEvents.GetComponent<StandaloneInputModule>();
            if (module != null) module.enabled = !hasOther;
        }

        private void SetTabColors(bool pandora)
        {
            HextechState st = HextechState.Current;
            bool hasContractRewards = st != null && HextechWeeklyContracts.CountUnclaimedRewards(st) > 0;
            bool merchant = st != null && st.MerchantAvailable;
            for (int i = 0; i < tabButtons.Count; i++)
            {
                Button button = tabButtons[i];
                Color color = i == currentTab ? Cyan
                    : (i == 1 && hasContractRewards ? Amber
                    : (i == 2 && merchant ? Amber
                    : (i == 3 && pandora ? Purple : Muted)));
                button.GetComponent<Image>().color = i == currentTab ? new Color(0.10f, 0.23f, 0.29f) : Surface;
                button.GetComponentInChildren<Text>().color = color;
            }
        }

        private void ApplyAppearance()
        {
            if (floatingButton != null) floatingButton.gameObject.SetActive(floatingVisible);
            if (floatingButton != null) floatingButton.localScale = Vector3.one * appearanceScale;
            FitPanels();
        }

        private void FitPanels()
        {
            if (canvasRect == null) return;
            Vector2 size = canvasRect.rect.size;
            if (size.x <= 0 || size.y <= 0) return;
            if (mainPanel != null)
            {
                float scale = Mathf.Min(appearanceScale, (size.x - 40) / 940f, (size.y - 40) / 680f);
                mainPanel.localScale = Vector3.one * Mathf.Max(0.1f, scale);
            }
            if (offerPanel != null)
            {
                float baseScale = Mathf.Min(appearanceScale, (size.x - 40) / 1040f, (size.y - 40) / 620f);
                float anim = 1f;
                if (offerPanel.gameObject.activeSelf && Time.unscaledTime - offerAnimStart < 0.20f)
                {
                    float u = Mathf.Clamp01((Time.unscaledTime - offerAnimStart) / 0.20f);
                    anim = Mathf.Lerp(0.86f, 1f, 1f - (1f - u) * (1f - u));
                }
                offerPanel.localScale = Vector3.one * Mathf.Max(0.1f, baseScale * anim);
            }
        }

        private void ClampFloatingButton()
        {
            if (floatingButton == null || canvasRect == null) return;
            Vector2 size = canvasRect.rect.size;
            Vector2 position = floatingButton.anchoredPosition;
            Vector2 anchor = floatingButton.anchorMin;
            float margin = 36 * appearanceScale;
            position.x = Mathf.Clamp(position.x, margin - size.x * anchor.x, size.x * (1 - anchor.x) - margin);
            position.y = Mathf.Clamp(position.y, margin - size.y * anchor.y, size.y * (1 - anchor.y) - margin);
            floatingButton.anchoredPosition = position;
        }

        private void Dispatch(Action callback)
        {
            if (dispatching || owner == null) return;
            dispatching = true;
            try
            {
                foreach (Button button in offerButtons) if (button != null) button.interactable = false;
                callback();
                panelFingerprint = null;
                RefreshPanel();
            }
            finally
            {
                dispatching = false;
                foreach (Button button in offerButtons) if (button != null) button.interactable = true;
            }
        }

        private void Guard(Action action)
        {
            try { action(); }
            catch (Exception ex)
            {
                if (Time.unscaledTime - lastWarning < 5f) return;
                lastWarning = Time.unscaledTime;
                Debug.LogWarning("[DeepSpaceHextech] UI: " + ex.GetType().Name + ": " + ex.Message);
            }
        }

        private RectTransform MakeRect(Transform parent, string name)
        {
            GameObject obj = new GameObject(name, typeof(RectTransform));
            obj.transform.SetParent(parent, false);
            return obj.GetComponent<RectTransform>();
        }

        private RectTransform MakePixelBox(Transform parent, string name, Color color, bool blockRaycasts, Sprite frameSprite)
        {
            RectTransform rect = MakeRect(parent, name);
            Image image = rect.gameObject.AddComponent<Image>();
            image.sprite = frameSprite;
            image.type = frameSprite != null ? Image.Type.Sliced : Image.Type.Simple;
            image.color = color;
            image.raycastTarget = blockRaycasts;
            return rect;
        }

        private RectTransform MakeBox(Transform parent, string name, Color color, bool blockRaycasts)
        {
            RectTransform rect = MakeRect(parent, name);
            Image image = rect.gameObject.AddComponent<Image>();
            image.color = color;
            image.raycastTarget = blockRaycasts;
            return rect;
        }

        private Text Label(Transform parent, string value, int size, Color color, float x, float y, float width, float height)
        {
            RectTransform rect = MakeRect(parent, "文字");
            Place(rect, x, y, width, height);
            Text text = rect.gameObject.AddComponent<Text>();
            text.font = font;
            text.text = value ?? "";
            text.fontSize = size;
            text.color = color;
            text.alignment = TextAnchor.UpperLeft;
            text.horizontalOverflow = HorizontalWrapMode.Wrap;
            text.verticalOverflow = VerticalWrapMode.Truncate;
            text.supportRichText = false;
            text.raycastTarget = false;
            return text;
        }

        private Button MakeButton(Transform parent, string name, string value, Action callback, Color accent)
        {
            RectTransform rect = MakePixelBox(parent, name, new Color(Surface.r * 1.15f, Surface.g * 1.15f, Surface.b * 1.18f, 0.99f), true, HextechPixelArt.ButtonFrame);
            Button button = rect.gameObject.AddComponent<Button>();
            ColorBlock colors = button.colors;
            colors.normalColor = Color.white;
            colors.highlightedColor = Color.Lerp(Color.white, accent, 0.28f);
            colors.pressedColor = Color.Lerp(Color.gray, accent, 0.45f);
            colors.disabledColor = new Color(0.45f, 0.48f, 0.54f, 0.55f);
            button.colors = colors;
            Navigation navigation = button.navigation;
            navigation.mode = Navigation.Mode.None;
            button.navigation = navigation;
            Border(rect, accent);
            Text text = Label(rect, value, 16, accent, 0, 0, 0, 0);
            Stretch(text.GetComponent<RectTransform>(), 8, 4, 8, 6);
            text.alignment = TextAnchor.MiddleCenter;
            button.onClick.AddListener(delegate { Guard(callback); });
            return button;
        }

        private void Border(RectTransform parent, Color color)
        {
            // LOL 精致双层金属细边（外层 1.5px 亮边 + 内缩 4px 微弱装饰线）
            Color inner = new Color(color.r, color.g, color.b, 0.25f);
            RectTransform top = MakeBox(parent, "上边", color, false);
            top.anchorMin = new Vector2(0, 1); top.anchorMax = Vector2.one;
            top.pivot = new Vector2(0.5f, 1); top.sizeDelta = new Vector2(0, 1.5f);
            RectTransform bottom = MakeBox(parent, "下边", color, false);
            bottom.anchorMin = Vector2.zero; bottom.anchorMax = new Vector2(1, 0);
            bottom.pivot = new Vector2(0.5f, 0); bottom.sizeDelta = new Vector2(0, 1.5f);
            RectTransform left = MakeBox(parent, "左边", color, false);
            left.anchorMin = Vector2.zero; left.anchorMax = new Vector2(0, 1);
            left.pivot = new Vector2(0, 0.5f); left.sizeDelta = new Vector2(1.5f, 0);
            RectTransform right = MakeBox(parent, "右边", color, false);
            right.anchorMin = new Vector2(1, 0); right.anchorMax = Vector2.one;
            right.pivot = new Vector2(1, 0.5f); right.sizeDelta = new Vector2(1.5f, 0);

            RectTransform inTop = MakeBox(parent, "内线", inner, false);
            inTop.anchorMin = new Vector2(0, 1); inTop.anchorMax = Vector2.one;
            inTop.pivot = new Vector2(0.5f, 1); inTop.anchoredPosition = new Vector2(0, -4);
            inTop.sizeDelta = new Vector2(-8, 1);
        }

        private void AddHextechHeader(RectTransform parent, string title, Color accent, float width)
        {
            Text t = Label(parent, title, 24, Ink, 0, 18, width, 34);
            t.alignment = TextAnchor.MiddleCenter;
            Place(MakeBox(parent, "左线", new Color(accent.r, accent.g, accent.b, 0.45f), false), 120, 58, width * 0.5f - 140, 1);
            Place(MakeBox(parent, "右线", new Color(accent.r, accent.g, accent.b, 0.45f), false), width * 0.5f + 20, 58, width * 0.5f - 140, 1);
            RectTransform d = MakeRect(parent, "菱形");
            Place(d, width * 0.5f - 5, 53, 10, 10);
            Image di = d.gameObject.AddComponent<Image>();
            di.sprite = HextechPixelArt.Diamond;
            di.color = accent;
            di.raycastTarget = false;
        }

        private RectTransform MakeScroll(RectTransform parent, string name)
        {
            RectTransform root = MakeRect(parent, name);
            Stretch(root, 0, 0, 0, 0);
            ScrollRect scroll = root.gameObject.AddComponent<ScrollRect>();
            RectTransform viewport = MakeBox(root, "视口", new Color(1, 1, 1, 0.001f), true);
            Stretch(viewport, 0, 0, 0, 0);
            viewport.gameObject.AddComponent<RectMask2D>();
            RectTransform content = MakeRect(viewport, "滚动内容");
            content.anchorMin = new Vector2(0, 1);
            content.anchorMax = Vector2.one;
            content.pivot = new Vector2(0.5f, 1);
            content.anchoredPosition = Vector2.zero;
            content.sizeDelta = Vector2.zero;
            scroll.viewport = viewport;
            scroll.content = content;
            scroll.horizontal = false;
            scroll.vertical = true;
            scroll.movementType = ScrollRect.MovementType.Clamped;
            scroll.scrollSensitivity = 34;
            return content;
        }

        private static void Center(RectTransform rect, float width, float height)
        {
            rect.anchorMin = rect.anchorMax = new Vector2(0.5f, 0.5f);
            rect.pivot = new Vector2(0.5f, 0.5f);
            rect.anchoredPosition = Vector2.zero;
            rect.sizeDelta = new Vector2(width, height);
        }

        private static void Place(RectTransform rect, float x, float y, float width, float height)
        {
            rect.anchorMin = rect.anchorMax = new Vector2(0, 1);
            rect.pivot = new Vector2(0, 1);
            rect.anchoredPosition = new Vector2(x, -y);
            rect.sizeDelta = new Vector2(width, height);
        }

        private static void Stretch(RectTransform rect, float left, float top, float right, float bottom)
        {
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = new Vector2(left, bottom);
            rect.offsetMax = new Vector2(-right, -top);
        }

        private static void ClearChildren(RectTransform parent)
        {
            for (int i = parent.childCount - 1; i >= 0; i--)
            {
                GameObject child = parent.GetChild(i).gameObject;
                child.SetActive(false);
                Destroy(child);
            }
        }

        private static string QualityKey(HextechCard card)
        {
            return Convert.ToString(card.Quality).ToLowerInvariant();
        }

        private static Color QualityColor(HextechCard card)
        {
            string key = QualityKey(card);
            if (key.Contains("prism") || key.Contains("彩")) return Purple;
            if (key.Contains("gold") || key.Contains("金")) return new Color(1f, 0.77f, 0.28f);
            return new Color(0.70f, 0.84f, 0.93f);
        }

        private static string QualityLabel(HextechCard card)
        {
            string key = QualityKey(card);
            if (key.Contains("prism") || key.Contains("彩")) return HextechLoc.T("棱彩阶", "PRISMATIC");
            if (key.Contains("gold") || key.Contains("金")) return HextechLoc.T("黄金阶", "GOLD");
            return HextechLoc.T("白银阶", "SILVER");
        }

        private static Texture2D GenerateHaiIcon()
        {
            const int size = 48;
            Texture2D texture = new Texture2D(size, size, TextureFormat.RGBA32, false);
            texture.name = "DeepSpaceHextech.Hai";
            texture.filterMode = FilterMode.Point;
            texture.wrapMode = TextureWrapMode.Clamp;
            Color[] pixels = new Color[size * size];
            for (int y = 0; y < size; y++)
                for (int x = 0; x < size; x++)
                {
                    bool border = x < 3 || y < 3 || x >= size - 3 || y >= size - 3;
                    pixels[y * size + x] = border ? Purple : Background;
                    if ((x == 4 || x == 43) && y > 7 && y < 40) pixels[y * size + x] = Cyan;
                }
            // 16x16 hand-drawn matrix for 海, rendered at exactly two pixels per cell.
            string[] glyph =
            {
                "0000000001000000",
                "0100000010000000",
                "0010000011111110",
                "0000000100000000",
                "0000000111111100",
                "1100000100100100",
                "0010000100010100",
                "0000000100000100",
                "0000011111111110",
                "0001000100000100",
                "0010000100100100",
                "0100000100010100",
                "0100000111111110",
                "1000000000000100",
                "0000000000011000",
                "0000000000000000"
            };
            for (int row = 0; row < glyph.Length; row++)
                for (int col = 0; col < glyph[row].Length; col++)
                    if (glyph[row][col] == '1')
                        for (int yy = 0; yy < 2; yy++)
                            for (int xx = 0; xx < 2; xx++)
                                pixels[(8 + (15 - row) * 2 + yy) * size + 8 + col * 2 + xx] = Cyan;
            texture.SetPixels(pixels);
            texture.Apply(false, true);
            return texture;
        }

        private void OnDestroy()
        {
            try
            {
                if (Instance == this) Instance = null;
                if (font != null && ownsFont) Destroy(font);
            }
            catch (Exception) { }
        }
    }

    internal sealed class HextechFloatingDrag : MonoBehaviour, IBeginDragHandler, IDragHandler, IEndDragHandler
    {
        internal Action<Vector2> PositionChanged;
        private RectTransform target;
        private RectTransform bounds;
        private Canvas canvas;
        private bool clampByRect;

        internal void Initialize(RectTransform rect, RectTransform canvasBounds, Canvas ownerCanvas, bool useRectBounds = false)
        {
            target = rect;
            bounds = canvasBounds;
            canvas = ownerCanvas;
            clampByRect = useRectBounds;
        }

        public void OnBeginDrag(PointerEventData eventData)
        {
            try { if (eventData != null) eventData.eligibleForClick = false; }
            catch (Exception) { }
        }

        public void OnDrag(PointerEventData eventData)
        {
            try
            {
                if (target == null || bounds == null || canvas == null || eventData == null) return;
                target.anchoredPosition += eventData.delta / Mathf.Max(0.01f, canvas.scaleFactor);
                Vector2 size = bounds.rect.size;
                Vector2 a = target.anchorMin;
                Vector2 p = target.anchoredPosition;
                if (clampByRect)
                {
                    Vector2 r = target.rect.size;
                    Vector2 pv = target.pivot;
                    float leftExt = r.x * pv.x + 8f;
                    float rightExt = r.x * (1f - pv.x) + 8f;
                    float botExt = r.y * pv.y + 8f;
                    float topExt = r.y * (1f - pv.y) + 8f;
                    p.x = Mathf.Clamp(p.x, leftExt - size.x * a.x, size.x * (1f - a.x) - rightExt);
                    p.y = Mathf.Clamp(p.y, botExt - size.y * a.y, size.y * (1f - a.y) - topExt);
                }
                else
                {
                    float margin = 36 * target.localScale.x;
                    p.x = Mathf.Clamp(p.x, margin - size.x * a.x, size.x * (1 - a.x) - margin);
                    p.y = Mathf.Clamp(p.y, margin - size.y * a.y, size.y * (1 - a.y) - margin);
                }
                target.anchoredPosition = p;
            }
            catch (Exception) { }
        }

        public void OnEndDrag(PointerEventData eventData)
        {
            try
            {
                if (target == null || bounds == null || PositionChanged == null) return;
                Vector2 size = bounds.rect.size;
                if (size.x <= 0 || size.y <= 0) return;
                Vector2 p = target.anchorMin + new Vector2(target.anchoredPosition.x / size.x,
                    target.anchoredPosition.y / size.y);
                PositionChanged(new Vector2(Mathf.Clamp01(p.x), Mathf.Clamp01(p.y)));
            }
            catch (Exception) { }
        }
    }
}
