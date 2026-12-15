using System;
using System.Collections.Generic;

namespace DeepSpaceHextech
{
    /// <summary>
    /// 平衡参数表：零 System.IO 依赖，严格满足官方 ModScanner 零敏感权限规范。
    /// </summary>
    public sealed class HextechBalanceConfig
    {
        public static HextechBalanceConfig Current { get; private set; } = new HextechBalanceConfig();

        public float PandoraJackpotChance = 0.20f;
        public float PandoraSynergyJackpotBonus = 0.05f;
        public float PandoraGainChance = 0.50f;
        public float PandoraLossChance = 0.20f;

        public float InterestRate = 0.03f;
        public int InterestCap = 300;
        public float FirstBloodBonus = 0.20f;
        public float AppraisalDividendRate = 0.10f;
        public float ScrapAlchemyBonus = 0.40f;
        public float ArmsDealerPriceBonus = 0.15f;
        public float ArmsDealerFreeCraftChance = 0.15f;
        public float PrismTicketFreeRefreshChance = 0.45f;
        public int CyberOverdraftLimit = 2000;
        public float CyberOverdraftDailyInterest = 0.05f;

        public List<string> DisabledAugmentIds = new List<string>();

        public static void LoadOrCreate()
        {
            if (Current == null) Current = new HextechBalanceConfig();
        }

        public bool IsDisabled(string id)
        {
            return !string.IsNullOrEmpty(id) && DisabledAugmentIds != null && DisabledAugmentIds.Contains(id);
        }
    }
}
