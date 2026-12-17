using System;
using System.Collections.Generic;
using UnityEngine;

namespace DeepSpaceHextech
{
    public sealed class HextechEventOption
    {
        public string LabelZh;
        public string LabelEn;
        public string HintZh;
        public string HintEn;
        public string RequiredAugmentId; // 非空则为海克斯专属隐藏选项
        public string RequiredAugmentIdAlt; // 可选第二匹配海克斯
        public bool IsPrismaticStyle;
        public Action<HextechState, PlayerStore, int> OnSelect;
    }

    public sealed class HextechStoryEvent
    {
        public string Id;
        public string TextureKey;
        public string TitleZh;
        public string TitleEn;
        public string BodyZh;
        public string BodyEn;
        public bool Repeatable; // 如老虎机可时不时遇到
        public List<HextechEventOption> Options = new List<HextechEventOption>();
    }

    /// <summary>
    /// v2.1.0 空间站海克斯互动奇遇事件系统（杀戮尖塔式抉择 + 已有海克斯解锁专属隐藏选项 + 零权限像素插画）。
    /// </summary>
    internal static class HextechEvents
    {
        private static readonly Dictionary<string, Sprite> SpriteCache = new Dictionary<string, Sprite>();
        private static List<HextechStoryEvent> allEvents;

        public static List<HextechStoryEvent> All
        {
            get
            {
                if (allEvents == null) BuildEvents();
                return allEvents;
            }
        }

        public static Sprite GetEventSprite(string textureKey)
        {
            if (string.IsNullOrEmpty(textureKey)) return null;
            if (SpriteCache.TryGetValue(textureKey, out Sprite cached) && cached != null) return cached;
            try
            {
                LoadedMod mod = ModLoader.Mods.Find(delegate(LoadedMod m) { return m != null && m.Manifest != null && m.Manifest.ID == DeepSpaceHextechMod.ModId; });
                if (mod != null && mod.Textures != null && mod.Textures.TryGetValue(textureKey, out Texture2D tex) && tex != null)
                {
                    tex.filterMode = FilterMode.Point;
                    Sprite sp = Sprite.Create(tex, new Rect(0f, 0f, tex.width, tex.height), new Vector2(0.5f, 0.5f), 100f);
                    SpriteCache[textureKey] = sp;
                    return sp;
                }
            }
            catch (Exception ex) { HextechLog.Error("GetEventSprite failed: " + textureKey, ex); }
            return null;
        }

        public static HextechStoryEvent RollEvent(HextechState state)
        {
            if (state == null) return null;
            List<HextechStoryEvent> pool = new List<HextechStoryEvent>();
            foreach (HextechStoryEvent e in All)
            {
                bool inCooldown = state.RecentStoryEventIds != null && state.RecentStoryEventIds.Contains(e.Id);
                if (!inCooldown && (e.Repeatable || !state.SeenStoryEvents.Contains(e.Id)))
                    pool.Add(e);
            }
            if (pool.Count == 0)
            {
                foreach (HextechStoryEvent e in All)
                    if (state.RecentStoryEventIds == null || !state.RecentStoryEventIds.Contains(e.Id))
                        pool.Add(e);
            }
            if (pool.Count == 0) pool.AddRange(All);
            HextechStoryEvent picked = pool[UnityEngine.Random.Range(0, pool.Count)];
            if (picked != null && state.RecentStoryEventIds != null)
            {
                state.RecentStoryEventIds.Add(picked.Id);
                while (state.RecentStoryEventIds.Count > 2) state.RecentStoryEventIds.RemoveAt(0);
            }
            return picked;
        }

        public static bool IsOptionUnlocked(HextechEventOption opt, HextechState state)
        {
            if (opt == null) return false;
            if (string.IsNullOrEmpty(opt.RequiredAugmentId)) return true;
            if (state == null) return false;
            if (state.Has(opt.RequiredAugmentId)) return true;
            if (!string.IsNullOrEmpty(opt.RequiredAugmentIdAlt) && state.Has(opt.RequiredAugmentIdAlt)) return true;
            return false;
        }

        private static void Toast(string zhTitle, string enTitle, string zhBody, string enBody, Color color)
        {
            if (HextechUI.Instance != null)
                HextechUI.Instance.ShowToast(HextechLoc.T(zhTitle, enTitle), HextechLoc.T(zhBody, enBody), color);
        }

