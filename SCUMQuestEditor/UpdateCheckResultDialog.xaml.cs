using System.Diagnostics;
using System.Windows;
using System.Windows.Input;

namespace SCUMQuestEditor
{
    public partial class UpdateCheckResultDialog : Window
    {
        public string DialogTitle { get => Title; set => Title = value; }
        public string DialogMessage { get; set; } = "";
        public string? DialogLinkUrl { get; set; }

        public bool? Result { get; private set; }

        /// <summary>
        /// True when the user clicked the "Update" button (three-button mode).
        /// </summary>
        public bool UpdateChosen { get; private set; }

        public UpdateCheckResultDialog(string title, string message, string? linkUrl = null, bool showYesNo = false,
            string yesText = "Go To Release", string noText = "Cancel", bool showUpdate = false)
        {
            InitializeComponent();
            DataContext = this;
            DialogTitle = title;
            DialogMessage = message;
            DialogLinkUrl = linkUrl;

            BtnYes.Content = yesText;
            BtnNo.Content = noText;

            if (!string.IsNullOrEmpty(linkUrl))
            {
                LblUrl.Visibility = Visibility.Visible;
            }

            if (showYesNo)
            {
                BtnYes.Visibility = Visibility.Visible;
                BtnNo.Visibility = Visibility.Visible;
                BtnOk.Visibility = Visibility.Collapsed;
            }

            if (showUpdate)
            {
                // Three-button mode: Update / Go To Release / Cancel.
                // The extra button needs more width than the default 320.
                Width = 430;
                BtnUpdate.Visibility = Visibility.Visible;
            }
        }

        private void LblUrl_MouseLeftButtonDown(object sender, MouseButtonEventArgs e)
        {
            if (!string.IsNullOrEmpty(DialogLinkUrl))
            {
                Process.Start(new ProcessStartInfo(DialogLinkUrl) { UseShellExecute = true });
            }
        }

        private void BtnOk_Click(object sender, RoutedEventArgs e)
        {
            Result = true;
            DialogResult = true;
            Close();
        }

        private void BtnUpdate_Click(object sender, RoutedEventArgs e)
        {
            UpdateChosen = true;
            Result = true;
            DialogResult = true;
            Close();
        }

        private void BtnYes_Click(object sender, RoutedEventArgs e)
        {
            Result = true;
            DialogResult = true;
            Close();
        }

        private void BtnNo_Click(object sender, RoutedEventArgs e)
        {
            Result = false;
            DialogResult = false;
            Close();
        }
    }
}
