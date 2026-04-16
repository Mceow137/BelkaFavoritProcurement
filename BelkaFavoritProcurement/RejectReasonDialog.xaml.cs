// RejectReasonDialog.xaml.cs
using System.Windows;

namespace BelkaFavoritProcurement
{
    public partial class RejectReasonDialog : Window
    {
        public string Reason { get; private set; }

        public RejectReasonDialog()
        {
            InitializeComponent();
        }

        private void btnOk_Click(object sender, RoutedEventArgs e)
        {
            if (string.IsNullOrWhiteSpace(txtReason.Text))
            {
                MessageBox.Show("Укажите причину отклонения", "Проверка",
                    MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            Reason = txtReason.Text;
            DialogResult = true;
            Close();
        }

        private void btnCancel_Click(object sender, RoutedEventArgs e)
        {
            DialogResult = false;
            Close();
        }
    }
}