using System.Windows;

namespace SCUMQuestEditor
{
    public partial class DataFilesUpdateConfirmDialog : Window
    {
        public bool Confirm => _confirm;
        private bool _confirm;

        public DataFilesUpdateConfirmDialog()
        {
            InitializeComponent();
        }

        private void BtnYes_Click(object sender, RoutedEventArgs e)
        {
            _confirm = true;
            DialogResult = true;
            Close();
        }

        private void BtnNo_Click(object sender, RoutedEventArgs e)
        {
            _confirm = false;
            DialogResult = true;
            Close();
        }
    }
}
