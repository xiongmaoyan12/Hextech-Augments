# Hextech Augments (海克斯强化符文)

**Author / 作者**：汐  
**Version / 版本**：1.1.0  
**GitHub**：https://github.com/xiongmaoyan12/Hextech-Augments  
**Mod ID**：`deepspace.hextech`  
**Requirements / 前置需求**：None! Native Steam Workshop Mod, **Zero BepInEx required**, **Zero sensitive capabilities** (`<Capabilities />`).

---

## v1.1.0 重磅更新亮点
- **5 大开局空间站奇遇（Portals）**：开新档第 1 天选择本局全局奇遇（标准空间站 / 棱彩狂潮 / 黄金年代 / 黑市自由港 / 废土淘金热），可在设置中开关。
- **43 个原创海克斯符文（新增 12 张）+ 全卡中英双语趣味旁白**：
  - **枪匠 & 造子弹新角色专属（4 张）**：`[银] 巧手翻新`、`[金] 军工匠人`、`[金] 弹盒魔术师`（识破率 -35%）、`[彩] 战争之王`（25% 额外掉落弹药/配件）。
  - **LOL 斗魂竞技场（海斗）经典魔改（5 张）**：`[彩] 质变：混沌`（全池纯随机连拿 2 张）、`[彩] 珠光护手`（25% 触发 1.5x 商业暴击）、`[彩] 不祥契约`、`[金] 契约杀手`、`[彩] 财运锻造器`。
  - **高风险整活 & 道具流（3 张）**：`[彩] 恶魔当票`、`[彩] 疯狂科学家`、`[银] 海克斯收藏家`。
- **海克斯重铸系统**：每局 1 次付费重铸（300¢）+ 靠「时空重铸芯片」免费重铸，轻松转流派凑 5 大羁绊！
- **11 件《深空当铺》画风专属像素物品**（5 种功能消耗品 + 6 件展示光环稀世藏品）：海克斯刷新币、时空重铸芯片、黑市豁免令、海克斯属性锻造器、棱彩盲盒魔方，以及 6 件潘多拉大爆专属稀世藏品！
- **100% 中英文双语适配**，无缝兼容 `v1.0.0` 旧存档与多 Mod。

---

## English Highlights (v1.1.0)
- **5 Day-1 Station Portals**: Standard Station, Prismatic Party, Golden Age, Black Market Free Port, and Wasteland Gold Rush.
- **43 Custom Augments with Bilingual Flavor Text**: Includes 4 Gunsmith/Reloading augments, 5 LOL Arena-inspired augments (*Transmute: Chaos*, *Jeweled Gauntlet*, *Ominous Pact*, *Contract Killer*, *Fortune Anvil*), and 3 high-risk augments.
- **Augment Reforging**: 1 paid reforge (300¢) per run plus unlimited free reforges via Chrono Reforge Chips.
- **11 Custom Pixel-Art Hextech Items**: 5 utility consumables + 6 passive-aura rare relics dropped from Pandora's Pawn Jackpots.
- **Zero BepInEx required, Zero sensitive capabilities, 100% CN/EN localization.**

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
Core/           符文目录、数值配置、状态、羁绊、开局奇遇与本地化
Plugin/         原生 IMod 入口与设置
Systems/        Harmony 补丁（鉴宝 / 黑市 / 工业 / 派系 / 经济 / 拾荒 / 潘多拉柜 / 海克斯物品 / v1.1 新符文）
UI/             像素风 UI 与程序化像素图
tools/uploader  Steam 创意工坊上传工具源码
workshop/       manifest.xml（Mod 清单）、Textures/Items 像素物品图与 workshop.vdf 模板
media/          预览图与截图
SPEC.md         工程规格
V1.1_PLAN.md    v1.1 开发计划
MODLOG.md       开发与逆向记录
```

---

## Credits & Disclosure
- Built for *Probably Stolen* using its native `IMod` / `HarmonyLib` modding API.
- Developed with assistance from AI coding agents (Antigravity / Codex).
- License: MIT
