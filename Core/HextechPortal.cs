using System;
using System.Collections.Generic;
using UnityEngine;

namespace DeepSpaceHextech
{
    public sealed class HextechPortal
    {
        public readonly string Id;
        public readonly string ZhName;
        public readonly string EnName;
        public readonly string ZhDesc;
        public readonly string EnDesc;
        public readonly string ZhFlavor;
        public readonly string EnFlavor;
        public readonly Color Accent;

        public HextechPortal(string id, string zhName, string enName, string zhDesc, string enDesc, string zhFlavor, string enFlavor, Color accent)
        {
            Id = id;
            ZhName = zhName;
            EnName = enName;
            ZhDesc = zhDesc;
            EnDesc = enDesc;
            ZhFlavor = zhFlavor;
            EnFlavor = enFlavor;
            Accent = accent;
        }

        public string Name => HextechLoc.T(ZhName, EnName);
        public string Description => HextechLoc.T(ZhDesc, EnDesc);
        public string Flavor => HextechLoc.T(ZhFlavor, EnFlavor);
    }

    internal static class PortalCatalog
    {
        public static readonly HextechPortal[] All =
        {
            new HextechPortal(
                "portal_standard", "标准空间站", "Standard Station",
                "无全局规则变动，享受原汁原味的海克斯经营节奏。",
                "No global rule changes. Classic Hextech Pawn Shop pacing.",
                "“平平无奇的一天，适合老老实实做生意。”",
                "\"Just another quiet orbit—perfect for honest business.\"",
                new Color(0.70f, 0.80f, 0.90f)),

            new HextechPortal(
                "portal_prismatic_party", "棱彩狂潮", "Prismatic Party",
                "本局第 1 次与第 3 次海克斯三选一必出【棱彩阶】！（神仙打架爽局）",
                "Your 1st and 3rd Hextech offers are guaranteed PRISMATIC!",
                "“海克斯核心过载了——别修它，趁机多拿点好东西。”",
                "\"The hexcore is overloading—don't fix it, grab the loot!\"",
                new Color(0.77f, 0.48f, 0.98f)),

            new HextechPortal(
                "portal_golden_age", "黄金年代", "Golden Age",
                "本局不再出现白银阶，所有海克斯保底黄金起步；代价：每周房租 +10%。",
                "No Silver augments this run (Gold minimum). Cost: +10% weekly rent.",
                "“上层舱今天撒钱如雨，房东顺便也涨了点水电。”",
                "\"Credits rain from the upper deck—and the landlord noticed.\"",
                new Color(0.92f, 0.78f, 0.45f)),

            new HextechPortal(
                "portal_free_port", "黑市自由港", "Black Market Free Port",
                "本局犯罪证据积累 -35%，黑市交易利润额外 +10%；代价：治安罚款提高 25%。",
                "-35% crime evidence gain & +10% Black Market profit. Cost: +25% fines.",
                "“这里没人问货从哪来，只要别被治安官当场按住。”",
                "\"Nobody asks where it came from—just don't get caught.\"",
                new Color(0.90f, 0.36f, 0.44f)),

            new HextechPortal(
                "portal_gold_rush", "废土淘金热", "Wasteland Gold Rush",
                "本局每日拾荒次数 +1，废料拆解与售卖价值 +20%；代价：每日电费 +10%。",
                "+1 daily scavenging attempt & +20% scrap value. Cost: +10% daily power cost.",
                "“一艘货运舰昨晚在轨道上炸了，垃圾场今天全是宝。”",
                "\"A freighter blew up in orbit last night—the dump is glowing.\"",
                new Color(0.24f, 0.84f, 0.76f))
        };

        public static HextechPortal Get(string id)
        {
            if (string.IsNullOrEmpty(id)) return All[0];
            for (int i = 0; i < All.Length; i++)
                if (All[i].Id == id) return All[i];
            return All[0];
        }

        public static List<HextechPortal> RollThree()
        {
            List<HextechPortal> pool = new List<HextechPortal>(All);
            for (int i = pool.Count - 1; i > 0; i--)
            {
                int j = UnityEngine.Random.Range(0, i + 1);
                HextechPortal t = pool[i]; pool[i] = pool[j]; pool[j] = t;
            }
            return pool.GetRange(0, Math.Min(3, pool.Count));
        }
    }
}
