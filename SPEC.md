# DeepSpaceHextech — BepInEx 5 Mod 完整工程规格书

## 1. 项目基础信息
- **目标游戏**: *Probably Stolen*（《深空当铺：可能是偷的》）
- **引擎**: Unity `2021.3.45f2` (Mono), `netstandard2.0` / `net472`
- **游戏安装路径**: `D:\Steam\steamapps\common\Probably Stolen`
- **Managed DLL 路径**: `D:\Steam\steamapps\common\Probably Stolen\Probably Stolen_Data\Managed`
- **BepInEx 5 路径**: `D:\Steam\steamapps\common\Probably Stolen\BepInEx\core`
  - 核心引用：`BepInEx.dll`, `0Harmony.dll`, `Assembly-CSharp.dll`, `UnityEngine.dll`, `UnityEngine.CoreModule.dll`, `UnityEngine.UI.dll`, `UnityEngine.UIModule.dll`, `UnityEngine.IMGUIModule.dll`, `UnityEngine.InputLegacyModule.dll`, `UnityEngine.TextRenderingModule.dll`, `Unity.TextMeshPro.dll`（按实际存在的 DLL 引用，全部 `<Private>false</Private>`）。
- **私有反编译源码（只读参考，严禁复制到本项目）**: `C:\Users\Administrator\.universal-modder\decomp\probably-stolen\`
- **插件元数据**:
  - `PluginGuid`: `"com.deepspace.hextech"`
  - `PluginName`: `"DeepSpaceHextech"`
  - `PluginVersion`: `"0.1.0"`
  - 部署目录：`D:\Steam\steamapps\common\Probably Stolen\BepInEx\plugins\DeepSpaceHextech\`

## 2. 多 Mod 兼容性铁律（CRITICAL）
用户会同时安装多个其他 Mod（如物品助手、UI 优化、租金配置器、美化 Mod 等），本项目必须严格遵循以下多 Mod 兼容规范：
1. **尽量避免破坏性 `Harmony Prefix return false`**：优先使用 `Postfix` 或非破坏性 `Prefix`（修改参数或叠加倍率/增量），绝不吞掉其他 Mod 的补丁。使用显式 `HarmonyPriority`（默认 `Priority.Normal` 或必要时 `Priority.Low` 以便叠加其他 Mod 改动）。
2. **命名空间隔离的 `PlayerStore.modData`**：所有持久化写入 `PlayerStore.ModData()` 的 Key 必须使用 `"deepspace.hextech."` 前缀（例如 `"deepspace.hextech.state"`），严禁清空、覆盖或修改其他 Key。
3. **模块化隔离 + 异常兜底**：按子系统拆分 Harmony Patch 类（例如 `DayCyclePatches`, `AppraisalBargainPatches`, `CrimeLabelPatches`, `MachineVendingPatches`, `ReputationClientPatches`, `ScavengeSalvagePatches`, `EconomyRentPatches`），每个 Patch 内部做好 null 检查、边界钳位与 `try/catch` 兜底日志，单条海克斯或单个第三方 Mod 冲突绝不导致整个游戏或插件崩溃。
4. **可配置的 BepInEx `ConfigFile`**：触发周期（5~7 天）、单局上限（6~8）、无限叠加开关、快捷键（默认 `F8`）、悬浮按钮位置/显隐、UI 缩放全部绑定到 `BepInEx.Configuration.ConfigEntry`，同时支持游戏内 `F8` 面板和第三方 ConfigurationManager 修改。
5. **独立 UI Canvas**：使用独立 `Canvas`（`RenderMode.ScreenSpaceOverlay`，高 `sortingOrder` 如 `5000`，但不阻止非弹窗区域点击；仅在三选一弹窗或 F8 面板开启时拦截该面板区域的射线），避免破坏原版 UI 或其他 UI Mod 的层级。
6. **不覆盖原版资源文件**：像素风赛博朋克「海」字图标在运行时由代码程序化生成 `Texture2D`（`FilterMode.Point`， crisp 像素风，赛博青+霓虹紫边框+清晰“海”字像素矩阵），无需外部文件依赖。

## 3. 核心机制与规则
1. **触发时机**：
   - 开局第 1 天触发起步海克斯三选一；
   - 之后每隔 `TriggerIntervalDays`（配置范围 `5~7`，默认 `5`）天在新一天开始时触发一次（在 `StartOfDayUIManager` / `PlayerStore.BeginDay` 后安全弹出，不卡住晨报或教程）。
2. **单局叠加限制**：
   - 默认单局上限 `MaxAugments`（配置范围 `6~8`，默认 `8`）；
   - 配置项 `AllowInfiniteAugments`（默认 `false`），玩家可在 `F8` 面板内直接勾选切换“无限叠加”。
3. **同品质三选一抽卡**：
   - 每次弹出 3 张**同一稀有度**的不重复海克斯卡片（全白银 / 全黄金 / 全棱彩）。
   - 随游戏天数推进动态调整品质权重（例如 Day 1: 银 70% / 金 25% / 彩 5%；中期逐步提升金/彩权重；后期高概率金/彩）。若某品质剩余可选不足 3 张，自动回退到其他可用池补齐。
   - **防废卡规则**：检测 `PlayerStore.startingPerks` 是否包含“警觉（Vigilant / 无夜间抢劫）”特性，若包含则自动从卡池剔除 `[银] 赛博电网`。
   - **升级替代链**：`拾荒者 I` → `拾荒者 II` → `拾荒者 III` 为上位替代关系（拥有高阶后不再抽低阶；抽到高阶自动替换低阶，不重复占格）。
4. **刷新机制（方案 A）**：
   - **首次出现海克斯**（本局第 1 次弹窗）：3 张卡片各自拥有 **1 次免费刷新**。
   - **后续出现海克斯**：单卡刷新起步 **50 信用点**；若本轮至少花钱刷新过 1 次，则**下一次**出现海克斯时基准刷新费 **+10**（50 → 60 → 70...）。
   - 若拥有 **`[彩] 棱彩刷新券`**：每次出现海克斯额外赠送 1 次免费单卡刷新，且每次付费刷新有 **45%** 概率免单（免单不扣钱）。
5. **UI 与交互**：
   - **角落常驻按钮**：像素风赛博朋克「海」字按钮（可拖拽微调或固定在屏幕右上/右下不遮挡原版按钮的位置），点击切换主面板；同时支持快捷键 `F8`。
   - **三选一弹窗**：3 张赛博朋克风格卡片，银/金/彩霓虹边框区分品质，显示名称、分类标签、详细效果、单卡独立「刷新（免费/费用）」按钮与「选择」按钮。
   - **主面板（`F8` / 「海」字按钮）**：
     - 页签 1「已选海克斯」：展示本局已拥有的所有海克斯、今日拾荒运势、豪赌倒计时、潘多拉突变日志等；
     - 页签 2「潘多拉槽」（拥有 `[彩] 潘多拉的当铺` 时高亮可用）：提供 `4×3` 专属单槽交互入口（优先复用原版网格窗口或安全托管 1 件待突变物品，每天打烊突变次日可取回）；
     - 页签 3「设置」：直接调节触发间隔（5/6/7 天）、上限（6/7/8）、无限叠加开关、以及安全测试按钮（可选，仅在配置开启调试模式时显示）。

## 4. 全部 28 个海克斯清单（精确规格）

### 柜台与鉴宝流（5）
1. `silver_eagle_eye` `[银] 火眼金睛`：鉴定估值容错区间扩大 20%，更容易触发完美鉴定。
2. `silver_first_blood` `[银] 开门红`：每天接待的第 1 位顾客必带来真品（或移除假货/赝品特征），且成交利润额外 +20%。
3. `gold_master_haggler` `[金] 砍价大师`：顾客忍耐度/讨价还价次数 +1，且首次压价/砍价成功率大幅提升（+25% 成功率 / 降低离开概率）。
4. `gold_appraisal_dividend` `[金] 鉴宝分红`：每次达成完美鉴定，额外获得该物品估值 10% 的现金奖励。
5. `prismatic_all_seeing_eye` `[彩] 全知义眼`：所有顾客典当物 Tooltip 直接显示真实价值与真伪状态；代价：每日自动扣除维护费 `30 + round(rentValue * 0.05)`。

### 黑市与走私流（4）
6. `silver_wipe_prints` `[银] 抹除指纹`：交易赃物/违禁品时，产生的犯罪证据减少 25%。
7. `gold_counterfeit_master` `[金] 以假乱真`：贴标机改标后的物品在柜台或货架上被识破概率大幅降低（-60%），且售价 +20%。
8. `gold_informant_tip` `[金] 线人通风`：治安部突击搜查/派官前提前 1 天发出醒目预警提示（晨报+屏幕通知）。
9. `prismatic_station_godfather` `[彩] 空间站教父`：犯罪证据不再触发罚款，反而根据当前犯罪证据量提高黑市顾客出价（最高 +40%）；代价：治安部声望每日/每次犯罪锁定下降。

### 工业、枪匠与产线流（5）
10. `silver_eco_retrofit` `[银] 节能改造`：店铺每日水电/设备维护费降低 25%。
11. `gold_super_shelf` `[金] 超级货架`：自动贩卖机与货架夜间成交率大幅提升（+25%），溢价容忍度 +15%。
12. `gold_industrial_overclock` `[金] 工业超频`：生产/加工类机器进度速度加快 +35%，且产出时有 25% 概率双倍产出。
13. `gold_arms_dealer` `[金] 军火专家`：枪械与弹药类商品售价 +15%，复装机加工时有 15% 概率不消耗原料。
14. `prismatic_automation_empire` `[彩] 自动化帝国`：每天打烊时自动收集已完成产线的成品入库，并尝试自动补充到货架/贩卖机空位（无空位则安全保留，绝不吞物品）。

### 派系与生存流（4）
15. `silver_smooth_talker` `[银] 八面玲珑`：所有派系正面声望获取速度 +25%。
16. `silver_cyber_grid` `[银] 赛博电网`：夜间保险费用降低 50%，夜间抢劫触发概率大幅降低（-65%）。若玩家开局拥有「警觉」特性则自动从卡池剔除。
17. `gold_vip_client` `[金] VIP 客户`：每天至少保证刷出 1 名高消费/稀有物品顾客（富商/上层精英/特殊黑市商）。
18. `prismatic_tycoon` `[彩] 商业奇才`：任意派系声望达到高等级时，每天自动发放一笔分红（按高声望派系数量计算），并小幅减免周租金。

### 经济与整活赌狗流（6）
19. `gold_compound_interest` `[金] 利滚利`：每天结算时按当前现金余额的 3% 发放利息（单日上限 300）。
20. `gold_landlord_bane` `[金] 房东克星`：立即返还当前周租金 40% 的现金，且下一次周租金涨幅减半。
21. `prismatic_all_in` `[彩] 豪赌一把`：立刻获得 `clamp(rentValue * 1.5, 500, 5000)` 启动资金 + 2 件高价神秘物品；代价：未来 5 天保护费/安保费强制翻倍且不可取消（若玩家未交或带「警觉」，同样强制每日按基础保护费 2 倍或周租金 15% 扣款，防止卡 Bug）。
22. `prismatic_pandora_pawn` `[彩] 潘多拉的当铺`：解锁不占背包空间的 `4×3` 专属单槽（限放 1 件物品），每日打烊自动突变，次日开奖：15% 大爆（`2.0x~3.0x` 高阶稀有品）、55% 小赚（`1.2x~1.8x`）、20% 小亏（`0.6x~0.9x`）、10% 炼成废铁（低价废料，可配合废料炼金回收）。
23. `prismatic_prism_ticket` `[彩] 棱彩刷新券`：此后每次花钱刷新海克斯卡片有 45% 概率免单，且每次出现海克斯额外赠送 1 次免费单卡刷新。
24. `prismatic_black_friday` `[彩] 黑色星期五`：每周五触发“疯狂扫货日”，当天货架/贩卖机成交率 100% 且顾客数量翻倍，但所有商品打 9 折。

### 拾荒与废料流（4）
25. `silver_scavenger_1` `[银] 拾荒者 I`：每日随机获得 +3% ~ +8% 拾荒出好货概率（每天开局播报今日拾荒运势）。
26. `gold_scavenger_2` `[金] 拾荒者 II`：每日随机获得 +8% ~ +18% 拾荒出好货概率（上位替代 I）。
27. `gold_scrap_alchemy` `[金] 废料炼金`：拾荒捡到的垃圾/废料在熔炉或拆解时，产出价值提高 40%。
28. `prismatic_scavenger_3` `[彩] 拾荒者 III`：每日随机获得 +15% ~ +30% 拾荒出好货概率，且每天拾荒保底额外掉落 1 件高阶/稀有废料（上位替代 I / II）。

## 5. 构建与验收要求
- 在 `d:\Antigravity\probably-stolen-hextech\` 创建完整可编译的 C# `.csproj` 工程（`DeepSpaceHextech.csproj`）。
- 必须查阅 `C:\Users\Administrator\.universal-modder\decomp\probably-stolen\` 里的真实源码，确保每一个 Harmony Patch 的类名、方法名、参数签名、字段名 100% 与游戏实际代码匹配，绝不凭空编造 API。
- 使用 `dotnet build -c Release` 编译通过，零错误。
- 将生成的 `DeepSpaceHextech.dll` 复制部署到 `D:\Steam\steamapps\common\Probably Stolen\BepInEx\plugins\DeepSpaceHextech\DeepSpaceHextech.dll`。
- 严禁将反编译源码复制到本工程目录。
