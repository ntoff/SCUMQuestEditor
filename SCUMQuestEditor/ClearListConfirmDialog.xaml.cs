using System.Windows;

namespace SCUMQuestEditor
{
    public partial class ClearListConfirmDialog : Window
    {
        public bool Confirm => _confirm;
        private bool _confirm;

        public ClearListConfirmDialog()
        {
            InitializeComponent();
            _confirm = false;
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
            DialogResult = false;
            Close();
        }

        protected override void OnClosing(System.ComponentModel.CancelEventArgs e)
        {
            // Only set _confirm for non-button closes (X button, Alt+F4)
            // When a button is clicked we already set both _confirm and DialogResult
            if (!DialogResult.HasValue)
            {
                _confirm = false;
            }
            base.OnClosing(e);
        }
    }
}
