
using System.Windows;

namespace BelkaFavoritProcurement
{
    public partial class SupplierMaterialsDialog : Window
    {
        private int _supplierId;

        public SupplierMaterialsDialog(int supplierId)
        {
            InitializeComponent();
            _supplierId = supplierId;
            Title = $"Материалы поставщика (ID: {supplierId})";
        }

        private void btnClose_Click(object sender, RoutedEventArgs e)
        {
            Close();
        }
    }
}