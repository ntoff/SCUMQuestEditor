using System.Windows;

namespace SCUMQuestEditor
{
    public partial class SaveValidationDialog : Window
    {
        public SaveValidationDialog(string message, string title = "Cannot Save Quest")
        {
            InitializeComponent();
            TxtTitle.Text = title;
            TxtMessage.Text = message;

            // Grow the dialog when the message contains several lines so nothing is clipped.
            int lineCount = message.Split('\n').Length;
            if (lineCount > 4)
            {
                Height = Math.Min(280 + (lineCount - 4) * 22, 560);
            }
        }

        private void BtnOk_Click(object sender, RoutedEventArgs e)
        {
            DialogResult = true;
            Close();
        }
    }
}