        private static void BuildEvents()
        {
            allEvents = new List<HextechStoryEvent>();

            // 1. 走私船的滴油铁箱（犯罪证据可控封顶 +45，绝不直接触发逮捕）
            HextechStoryEvent e1 = new HextechStoryEvent
            {
                Id = "evt_smuggler_crate",
                TextureKey = "evt_smuggler_crate",
                TitleZh = "走私船的滴油铁箱",
                TitleEn = "The Leaking Smuggler Crate",
                BodyZh = "一名满头大汗的走私贩把一个滴着机油、不断发出蜂鸣声的铅封铁箱塞上柜台：“治安官就在隔壁街，150¢ 卖你，别问里面是什么！”",
                BodyEn = "A sweating smuggler slams a humming, oil-stained lead crate onto your counter: \"Security is next door! 150¢, no questions asked!\""
            };
            e1.Options.Add(new HextechEventOption
            {
                LabelZh = "花 150¢ 买下开箱",
                LabelEn = "Buy & Crack Open (150¢)",
                HintZh = "60% 爆高价品/藏品；40% 为赃物（仅加轻中度犯罪 +45，绝不直接逮捕）",
                HintEn = "60% rare loot/relic; 40% contraband (+45 safe crime cap, no instant arrest)",
                OnSelect = delegate(HextechState st, PlayerStore store, int day)
                {
                    if (store.playerCash < 150)
                    {
                        Toast("资金不足", "Not Enough Cash", "身上不够 150¢，走私贩骂骂咧咧抱箱子跑了。", "Not enough cash; the smuggler ran off.", new Color(0.95f, 0.45f, 0.35f));
                        return;
                    }
                    store.playerCash -= 150;
                    if (UnityEngine.Random.value < 0.60f)
                    {
                        GameItem prize = UnityEngine.Random.value < 0.45f ? HextechItems.SpawnRandomRelicToShop() : ScavHelper.SpawnDumpingGroundLoot();
                        if (prize != null && !prize.identifier.StartsWith("hextech_"))
                        {
                            prize.SetValue(Math.Max(prize.unitValue, 280L));
                            store.AddDirectSellingItemToTable(prize, isOwend: true);
                        }
                        HextechAudio.Play(HextechSfx.PandoraJackpot);
                        Toast("开箱大赚！", "Smuggler Jackpot!", "箱子里居然藏着一件完好无损的稀有货！", "Found a pristine high-value treasure inside!", new Color(0.95f, 0.80f, 0.35f));
                    }
                    else
                    {
                        GameItem loot = ScavHelper.SpawnDumpingGroundLoot();
                        if (loot != null)
                        {
                            loot.SetValue(Math.Max(loot.unitValue, 220L));
                            store.AddDirectSellingItemToTable(loot, isOwend: true);
                        }
                        if (store.secData != null) store.secData.CommitCrime("HEXTECH_SMUGGLER", 45);
                        HextechAudio.Play(HextechSfx.PandoraLoss);
                        Toast("烫手赃物！", "Hot Contraband!", "拿到一件值钱赃物，但只留下一小笔可控犯罪证据（+45）。", "Got valuable loot with a manageable +45 crime trace.", new Color(0.95f, 0.55f, 0.25f));
                    }
                }
            });
            e1.Options.Add(new HextechEventOption
            {
                LabelZh = "反手举报给治安部",
                LabelEn = "Report to Station Security",
                HintZh = "稳赚 +100¢ 举报赏金，治安部声望 +8",
                HintEn = "Safe +100¢ bounty & +8 Security rep",
                OnSelect = delegate(HextechState st, PlayerStore store, int day)
                {
                    store.playerCash += 100;
                    StoreReputation.ModReputation("FACTION_SECURITY", 8, false);
                    HextechAudio.Play(HextechSfx.CardSelect);
                    Toast("模范市民", "Model Citizen", "治安部发来 +100¢ 举报赏金与 +8 声望！", "Security rewarded +100¢ and +8 rep!", new Color(0.28f, 0.85f, 0.92f));
                }
            });
            e1.Options.Add(new HextechEventOption
            {
                LabelZh = "★【全知义眼】隔箱透视白挑真货",
                LabelEn = "★ [All-Seeing Eye] X-Ray Cherry-Pick",
                HintZh = "专属选项：零花销零犯罪，直接白嫖 1 件海克斯稀世藏品！",
                HintEn = "Exclusive: 0 cost, 0 crime, claim 1 Hextech Relic for free!",
                RequiredAugmentId = "prismatic_all_seeing_eye",
                IsPrismaticStyle = true,
                OnSelect = delegate(HextechState st, PlayerStore store, int day)
                {
                    HextechItems.SpawnRandomRelicToShop();
                    HextechAudio.Play(HextechSfx.PandoraJackpot);
                    Toast("全知义眼 · 降维打击", "All-Seeing Eye", "一眼看穿箱底暗格，零风险白嫖 1 件稀世藏品！", "Spotted the hidden relic inside—claimed risk-free!", new Color(0.84f, 0.50f, 1f));
                }
            });
            allEvents.Add(e1);

            // 2. 房东的“慈善”老虎机（5 档丰富奖池，可时不时遇到）
            HextechStoryEvent e2 = new HextechStoryEvent
            {
                Id = "evt_landlord_slot",
                TextureKey = "evt_landlord_slot",
                TitleZh = "房东的“慈善”老虎机",
                TitleEn = "Landlord's \"Charity\" Slot Machine",
                BodyZh = "空间站房东推来一台闪着蓝金霓虹的老虎机：“小老板，100¢ 转一把！头奖免你 30% 房租还送棱彩魔方，敢不敢搏一搏？”",
                BodyEn = "The landlord rolls in a glowing Hextech slot machine: \"100¢ a spin! Jackpot cuts 30% rent + drops a Prismatic Cube!\"" ,
                Repeatable = true
            };
            e2.Options.Add(new HextechEventOption
            {
                LabelZh = "押 100¢ 拉动摇杆（5 档大奖池）",
                LabelEn = "Spin for 100¢ (5-Tier Prize Pool)",
                HintZh = "10% 777头奖(减租30%+魔方) / 20% +260¢ / 25% 稀有货 / 25% 刷新币+40¢ / 20% 谢谢惠顾",
                HintEn = "10% 777(-30% rent+Cube) / 20% +260¢ / 25% Rare item / 25% Coin+40¢ / 20% Bust",
                OnSelect = delegate(HextechState st, PlayerStore store, int day)
                {
                    if (store.playerCash < 100)
                    {
                        Toast("资金不足", "Not Enough Cash", "连 100¢ 筹码都掏不出来，房东摇摇头推走了机器。", "Couldn't afford 100¢; landlord rolled it away.", new Color(0.95f, 0.45f, 0.35f));
                        return;
                    }
                    store.playerCash -= 100;
                    float r = UnityEngine.Random.value;
                    if (r < 0.10f)
                    {
                        st.SlotRentDiscountPending = true;
                        HextechItems.SpawnToShop(HextechItems.PrismCube);
                        HextechAudio.Play(HextechSfx.PandoraJackpot);
                        Toast("★★★ 777 超级头奖！", "★★★ 777 JACKPOT!", "房东脸色发绿：下次房租直降 30% + 吐出 1 颗「棱彩盲盒魔方」！", "Next rent -30% AND dropped a Prismatic Cube!", new Color(0.84f, 0.50f, 1f));
                    }
                    else if (r < 0.30f)
                    {
                        store.playerCash += 260;
                        HextechAudio.Play(HextechSfx.PandoraGain);
                        Toast("★★ 二等奖 · 叮当爆币！", "★★ 2nd Prize!", "老虎机疯狂吐币，净赚 +160¢（共 +260¢）！", "Machine showered +260¢ (+160¢ net)!", new Color(0.95f, 0.80f, 0.35f));
                    }
                    else if (r < 0.55f)
                    {
                        if (UnityEngine.Random.value < 0.5f) HextechItems.SpawnToShop(HextechItems.StatAnvil);
                        else
                        {
                            GameItem loot = ScavHelper.SpawnDumpingGroundLoot();
                            if (loot != null) { loot.SetValue(Math.Max(loot.unitValue, 180L)); store.AddDirectSellingItemToTable(loot, isOwend: true); }
                        }
                        HextechAudio.Play(HextechSfx.PandoraGain);
                        Toast("★ 三等奖 · 神秘装备", "★ 3rd Prize!", "出货口掉出一件高价值神秘物品 / 属性锻造器！", "Dispensed a valuable item / Stat Anvil!", new Color(0.28f, 0.85f, 0.92f));
                    }
                    else if (r < 0.80f)
                    {
                        store.playerCash += 40;
                        HextechItems.SpawnToShop(HextechItems.RerollCoin);
                        HextechAudio.Play(HextechSfx.CardSelect);
                        Toast("安慰奖 · 保本小赚", "Consolation Prize", "吐出 1 枚「海克斯刷新币」+ 40¢ 零钱。", "Dropped 1 Hextech Reroll Coin + 40¢.", new Color(0.75f, 0.85f, 0.92f));
                    }
                    else
                    {
                        HextechAudio.Play(HextechSfx.PandoraScrap);
                        Toast("谢谢惠顾", "Better Luck Next Time", "三个大大的“涨租”图标！房东笑嘻嘻收走了 100¢。", "Three 'RENT HIKE' icons! Landlord chuckled and left.", new Color(0.75f, 0.42f, 0.42f));
                    }
                }
            });
            e2.Options.Add(new HextechEventOption
            {
                LabelZh = "拒绝套路，顺手拆他一颗零件",
                LabelEn = "Decline & Pocket a Loose Bolt",
                HintZh = "稳拿 +45¢ 零件外快",
                HintEn = "Safe +45¢ spare parts cash",
                OnSelect = delegate(HextechState st, PlayerStore store, int day)
                {
                    store.playerCash += 45;
                    HextechAudio.Play(HextechSfx.CardSelect);
                    Toast("稳健经营", "Steady Hand", "顺手拧下一颗镀金螺丝卖了 +45¢。", "Sold a shiny bolt off his machine for +45¢.", new Color(0.28f, 0.85f, 0.92f));
                }
            });
            e2.Options.Add(new HextechEventOption
            {
                LabelZh = "★【房东克星 / 浮动租约】亮出合同反将一军",
                LabelEn = "★ [Landlord's Bane / Floating Lease] Counter-Leverage",
                HintZh = "专属选项：零成本白嫖 1 枚「时空重铸芯片」+ 60¢！",
                HintEn = "Exclusive: Claim 1 Chrono Reforge Chip + 60¢ for free!",
                RequiredAugmentId = "gold_landlord_bane",
                RequiredAugmentIdAlt = "prismatic_floating_lease",
                OnSelect = delegate(HextechState st, PlayerStore store, int day)
                {
                    store.playerCash += 60;
                    HextechItems.SpawnToShop(HextechItems.ReforgeChip);
                    HextechAudio.Play(HextechSfx.PandoraJackpot);
                    Toast("合同大师", "Contract Master", "房东被你的霸王条款吓住，乖乖交出「时空重铸芯片」+ 60¢！", "Landlord folded and handed over a Reforge Chip + 60¢!", new Color(0.95f, 0.80f, 0.35f));
                }
            });
            allEvents.Add(e2);

            // 3. 便衣治安官的“茶水费”
            HextechStoryEvent e3 = new HextechStoryEvent
            {
                Id = "evt_security_tea",
                TextureKey = "evt_security_tea",
                TitleZh = "便衣治安官的“茶水费”",
                TitleEn = "Off-Duty Officer's \"Tea Money\"",
                BodyZh = "平时最爱查你的治安副官下班后穿着便衣溜进店里，意味深长地敲了敲柜台：“下周上面要搞突击检查，但我最近手头有点紧……”",
                BodyEn = "A station security deputy slips in off-duty, tapping your counter: \"Big raid next week... and my wallet's feeling mighty light.\""
            };
            e3.Options.Add(new HextechEventOption
            {
                LabelZh = "塞 120¢ 打点关系",
                LabelEn = "Slip 120¢ Under the Counter",
                HintZh = "清除 60% 当前犯罪证据，并赠送 1 张「黑市豁免令」",
                HintEn = "Erase 60% crime evidence + gain 1 Black Market Pardon Pass",
                OnSelect = delegate(HextechState st, PlayerStore store, int day)
                {
                    if (store.playerCash < 120) { Toast("资金不足", "Not Enough Cash", "现金不足 120¢。", "Need 120¢.", new Color(0.95f, 0.45f, 0.35f)); return; }
                    store.playerCash -= 120;
                    if (store.secData != null)
                    {
                        int cur = store.secData.GetTotalCrimeValue();
                        if (cur > 0) store.secData.CommitCrime("HEXTECH_BRIBE", -Mathf.RoundToInt(cur * 0.60f));
                    }
                    HextechItems.SpawnToShop(HextechItems.PardonPass);
                    HextechAudio.Play(HextechSfx.PandoraGain);
                    Toast("打点妥当", "Greased Palms", "犯罪记录大幅消减，还塞给你 1 张「黑市豁免令」！", "Crime wiped by 60% & received a Pardon Pass!", new Color(0.95f, 0.80f, 0.35f));
                }
            });
            e3.Options.Add(new HextechEventOption
            {
                LabelZh = "义正辞严拒绝贿赂",
                LabelEn = "Refuse on Principle",
                HintZh = "治安部声望 +8，无事发生",
                HintEn = "+8 Security reputation",
                OnSelect = delegate(HextechState st, PlayerStore store, int day)
                {
                    StoreReputation.ModReputation("FACTION_SECURITY", 8, false);
                    HextechAudio.Play(HextechSfx.CardSelect);
                    Toast("两袖清风", "By the Book", "副官讪讪离去，治安部声望 +8。", "Deputy backed off. Security rep +8.", new Color(0.28f, 0.85f, 0.92f));
                }
            });
            e3.Options.Add(new HextechEventOption
            {
                LabelZh = "★【空间站教父】亮出黑道人脉反收封口费",
                LabelEn = "★ [Station Godfather] Flex Underworld Ties",
                HintZh = "专属选项：副官吓得当场倒贴你 +150¢ 封口费！",
                HintEn = "Exclusive: Deputy panics and pays YOU +150¢ hush money!",
                RequiredAugmentId = "prismatic_station_godfather",
                IsPrismaticStyle = true,
                OnSelect = delegate(HextechState st, PlayerStore store, int day)
                {
                    store.playerCash += 150;
                    HextechAudio.Play(HextechSfx.PandoraJackpot);
                    Toast("空间站教父", "Station Godfather", "副官冷汗直流，留下 +150¢ 孝敬费仓皇逃走！", "Officer left +150¢ in tribute and bolted!", new Color(0.84f, 0.50f, 1f));
                }
            });
            allEvents.Add(e3);

            // 4. 发疯的军火测试员
            HextechStoryEvent e4 = new HextechStoryEvent
            {
                Id = "evt_mad_gunsmith",
                TextureKey = "evt_mad_gunsmith",
                TitleZh = "发疯的军火测试员",
                TitleEn = "The Manic Munitions Tester",
                BodyZh = "一个戴着焦黑护目镜的枪迷冲进店里，举着一箱改装过头的弹药：“老板！帮我代卖这批‘超压子弹’，利润五五分，炸膛算我的！”",
                BodyEn = "A gun nut in scorched goggles bursts in holding a glowing ammo crate: \"Sell my overcharged rounds! 50/50 split—if it explodes, it's on me!\""
            };
            e4.Options.Add(new HextechEventOption
            {
                LabelZh = "接下这批高价军火货",
                LabelEn = "Accept the Hot Shipment",
                HintZh = "立刻获得 2 件高价战利品，但明天电费小幅上涨",
                HintEn = "Gain 2 high-value items immediately (minor power spike tomorrow)",
                OnSelect = delegate(HextechState st, PlayerStore store, int day)
                {
                    for (int i = 0; i < 2; i++)
                    {
                        GameItem it = ScavHelper.SpawnDumpingGroundLoot();
                        if (it != null) { it.SetValue(Math.Max(it.unitValue, 140L)); store.AddDirectSellingItemToTable(it, isOwend: true); }
                    }
                    HextechAudio.Play(HextechSfx.PandoraGain);
                    Toast("军火入库", "Shipment Secured", "2 件高价战利品已送至桌面！", "2 high-value items placed on your counter!", new Color(0.95f, 0.80f, 0.35f));
                }
            });
            e4.Options.Add(new HextechEventOption
            {
                LabelZh = "请他出门，顺手收点清理费",
                LabelEn = "Escort Him Out (+80¢)",
                HintZh = "稳拿 +80¢",
                HintEn = "Safe +80¢",
                OnSelect = delegate(HextechState st, PlayerStore store, int day)
                {
                    store.playerCash += 80;
                    HextechAudio.Play(HextechSfx.CardSelect);
                    Toast("安全第一", "Safety First", "收下 +80¢ 地板火药清理费，打发走了这位狂人。", "Collected +80¢ cleanup fee.", new Color(0.28f, 0.85f, 0.92f));
                }
            });
            e4.Options.Add(new HextechEventOption
            {
                LabelZh = "★【军火专家 / 战争之王】当场调校重装升级",
                LabelEn = "★ [Arms Dealer / Lord of War] Master Re-Load",
                HintZh = "专属选项：直接白赚 +260¢ + 1 件战利品！",
                HintEn = "Exclusive: Instantly earn +260¢ + 1 bonus loot item!",
                RequiredAugmentId = "gold_arms_dealer",
                RequiredAugmentIdAlt = "prismatic_lord_of_war",
                OnSelect = delegate(HextechState st, PlayerStore store, int day)
                {
                    store.playerCash += 260;
                    GameItem it = ScavHelper.SpawnDumpingGroundLoot();
                    if (it != null) store.AddDirectSellingItemToTable(it, isOwend: true);
                    HextechAudio.Play(HextechSfx.PandoraJackpot);
                    Toast("军工大师", "Master Gunsmith", "三下五除二修正火药配比，大赚 +260¢ + 1 件战利品！", "Fixed the load on the spot for +260¢ + loot!", new Color(0.95f, 0.80f, 0.35f));
                }
            });
            allEvents.Add(e4);

            // 5. 发蓝光的基因实验鼠
            HextechStoryEvent e5 = new HextechStoryEvent
            {
                Id = "evt_mutant_rat",
                TextureKey = "evt_mutant_rat",
                TitleZh = "发蓝光的基因实验鼠",
                TitleEn = "The Glowing Hextech Lab Rat",
                BodyZh = "通风管道里钻出一只浑身散发海克斯蓝光的变异大肥鼠，嘴里居然叼着一块亮闪闪的金色芯片！",
                BodyEn = "A chubby mutant rat glowing with cyan Hextech energy pops out of your air vent—clenching a gleaming gold microchip!"
            };
            e5.Options.Add(new HextechEventOption
            {
                LabelZh = "温柔投喂零食收编它",
                LabelEn = "Feed & Adopt the Rat",
                HintZh = "免费获得 1 个「海克斯属性锻造器」",
                HintEn = "Gain 1 free Hextech Stat Anvil",
                OnSelect = delegate(HextechState st, PlayerStore store, int day)
                {
                    HextechItems.SpawnToShop(HextechItems.StatAnvil);
                    HextechAudio.Play(HextechSfx.PandoraGain);
                    Toast("店宠加盟", "New Mascot", "肥鼠开心吐出 1 个「海克斯属性锻造器」！", "The happy rat gifted a Hextech Stat Anvil!", new Color(0.28f, 0.85f, 0.92f));
                }
            });
            e5.Options.Add(new HextechEventOption
            {
                LabelZh = "抄起扫把强夺芯片",
                LabelEn = "Grab the Chip (+180¢)",
                HintZh = "立刻得 +180¢，但 25% 概率碰坏 1 台机器",
                HintEn = "Gain +180¢, 25% chance to break 1 machine",
                OnSelect = delegate(HextechState st, PlayerStore store, int day)
                {
                    store.playerCash += 180;
                    if (UnityEngine.Random.value < 0.25f)
                    {
                        List<GameItem> all = store.FindAllItem();
                        if (all != null)
                        {
                            foreach (GameItem it in all)
                            {
                                if (it != null && it.IsTag("PROGRESS_TYPE_MACHINE_TAG") && !it.IsTag("BROKEN_MACHINE_TAG"))
                                {
                                    MachineBrokenHelper.InitBrokenMachine(it);
                                    break;
                                }
                            }
                        }
                        Toast("鸡飞狗跳", "Chaotic Chase", "抢到 +180¢，但追逐时不小心撞坏了 1 台机器！", "Got +180¢, but broke 1 machine in the scuffle!", new Color(0.95f, 0.55f, 0.25f));
                    }
                    else
                    {
                        HextechAudio.Play(HextechSfx.PandoraGain);
                        Toast("眼疾手快", "Quick Hands", "稳稳抢下芯片换得 +180¢！", "Snatched the chip for +180¢!", new Color(0.95f, 0.80f, 0.35f));
                    }
                }
            });
            e5.Options.Add(new HextechEventOption
            {
                LabelZh = "★【基因突变师】专业驯化",
                LabelEn = "★ [Gene Mutator] Expert Taming",
                HintZh = "专属选项：「海克斯属性锻造器」+ 120¢ 科研津贴全都要！",
                HintEn = "Exclusive: Gain Stat Anvil + 120¢ research grant!",
                RequiredAugmentId = "gold_gene_mutator",
                OnSelect = delegate(HextechState st, PlayerStore store, int day)
                {
                    store.playerCash += 120;
                    HextechItems.SpawnToShop(HextechItems.StatAnvil);
                    HextechAudio.Play(HextechSfx.PandoraJackpot);
                    Toast("基因专家", "Gene Master", "完美驯服变异鼠，白拿「属性锻造器」+ 120¢！", "Tamed cleanly! Stat Anvil + 120¢ gained!", new Color(0.95f, 0.80f, 0.35f));
                }
            });
            allEvents.Add(e5);

            // 6. 海克斯核心过载！（用户定制：冒险强行超频 -> 未来 2 天电费翻倍）
            HextechStoryEvent e6 = new HextechStoryEvent
            {
                Id = "evt_core_overload",
                TextureKey = "evt_core_overload",
                TitleZh = "海克斯核心过载！",
                TitleEn = "Hextech Core Overload!",
                BodyZh = "你店里的符文突然发生剧烈共鸣，收银机上方电弧闪烁——这是一次千载难逢的“符文超频窗口”！",
                BodyEn = "Your shop's Hextech runes suddenly surge with blinding blue lightning arcs—a rare overclocking window!"
            };
            e6.Options.Add(new HextechEventOption
            {
                LabelZh = "冒险强行超频（代价：2 天电费翻倍）",
                LabelEn = "Force Overclock (2x Power for 2 Days)",
                HintZh = "立刻白拿 1 枚「时空重铸芯片」+ 1 枚「海克斯刷新币」，代价：未来 2 天电费翻倍",
                HintEn = "Gain 1 Reforge Chip + 1 Reroll Coin; Cost: 2x power bill for 2 days",
                OnSelect = delegate(HextechState st, PlayerStore store, int day)
                {
                    HextechItems.SpawnToShop(HextechItems.ReforgeChip);
                    HextechItems.SpawnToShop(HextechItems.RerollCoin);
                    st.OverloadPowerEndDay = day + 2;
                    HextechAudio.Play(HextechSfx.PandoraJackpot);
                    Toast("核心强行超频！", "Core Overclocked!", "成功凝结「重铸芯片」+「刷新币」！未来 2 天电费翻倍。", "Forged Reforge Chip + Reroll Coin! Power 2x for 2 days.", new Color(0.84f, 0.50f, 1f));
                }
            });
            e6.Options.Add(new HextechEventOption
            {
                LabelZh = "立刻拉闸断电保平安",
                LabelEn = "Cut Power Safely",
                HintZh = "免费修好店里所有受损机器 + 获 60¢ 节能补贴",
                HintEn = "Repair all broken machines + 60¢ rebate",
                OnSelect = delegate(HextechState st, PlayerStore store, int day)
                {
                    store.playerCash += 60;
                    List<GameItem> all = store.FindAllItem();
                    if (all != null)
                        foreach (GameItem it in all)
                            if (it != null && it.IsTag("BROKEN_MACHINE_TAG")) it.DisableTag("BROKEN_MACHINE_TAG", skipValidate: true);
                    HextechAudio.Play(HextechSfx.CardSelect);
                    Toast("安全过关", "Grid Stabilized", "所有受损机器已恢复正常，并获 +60¢ 补贴！", "All machines repaired & +60¢ energy rebate!", new Color(0.28f, 0.85f, 0.92f));
                }
            });
            e6.Options.Add(new HextechEventOption
            {
                LabelZh = "★【疯狂科学家】把功率拉到最大！",
                LabelEn = "★ [Mad Scientist] CRANK IT TO 11!",
                HintZh = "专属选项：店内所有运行中机器当场瞬间完工且零损坏！",
                HintEn = "Exclusive: Instantly finish ALL active machines with zero damage!",
                RequiredAugmentId = "prismatic_mad_scientist",
                IsPrismaticStyle = true,
                OnSelect = delegate(HextechState st, PlayerStore store, int day)
                {
                    int cnt = 0;
                    List<GameItem> all = store.FindAllItem();
                    if (all != null)
                        foreach (GameItem it in all)
                            if (it != null && it.IsTag("PROGRESS_TYPE_MACHINE_TAG") && !MachineProgressHelper.IsProgressTypeMachineFinished(it))
                            { MachineProgressHelper.FinishProgressTypeMachine(it); cnt++; }
                    HextechAudio.Play(HextechSfx.PandoraJackpot);
                    Toast("疯狂科学家大胜利！", "Mad Scientist Triumph!", $"全部 {cnt} 台运行中机器当场瞬间完工且零损坏！", $"All {cnt} active machines finished instantly!", new Color(0.84f, 0.50f, 1f));
                }
            });
            allEvents.Add(e6);

            // 7. 蒙面贵族的魔方对赌
            HextechStoryEvent e7 = new HextechStoryEvent
            {
                Id = "evt_noble_cube",
                TextureKey = "evt_noble_cube",
                TitleZh = "蒙面贵族的魔方对赌",
                TitleEn = "The Masked Aristocrat's Cube",
                BodyZh = "一位穿着上层区礼服的蒙面贵族把一颗散发紫光的「棱彩盲盒魔方」放在绒布上：“220¢ 卖你一次改命的机会，敢不敢接？”",
                BodyEn = "A masked upper-deck noble places a glowing Prismatic Mystery Cube on velvet: \"220¢ for a shot at destiny. Interested?\""
            };
            e7.Options.Add(new HextechEventOption
            {
                LabelZh = "花 220¢ 买下棱彩盲盒魔方",
                LabelEn = "Buy Prismatic Cube (220¢)",
                HintZh = "立刻获得 1 颗「棱彩盲盒魔方」（去 F8 开启搏稀世藏品）",
                HintEn = "Gain 1 Prismatic Mystery Cube (open in F8)",
                OnSelect = delegate(HextechState st, PlayerStore store, int day)
                {
                    if (store.playerCash < 220) { Toast("资金不足", "Not Enough Cash", "现金不足 220¢。", "Need 220¢.", new Color(0.95f, 0.45f, 0.35f)); return; }
                    store.playerCash -= 220;
                    HextechItems.SpawnToShop(HextechItems.PrismCube);
                    HextechAudio.Play(HextechSfx.PandoraGain);
                    Toast("魔方入手", "Cube Acquired", "已购入「棱彩盲盒魔方」，按 F8 随时开启！", "Bought Prismatic Cube! Open in F8 panel.", new Color(0.84f, 0.50f, 1f));
                }
            });
            e7.Options.Add(new HextechEventOption
            {
                LabelZh = "免费帮他鉴宝结善缘",
                LabelEn = "Appraise for Goodwill (+100¢)",
                HintZh = "上层区声望 +15，另获 +100¢ 咨询费",
                HintEn = "+15 Upper Level rep & +100¢ fee",
                OnSelect = delegate(HextechState st, PlayerStore store, int day)
                {
                    store.playerCash += 100;
                    StoreReputation.ModReputation("FACTION_UPPER_LEVEL", 15, false);
                    HextechAudio.Play(HextechSfx.CardSelect);
                    Toast("贵族致谢", "Noble Favor", "上层区声望 +15，收到 +100¢ 赏金！", "Upper Level rep +15 & +100¢ fee!", new Color(0.95f, 0.80f, 0.35f));
                }
            });
            e7.Options.Add(new HextechEventOption
            {
                LabelZh = "★【潘多拉的当铺】用突变柜共鸣白嫖魔方",
                LabelEn = "★ [Pandora's Pawn] Resonant Copy",
                HintZh = "专属选项：零元购直接白嫖 1 颗「棱彩盲盒魔方」！",
                HintEn = "Exclusive: Resonate with Pandora to claim 1 Prismatic Cube for FREE!",
                RequiredAugmentId = "prismatic_pandora_pawn",
                IsPrismaticStyle = true,
                OnSelect = delegate(HextechState st, PlayerStore store, int day)
                {
                    HextechItems.SpawnToShop(HextechItems.PrismCube);
                    HextechAudio.Play(HextechSfx.PandoraJackpot);
                    Toast("潘多拉共鸣", "Pandora Resonance", "贵族惊叹不已，直接免费赠你 1 颗「棱彩盲盒魔方」！", "Impressed by your cabinet, the noble gifted the Cube!", new Color(0.84f, 0.50f, 1f));
                }
            });
            allEvents.Add(e7);

            // 8. 废土拾荒队的紧急求援
            HextechStoryEvent e8 = new HextechStoryEvent
            {
                Id = "evt_scav_rescue",
                TextureKey = "evt_scav_rescue",
                TitleZh = "废土拾荒队的紧急求援",
                TitleEn = "Wasteland Scav Crew SOS",
                BodyZh = "两名浑身是灰的拾荒客拖着半截星舰引擎喘着粗气：“前面塌方了，借我们 100¢ 买切割机，挖出来的宝贝全归你！”",
                BodyEn = "Two dusty scavengers haul a starship core to your door: \"Cave-in at Sector 9! Lend us 100¢ for a cutter and the haul is yours!\""
            };
            e8.Options.Add(new HextechEventOption
            {
                LabelZh = "投资 100¢ 赞助切割机",
                LabelEn = "Invest 100¢ in Cutters",
                HintZh = "立刻空投 2 件废土高阶战利品到柜台",
                HintEn = "Receive 2 wasteland loot items immediately",
                OnSelect = delegate(HextechState st, PlayerStore store, int day)
                {
                    if (store.playerCash < 100) { Toast("资金不足", "Not Enough Cash", "现金不足 100¢。", "Need 100¢.", new Color(0.95f, 0.45f, 0.35f)); return; }
                    store.playerCash -= 100;
                    for (int i = 0; i < 2; i++)
                    {
                        GameItem it = ScavHelper.SpawnDumpingGroundLoot();
                        if (it != null) { it.SetValue(Math.Max(it.unitValue, 120L)); store.AddDirectSellingItemToTable(it, isOwend: true); }
                    }
                    HextechAudio.Play(HextechSfx.PandoraGain);
                    Toast("废土回报", "Scav Payout", "拾荒队满载而归，送上 2 件高价战利品！", "Crew returned with 2 solid loot items!", new Color(0.95f, 0.80f, 0.35f));
                }
            });
            e8.Options.Add(new HextechEventOption
            {
                LabelZh = "白送几瓶水结个善缘",
                LabelEn = "Share Water for Goodwill",
                HintZh = "下层区声望 +12，明日拾荒运势 +10%",
                HintEn = "+12 Lower Level rep & +10% Scav luck tomorrow",
                OnSelect = delegate(HextechState st, PlayerStore store, int day)
                {
                    StoreReputation.ModReputation("FACTION_LOWER_LEVEL", 12, false);
                    st.ScavengerLuck = Math.Min(30, st.ScavengerLuck + 10);
                    HextechAudio.Play(HextechSfx.CardSelect);
                    Toast("患难见真情", "Goodwill", "下层区声望 +12，拾荒运势大幅提升！", "Lower Level rep +12 & Scav luck boosted!", new Color(0.28f, 0.85f, 0.92f));
                }
            });
            e8.Options.Add(new HextechEventOption
            {
                LabelZh = "★【拾荒者 / 废料炼金】亲自指点爆破点",
                LabelEn = "★ [Scavenger / Scrap Alchemy] Expert Guidance",
                HintZh = "专属选项：零成本抱回 2 件高价战利品 + 120¢！",
                HintEn = "Exclusive: Zero cost for 2 high-value items + 120¢!",
                RequiredAugmentId = "gold_scrap_alchemy",
                RequiredAugmentIdAlt = "prismatic_scavenger_3",
                OnSelect = delegate(HextechState st, PlayerStore store, int day)
                {
                    store.playerCash += 120;
                    for (int i = 0; i < 2; i++)
                    {
                        GameItem it = ScavHelper.SpawnDumpingGroundLoot();
                        if (it != null) { it.SetValue(Math.Max(it.unitValue, 150L)); store.AddDirectSellingItemToTable(it, isOwend: true); }
                    }
                    HextechAudio.Play(HextechSfx.PandoraJackpot);
                    Toast("废土老兵", "Wasteland Veteran", "精准定位宝藏舱，零成本收获 2 件高价品 + 120¢！", "Pinpointed the stash: 2 valuables + 120¢!", new Color(0.95f, 0.80f, 0.35f));
                }
            });
            allEvents.Add(e8);
        }
    }
}
