using System.Collections.Generic;

namespace DeepSpaceHextech
{
    public static class AugmentCatalog
    {
        private static readonly List<HextechCard> Cards = new List<HextechCard>
        {
            new HextechCard("silver_eagle_eye", "火眼金睛", HextechQuality.Silver, "柜台与鉴宝", "鉴定估值容错区间扩大 20%，更容易达成完美鉴定。"),
            new HextechCard("silver_first_blood", "开门红", HextechQuality.Silver, "柜台与鉴宝", "每天首位顾客必带真品，且本次成交利润 +20%。"),
            new HextechCard("gold_master_haggler", "砍价大师", HextechQuality.Gold, "柜台与鉴宝", "顾客更耐心；首次压价或砍价成功率提高。"),
            new HextechCard("gold_appraisal_dividend", "鉴宝分红", HextechQuality.Gold, "柜台与鉴宝", "完美鉴定时，额外获得估值 10% 的现金。"),
            new HextechCard("prismatic_all_seeing_eye", "全知义眼", HextechQuality.Prismatic, "柜台与鉴宝", "鉴宝物品显示真值与真伪；每日维护费 30 + 租金的 5%。"),

            new HextechCard("silver_wipe_prints", "抹除指纹", HextechQuality.Silver, "黑市与走私", "交易赃物或违禁品产生的犯罪证据减少 25%。"),
            new HextechCard("gold_counterfeit_master", "以假乱真", HextechQuality.Gold, "黑市与走私", "贴标假货更难被识破，售价提高。"),
            new HextechCard("gold_informant_tip", "线人通风", HextechQuality.Gold, "黑市与走私", "治安部派官或搜查前一天预警。"),
            new HextechCard("prismatic_station_godfather", "空间站教父", HextechQuality.Prismatic, "黑市与走私", "犯罪罚款免除，黑市出价随犯罪证据提高；治安部声望下降。"),

            new HextechCard("silver_eco_retrofit", "节能改造", HextechQuality.Silver, "工业与产线", "每日水电及设备服务费降低 25%。"),
            new HextechCard("gold_super_shelf", "超级货架", HextechQuality.Gold, "工业与产线", "贩卖机与货架夜间成交率提高，溢价容忍度提高。"),
            new HextechCard("gold_industrial_overclock", "工业超频", HextechQuality.Gold, "工业与产线", "生产进度 +35%，产出有 25% 概率翻倍。"),
            new HextechCard("gold_arms_dealer", "军火专家", HextechQuality.Gold, "工业与产线", "枪械与弹药售价 +15%，复装有概率节省原料。"),
            new HextechCard("prismatic_automation_empire", "自动化帝国", HextechQuality.Prismatic, "工业与产线", "打烊时自动收取完成的生产线成品；无空位时安全保留。"),

            new HextechCard("silver_smooth_talker", "八面玲珑", HextechQuality.Silver, "派系与生存", "派系正面声望获取 +25%。"),
            new HextechCard("silver_cyber_grid", "赛博电网", HextechQuality.Silver, "派系与生存", "保险费 -50%，夜间抢劫概率降低；警觉特性会排除此卡。"),
            new HextechCard("gold_vip_client", "VIP 客户", HextechQuality.Gold, "派系与生存", "每天至少出现一位高消费或稀有物品顾客。"),
            new HextechCard("prismatic_tycoon", "商业奇才", HextechQuality.Prismatic, "派系与生存", "高声望派系每天带来分红，并小幅减免周租金。"),

            new HextechCard("gold_compound_interest", "利滚利", HextechQuality.Gold, "经济与豪赌", "每天结算时获得现金余额 3% 的利息，最多 300。"),
            new HextechCard("gold_landlord_bane", "房东克星", HextechQuality.Gold, "经济与豪赌", "立即返还周租金 40%，下次租金涨幅减半。"),
            new HextechCard("prismatic_all_in", "豪赌一把", HextechQuality.Prismatic, "经济与豪赌", "获得租金 1.5 倍启动金；未来 5 天强制支付双倍保护费。"),
            new HextechCard("prismatic_pandora_pawn", "潘多拉的当铺", HextechQuality.Prismatic, "经济与豪赌", "解锁 4×3 单物品槽；打烊突变，次日开奖。"),
            new HextechCard("prismatic_prism_ticket", "棱彩刷新券", HextechQuality.Prismatic, "经济与豪赌", "每轮赠送免费刷新，付费刷新有 45% 概率免单。"),
            new HextechCard("prismatic_black_friday", "黑色星期五", HextechQuality.Prismatic, "经济与豪赌", "每周五顾客翻倍、贩卖机成交率翻倍，商品九折。"),

            new HextechCard("silver_scavenger_1", "拾荒者 I", HextechQuality.Silver, "拾荒与废料", "每日拾荒运势 +3%～8%，每天晨报播报。"),
            new HextechCard("gold_scavenger_2", "拾荒者 II", HextechQuality.Gold, "拾荒与废料", "每日拾荒运势 +8%～18%，替代拾荒者 I。"),
            new HextechCard("gold_scrap_alchemy", "废料炼金", HextechQuality.Gold, "拾荒与废料", "废料在熔炼或拆解时价值提高 40%。"),
            new HextechCard("prismatic_scavenger_3", "拾荒者 III", HextechQuality.Prismatic, "拾荒与废料", "每日拾荒运势 +15%～30%，并保底额外掉落稀有废料。"),
            new HextechCard("gold_gene_mutator", "基因突变师", HextechQuality.Gold, "工业与育种", "水产养殖与老鼠育种每日额外恢复健康并提升成长品质，产出收益提高。"),
            new HextechCard("prismatic_cyber_overdraft", "赛博信用透支", HextechQuality.Prismatic, "经济与整活", "允许现金余额透支至 -2000¢ 而不受资金不足限制（负余额期间每日收取 5% 利息）。"),
            new HextechCard("prismatic_mirror_cloner", "镜像复制器", HextechQuality.Prismatic, "经济与整活", "立刻随机复制你当前已拥有的 1 个白银或黄金海克斯，使其核心收益直接大幅叠加！"),

            // v1.1.0 枪匠与造子弹专属（4）
            new HextechCard("silver_handy_refurbish", "巧手翻新", HextechQuality.Silver, "工业与枪匠", "破损枪械翻新/维修成功率 +25%，翻新后额外提升估值。"),
            new HextechCard("gold_gunsmith_artisan", "军工匠人", HextechQuality.Gold, "工业与枪匠", "交付枪械定制订单或卖出改装枪械时，额外获得 +20% 赏金（单单封顶 +350¢）。"),
            new HextechCard("gold_ammo_magician", "弹盒魔术师", HextechQuality.Gold, "黑市与枪匠", "打包弹药盒混装/少装被顾客识破的概率降低 35%，合规满装弹盒售价 +15%。"),
            new HextechCard("prismatic_lord_of_war", "战争之王", HextechQuality.Prismatic, "工业与枪匠", "卖出枪械/弹药盒或完成订单时，25% 概率额外获得同口径弹药或配件，拆解返还更多零件。"),

            // v1.1.0 LOL 斗魂竞技场（海斗）经典魔改（5）
            new HextechCard("prismatic_transmute_chaos", "质变：混沌", HextechQuality.Prismatic, "经济与整活", "立刻随机获得 2 张其他海克斯符文（不占上限，全池纯随机，包含一切可能！）。"),
            new HextechCard("prismatic_jeweled_gauntlet", "珠光护手", HextechQuality.Prismatic, "柜台与鉴宝", "所有交易利润有 25% 概率触发「商业暴击」（利润 ×1.5，单笔额外收益封顶 +400¢）。"),
            new HextechCard("prismatic_ominous_pact", "不祥契约", HextechQuality.Prismatic, "经济与整活", "现金越少（含透支），交易利润与砍价率越高（最高 +35%）；现金低于 200¢ 时免当日电费。"),
            new HextechCard("gold_contract_killer", "契约杀手", HextechQuality.Gold, "派系与社交", "每天开局随机悬赏 1 个空间站派系，当天与该派系每笔交易额外赏金 +25%（单笔封顶 +200¢）。"),
            new HextechCard("prismatic_fortune_anvil", "财运锻造器", HextechQuality.Prismatic, "经济与整活", "立刻及之后每 3 天赠送 1 个「海克斯属性锻造器」，消耗可永久随机叠加店铺小属性（最多 10 次）。"),

            // v1.1.0 高风险整活与专属道具流（3）
            new HextechCard("prismatic_devil_pawn", "恶魔当票", HextechQuality.Prismatic, "经济与整活", "立刻额外触发 1 次海克斯三选一（直接连拿两张！）；代价：每周房租永久 +15%。"),
            new HextechCard("prismatic_mad_scientist", "疯狂科学家", HextechQuality.Prismatic, "工业与产线", "每夜打烊时，运行中的机器有 40% 概率瞬间完工，但有 10% 概率过载损坏。"),
            new HextechCard("silver_hextech_collector", "海克斯收藏家", HextechQuality.Silver, "经济与整活", "立刻获得 1 枚「海克斯刷新币」，之后每 5 天再赠送 1 枚（可自动抵扣付费刷新或高价卖出）。")
        };

        public static IList<HextechCard> All { get { return Cards.AsReadOnly(); } }

        public static HextechCard Get(string id)
        {
            if (string.IsNullOrEmpty(id)) return null;
            for (int i = 0; i < Cards.Count; i++)
                if (Cards[i].Id == id) return Cards[i];
            return null;
        }
    }
}
