# Hextech Augments (海克斯强化符文)

**Author / 作者**：汐  
**Version / 版本**：1.0.0  
**Mod ID**：`deepspace.hextech`  
**Requirements / 前置需求**：None! Native Steam Workshop Mod, **Zero BepInEx required**, **Zero sensitive capabilities** (`<Capabilities />`).  
无需任何前置模组！原生支持游戏内置 Mod 加载器与 Steam 创意工坊一键订阅，**零敏感权限警告**。

---

## 中文介绍

为《深空当铺：可能是偷的》（*Probably Stolen*）加入纯正 **LOL 海克斯科技蓝金风格**的肉鸽强化符文系统，让每一局深空经营都充满构筑流派与开盲盒的爽感！

### 核心亮点
- **31 个原创海克斯强化符文**（白银 / 黄金 / 棱彩三阶，覆盖 6 大流派：柜台鉴宝、黑市走私、工业枪匠育种、派系生存、经济赌狗、废土拾荒）。
- **5 大流派羁绊（Synergy）**：同流派凑齐 ≥ 2 张自动激活隐藏协同加成（鉴宝宗师 / 黑市霸主 / 工业巨擘 / 废土拾荒王 / 深空赌神）。
- **原生 4×3 潘多拉突变物品柜**：直接拖拽放入任意物品，不占背包空间！每夜打烊质变 1 件物品（20% 大爆 / 50% 小赚 / 20% 小亏 / 10% 废铁，激活「深空赌神」大爆升至 25%），附带 4 档差异化复古芯片音效！
- **LOL 经典交互体验**：
  - 开局第 1 天 + 每隔 5～7 天（可调）弹出同品质三选一悬浮卡牌；
  - 首次出现每张卡各自免费刷新 1 次；后续 50¢ 起步，按轮递增 +10¢；
  - 右下角常驻金色六边形「海」字核心徽章 + 快捷键 `F8`，内置「已选强化（含单局实时战绩账本）」「潘多拉槽」「符文图鉴」「设置」；
  - 右上角实时触发播报（Toast），支持随时在设置里开关音效与播报；
  - 单局上限 6～8 个，支持勾选「无限叠加」爽局模式。
- **极致多 Mod 兼容 & 自动中英双语**：
  - 全部 Harmony 补丁均采用非破坏性 `Postfix` / `Priority.Low`，不吞其他 Mod 钩子；
  - 存档数据独立写入 `PlayerStore.ModData()["deepspace.hextech.state"]`，完美跟随各存档槽位，开新档自动重置；
  - 跟随游戏语言自动切换中文 / 英文界面。

---

## English Description

Bring the iconic **LOL Hextech Augments** roguelike experience to *Probably Stolen*!

### Features
- **31 Custom Augments** across Silver, Gold, and Prismatic tiers (Appraisal, Black Market, Industry/Gunsmith/Husbandry, Factions, Economy/Gambling, and Scavenging).
- **5 Trait Synergies**: Collect 2+ augments from the same archetype to unlock powerful synergy bonuses (Master Appraiser, Underworld King, Industrial Giant, Wasteland King, High Roller).
- **Native 4x3 Pandora's Pawn Cabinet**: Drag and drop items directly into a dedicated native 4x3 pixel cabinet (doesn't occupy your backpack). Mutates 1 item every night with 4 distinct synthesized audio cues (20% Jackpot / 50% Gain / 20% Loss / 10% Scrap; 25% Jackpot with High Roller synergy).
- **Polished Hextech UI & QOL**:
  - Floating monochromatic 3-card selection on Day 1 and every 5–7 days (configurable);
  - Free per-card reroll on your first offer; subsequent offers start at 50¢ (+10¢ per round with paid rerolls);
  - Draggable hexagonal badge + `F8` panel with Active Augments (live profit/trigger ledger), Pandora Cabinet, Full Codex, and Settings;
  - Live trigger toast banners, synthesized SFX, and optional Infinite Stacking toggle.
- **Multi-Mod Friendly & Zero Capabilities**:
  - 100% non-destructive Harmony patches, isolated `ModData` namespace, native `ModConfig` support, auto CN/EN localization.

---

---

## 截图 / Screenshots

| 创意工坊 Mod 管理器 | 海克斯三选一（首次免费刷新） | 工业流派符文 |
|---|---|---|
| ![Mod manager](media/screenshots/01_mod_manager_preview.jpg) | ![Hextech offer](media/screenshots/02_hextech_offer_free_reroll.jpg) | ![Industry offer](media/screenshots/03_hextech_offer_industry.jpg) |

---

## 从源码构建 / Build from source

需要 .NET SDK，以及本机的 *Probably Stolen* 安装目录。项目通过 MSBuild 属性 `GameDir` 定位游戏程序集（默认 `D:\Steam\steamapps\common\Probably Stolen`，可用 `-p:GameDir=...` 覆盖）：

```powershell
# Mod DLL（输出 bin/Release/netstandard2.1/DeepSpaceHextech.dll）
dotnet build -c Release -p:GameDir="D:\Steam\steamapps\common\Probably Stolen"

# 创意工坊上传工具（可选，net8.0）
dotnet build tools/uploader -c Release -p:GameDir="D:\Steam\steamapps\common\Probably Stolen"
```

## 项目结构 / Repository layout

```text
Core/           符文目录、数值配置、状态、羁绊与本地化
Plugin/         原生 IMod 入口与设置
Systems/        Harmony 补丁（鉴宝 / 黑市 / 工业 / 派系 / 经济 / 拾荒 / 潘多拉柜）
UI/             像素风 UI 与程序化像素图
tools/uploader  Steam 创意工坊上传工具源码
workshop/       manifest.xml（Mod 清单）与 workshop.vdf 模板
media/          预览图与截图
SPEC.md         工程规格
MODLOG.md       开发与逆向记录
```

---
## Credits & Disclosure
- Built for *Probably Stolen* using its native `IMod` / `HarmonyLib` modding API.
- Developed with assistance from AI coding agents (Antigravity / Codex).
- License: MIT
