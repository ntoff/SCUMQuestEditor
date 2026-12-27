#nullable enable
using System.Collections.Generic;
using System.Text.Json.Serialization;

namespace SCUMQuestEditor.Models
{
    public class SkillReward
    {
        public string Skill { get; set; } = "";
        public double Experience { get; set; } = 0;
    }

    public class TradeDealReward
    {
        public string Item { get; set; } = "";
        public double Price { get; set; } = 0;
        public int Amount { get; set; } = 1;
        public double Fame { get; set; } = 0;
        public bool AllowExcluded { get; set; } = false;
    }

    public class RewardPool
    {
        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingDefault)]
        public int CurrencyNormal { get; set; } = 0;

        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingDefault)]
        public int CurrencyGold { get; set; } = 0;

        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingDefault)]
        public int Fame { get; set; } = 0;

        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        public List<SkillReward>? Skills { get; set; } = null;

        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        public List<TradeDealReward>? TradeDeals { get; set; } = null;

        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        public List<string>? RewardItems { get; set; } = null;
    }

    public class TradeDeal
    {
        public string AssociatedNpc { get; set; } = "";
        public int Tier { get; set; }
        public string Title { get; set; } = "";
        public string Description { get; set; } = "";

        /// <summary>
        /// When true, the quest uses an absolute StartDateTimeUtc/EndDateTimeUtc window
        /// instead of TimeLimitHours. Omitted from JSON when false (the game default).
        /// </summary>
        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingDefault)]
        public bool UseDateTimeInsteadOfTimeLimit { get; set; }

        /// <summary>UTC window start, format "yyyy-MM-dd'T'HH:mm:ss". Omitted when null.</summary>
        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        public string? StartDateTimeUtc { get; set; }

        /// <summary>UTC window end, format "yyyy-MM-dd'T'HH:mm:ss". Omitted when null.</summary>
        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        public string? EndDateTimeUtc { get; set; }

        /// <summary>
        /// Game key (present in SCUM 1.3.6 server/client binaries). Written ONLY when explicitly
        /// false (editor: "Don't show in quest books"). null/absent = game default (quest participates).
        /// </summary>
        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        public bool? ParticipatesInQuestPools { get; set; }

        /// <summary>
        /// Game key (present in SCUM 1.3.6 server/client binaries). Written ONLY when explicitly
        /// false (editor: "Don't count towards trader progression"). null/absent = game default (counts).
        /// </summary>
        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        public bool? CountsTowardsNPCProgression { get; set; }

        /// <summary>Hours until failure. Omitted from JSON when 0 (fixed-window mode omits it entirely, matching the verified game JSON).</summary>
        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingDefault)]
        public double TimeLimitHours { get; set; }
        public List<RewardPool> RewardPool { get; set; } = new List<RewardPool>();
        public List<Condition> Conditions { get; set; } = new List<Condition>();
    }
}
