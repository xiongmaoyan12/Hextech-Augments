using System;
using System.Collections.Generic;
using UnityEngine;

namespace DeepSpaceHextech
{
    public sealed class LandlordAugmentDef
    {
        public readonly string Id;
        public readonly bool GentleEarly; // 第 2~3 周温和池
        public readonly string NameZh;
        public readonly string NameEn;
        public readonly string EffectZh;
        public readonly string EffectEn;
        public readonly string DowngradedZh;
        public readonly string DowngradedEn;
        public readonly int BribeCost;
        public readonly string TearCommissionKey; // "landlord" / "workshop" / "blackmarket"
        public readonly string ImmuneSynergyId;   // 对应 4 级彩绊自动免疫

        public LandlordAugmentDef(string id, bool gentle, string nZh, string nEn, string eZh, string eEn,
            string dZh, string dEn, int bribe, string commKey, string immuneSyn)
        {
            Id = id; GentleEarly = gentle; NameZh = nZh; NameEn = nEn; EffectZh = eZh; EffectEn = eEn;
            DowngradedZh = dZh; DowngradedEn = dEn; BribeCost = bribe;
            TearCommissionKey = commKey; ImmuneSynergyId = immuneSyn;
        }
    }

    /// <summary>
    /// v2.2.0 独创特色系统：「房东也抽海克斯！」
    /// - 第 1 周不抽（保护新档），第 2~3 周仅抽温和卡；
    /// - 可花钱贿赂降级、完成对应势力委托直接撕毁、或靠对应 4 级棱彩羁绊自动识破免疫；
    /// - 可在 F8 设置里一键开关（EnableLandlordAugments）。
    /// </summary>
    internal static class HextechLandlord
    {
        public static readonly LandlordAugmentDef[] Pool =
        {
            new LandlordAugmentDef("ll_actuary", true, "精算师", "The Actuary",
                "本周交租额外上浮 10%（上限 +150¢）", "Weekly rent +10% (capped at +150¢)",
                "已贿赂降级：上浮降至 5%（上限 +60¢）", "Bribed: rent hike reduced to +5% (cap +60¢)",
                120, "landlord", "syn_appraisal"),

            new LandlordAugmentDef("ll_power_cap", true, "阶梯限电令", "Power Rationing",
                "本周每日水电维护费额外 +25%", "Daily power upkeep +25% this week",
                "已贿赂降级：水电费仅 +10%", "Bribed: power upkeep only +10%",
                100, "workshop", "syn_industry"),

            new LandlordAugmentDef("ll_scav_tax", true, "废土入场税", "Scrapyard Toll",
                "本周每次外出拾荒加收 25¢ 门禁税", "25¢ gate toll per scavenge run this week",
                "已贿赂降级：门禁税降至 10¢", "Bribed: gate toll reduced to 10¢",
                80, "landlord", "syn_scavenge"),

            new LandlordAugmentDef("ll_raid_watch", false, "突击查房", "Surprise Audit",
                "本周治安搜查罚款基准 +35%", "Security inspection fines +35% this week",
                "已贿赂降级：罚款基准仅 +15%", "Bribed: fines only +15%",
                150, "blackmarket", "syn_blackmarket"),

            new LandlordAugmentDef("ll_house_edge", false, "庄家坐镇", "House Edge",
                "高风险对赌周：交易暴击更刺激，但每日额外收 30¢ 场地费", "High-stakes week: 30¢ daily venue fee",
                "已贿赂降级：场地费降至 10¢", "Bribed: daily venue fee cut to 10¢",
                60, "blackmarket", "syn_gambler")
        };

        public static LandlordAugmentDef Get(string id)
        {
            if (string.IsNullOrEmpty(id)) return null;
            for (int i = 0; i < Pool.Length; i++)
                if (Pool[i].Id == id) return Pool[i];
            return null;
        }

        public static bool IsEnabled()
        {
            return DeepSpaceHextechPlugin.Instance != null
                && DeepSpaceHextechPlugin.Instance.Settings != null
                && DeepSpaceHextechPlugin.Instance.Settings.EnableLandlordAugments.Value;
        }

