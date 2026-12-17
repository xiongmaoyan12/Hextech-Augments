using System;
using UnityEngine;

namespace DeepSpaceHextech
{
    public sealed class HextechSettings
    {
        public readonly ConfigEntry<int> TriggerIntervalDays;
        public readonly ConfigEntry<int> MaxAugments;
        public readonly ConfigEntry<bool> AllowInfiniteAugments;
        public readonly ConfigEntry<KeyCode> Hotkey;
        public readonly ConfigEntry<bool> DebugMode;
        public readonly ConfigEntry<bool> ShowFloatingButton;
        public readonly ConfigEntry<float> ButtonX;
        public readonly ConfigEntry<float> ButtonY;
        public readonly ConfigEntry<float> UiScale;
        public readonly ConfigEntry<bool> EnableSoundEffects;
        public readonly ConfigEntry<float> SoundVolume;
        public readonly ConfigEntry<bool> EnableToastNotifications;
        public readonly ConfigEntry<bool> EnableOpeningPortal;
        public readonly ConfigEntry<bool> EnableStoryEvents;
        public readonly ConfigEntry<bool> ShowMiniHud;
        public readonly ConfigEntry<bool> EnableLandlordAugments;

        public HextechSettings(ModConfig config)
        {
            TriggerIntervalDays = config.Define("trigger_interval_days", 5, "Core",
                () => HextechLoc.T("触发周期（天）", "Offer Interval (Days)"), 5, 7);
            MaxAugments = config.Define("max_augments", 8, "Core",
                () => HextechLoc.T("单局上限（个）", "Max Augments Per Run"), 6, 8);
            AllowInfiniteAugments = config.Define("allow_infinite", false, "Core",
                () => HextechLoc.T("允许无限叠加", "Allow Infinite Augments"));
            Hotkey = config.DefineEnum("hotkey", KeyCode.F8, "UI",
                () => HextechLoc.T("面板快捷键", "Panel Hotkey"));
            ShowFloatingButton = config.Define("show_floating_button", true, "UI",
                () => HextechLoc.T("显示悬浮徽章", "Show Floating Hex Badge"));
            ButtonX = config.Define("button_x", 0.955f, "UI",
                () => HextechLoc.T("悬浮徽章 X 坐标", "Badge Position X"), 0f, 1f);
            ButtonY = config.Define("button_y", 0.12f, "UI",
                () => HextechLoc.T("悬浮徽章 Y 坐标", "Badge Position Y"), 0f, 1f);
            UiScale = config.Define("ui_scale", 1f, "UI",
                () => HextechLoc.T("界面缩放", "UI Scale"), 0.75f, 1.5f);
            EnableSoundEffects = config.Define("enable_sfx", true, "Audio",
                () => HextechLoc.T("开启海克斯音效", "Enable Hextech SFX"));
            SoundVolume = config.Define("sfx_volume", 0.55f, "Audio",
                () => HextechLoc.T("音效音量", "SFX Volume"), 0f, 1f);
            EnableToastNotifications = config.Define("enable_toasts", true, "UI",
                () => HextechLoc.T("开启实时触发播报", "Enable Trigger Toasts"));
            EnableOpeningPortal = config.Define("enable_opening_portal", true, "Core",
                () => HextechLoc.T("开启开局空间站奇遇", "Enable Day-1 Station Portals"));
            EnableStoryEvents = config.Define("enable_story_events", true, "Core",
                () => HextechLoc.T("开启空间站互动奇遇事件", "Enable Interactive Story Events"));
            ShowMiniHud = config.Define("show_mini_hud", true, "UI",
                () => HextechLoc.T("显示当票脉搏迷你 HUD", "Show Pawnshop Pulse Mini-HUD"));
            EnableLandlordAugments = config.Define("enable_landlord_augments", true, "Core",
                () => HextechLoc.T("开启房东海克斯（每周对手强化）", "Enable Landlord Augments"));
            DebugMode = config.Define("debug_mode", false, "Debug",
                () => HextechLoc.T("调试模式", "Debug Mode"));
        }
    }
}
