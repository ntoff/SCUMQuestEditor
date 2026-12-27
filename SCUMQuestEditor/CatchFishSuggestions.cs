using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;

namespace SCUMQuestEditor
{
    /// <summary>
    /// Suggestion lists for the CatchFish condition editors.
    /// Fish and bait names come from the Harbourmaster section of _data/TradeItems.json
    /// (trader inventory, i.e. valid #SpawnItem names). Rods are not sold by traders,
    /// so they are listed from the game's fishing item set.
    /// </summary>
    public static class CatchFishSuggestions
    {
        private static List<string>? _fish;
        private static List<string>? _bait;

        public static List<string> Fish => _fish ??= LoadTraderItems("Fish_");

        public static List<string> Bait => _bait ??= LoadTraderItems("FishingBait");

        public static List<string> Rods { get; } = new List<string>
        {
            "ImprovisedFishingRod",
            "FishingRod",
            "FishingRod_A",
            "FishingRod_B",
        };

        private static List<string> LoadTraderItems(string prefix)
        {
            try
            {
                string path = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "_data", "TradeItems.json");
                if (!File.Exists(path)) return new List<string>();

                using System.Text.Json.JsonDocument doc = System.Text.Json.JsonDocument.Parse(File.ReadAllText(path));
                var result = new List<string>();
                foreach (System.Text.Json.JsonElement trader in doc.RootElement.EnumerateArray())
                {
                    if (trader.TryGetProperty("TraderName", out System.Text.Json.JsonElement name) &&
                        name.GetString() == "Harbourmaster" &&
                        trader.TryGetProperty("Children", out System.Text.Json.JsonElement children) &&
                        children.ValueKind == System.Text.Json.JsonValueKind.Array)
                    {
                        foreach (System.Text.Json.JsonElement child in children.EnumerateArray())
                        {
                            string item = child.GetString() ?? "";
                            if (item.StartsWith(prefix, StringComparison.Ordinal))
                            {
                                result.Add(item);
                            }
                        }
                        break;
                    }
                }
                result.Sort();
                return result;
            }
            catch
            {
                return new List<string>();
            }
        }
    }
}
