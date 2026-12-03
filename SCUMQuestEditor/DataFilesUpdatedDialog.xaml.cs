using System.Windows;

namespace SCUMQuestEditor
{
    public partial class DataFilesUpdatedDialog : Window
    {
        public bool Successful => _successful;
        private readonly bool _successful;

        public DataFilesUpdatedDialog(bool successful)
        {
            InitializeComponent();
            _successful = successful;

            if (successful)
            {
                // Success state - keep the success icon and styling
                BtnOk.Content = "OK";
                Title = "Data Files Updated";
            }
            else
            {
                LblFiles.Text = "The data files have been partially updated. Some files may have failed to download. Please check the log for details:";

                Title = "Partial Update";
                BtnOk.Content = "Close";
            }
        }

        private void BtnOk_Click(object sender, RoutedEventArgs e)
        {
            DialogResult = true;
            Close();
        }
    }
}