        public static void EnsureWeeklyRoll(HextechState state)
        {
            if (state == null || !IsEnabled()) return;
            // 第 1 周保护新档，不抽房东海克斯
            if (state.WeekIndex <= 1)
            {
                state.LandlordAugmentId = string.Empty;
                return;
            }
            if (state.LandlordRolledWeek == state.WeekIndex) return;

            state.LandlordRolledWeek = state.WeekIndex;
            state.LandlordDowngraded = false;
            state.LandlordTorn = false;

            List<LandlordAugmentDef> candidates = new List<LandlordAugmentDef>();
            for (int i = 0; i < Pool.Length; i++)
            {
                if (state.WeekIndex <= 3 && !Pool[i].GentleEarly) continue;
                candidates.Add(Pool[i]);
            }
            if (candidates.Count == 0) candidates.AddRange(Pool);

            int seed = (state.CampaignId.GetHashCode() * 17) ^ (state.WeekIndex * 521);
            System.Random rng = new System.Random(seed);
            LandlordAugmentDef picked = candidates[rng.Next(candidates.Count)];
            state.LandlordAugmentId = picked.Id;
            state.Save();

            if (HextechUI.Instance != null)
                HextechUI.Instance.ShowToast(
                    HextechLoc.T($"⚠ 房东亮出本周海克斯：{picked.NameZh}", $"⚠ Landlord Drew: {picked.NameEn}"),
                    HextechLoc.T($"{picked.EffectZh}（可在 F8 贿赂或做委托撕毁）", $"{picked.EffectEn} (Bribe or tear in F8)"),
                    new Color(0.72f, 0.24f, 0.24f));
        }

        public static bool IsActive(HextechState state, string id)
        {
            if (state == null || !IsEnabled() || state.LandlordTorn || state.LandlordAugmentId != id) return false;
            LandlordAugmentDef def = Get(id);
            if (def == null) return false;
            // 对应 4 级棱彩羁绊自动识破免疫！
            if (HextechSynergy.IsTier4Active(state, def.ImmuneSynergyId)) return false;
            return true;
        }

        public static bool IsImmuneBySynergy(HextechState state)
        {
            if (state == null || string.IsNullOrEmpty(state.LandlordAugmentId)) return false;
            LandlordAugmentDef def = Get(state.LandlordAugmentId);
            return def != null && HextechSynergy.IsTier4Active(state, def.ImmuneSynergyId);
        }

        public static bool TryBribe(HextechState state)
        {
            if (state == null || !PlayerStore.HasInstance || state.LandlordDowngraded || state.LandlordTorn) return false;
            LandlordAugmentDef def = Get(state.LandlordAugmentId);
            if (def == null || IsImmuneBySynergy(state)) return false;
            if (PlayerStore.Instance.playerCash < def.BribeCost)
            {
                if (HextechUI.Instance != null)
                    HextechUI.Instance.ShowToast(HextechLoc.T("资金不足", "Not Enough Cash"),
                        HextechLoc.T($"贿赂降级需要 {def.BribeCost}¢。", $"Need {def.BribeCost}¢ to bribe landlord."),
                        new Color(0.95f, 0.35f, 0.35f));
                return false;
            }
            PlayerStore.Instance.playerCash -= def.BribeCost;
            state.LandlordDowngraded = true;
            state.Save();
            HextechAudio.Play(HextechSfx.CardSelect);
            if (HextechUI.Instance != null)
                HextechUI.Instance.ShowToast(HextechLoc.T("贿赂成功 · 房东卡已降级", "Landlord Bribed!"),
                    HextechLoc.T(def.DowngradedZh, def.DowngradedEn),
                    new Color(0.95f, 0.80f, 0.35f));
            return true;
        }

        public static void OnCommissionCompleted(HextechState state, string commissionKey)
        {
            if (state == null || state.LandlordTorn || string.IsNullOrEmpty(state.LandlordAugmentId)) return;
            LandlordAugmentDef def = Get(state.LandlordAugmentId);
            if (def != null && def.TearCommissionKey == commissionKey)
            {
                state.LandlordTorn = true;
                state.Save();
                HextechAudio.Play(HextechSfx.PandoraJackpot);
                if (HextechUI.Instance != null)
                    HextechUI.Instance.ShowToast(HextechLoc.T("★ 撕毁房东海克斯！", "★ Landlord Augment Torn!"),
                        HextechLoc.T($"委托达成，已彻底撕毁本周房东的「{def.NameZh}」！", $"Commission tore up Landlord's [{def.NameEn}]!"),
                        new Color(0.32f, 0.88f, 0.72f));
            }
        }
    }
}
