#nullable enable
using System.Text.Json.Serialization;

namespace SCUMQuestEditor.Models
{
    public class AppSettings
    {
        public string FileNameFormat { get; set; } = "T{tier}_{trader}_{title}";
        public string PrimaryColor { get; set; } = "BlueGrey";
        public string SecondaryColor { get; set; } = "Green";
        public string ErrorHighlightColor { get; set; } = "Red";
        public bool DarkMode { get; set; } = true;
        /// <summary>
        /// When true, the app checks GitHub for a newer release on startup and
        /// shows the update dialog if one is available. Disabled by default.
        /// </summary>
        public bool CheckForUpdatesOnStartup { get; set; } = false;
    }
}
