// ConfirmOrderDialog.xaml.cs
using System;
using System.Windows;


namespace BelkaFavoritProcurement
{
    public partial class ConfirmOrderDialog : Window
    {
        public DateTime ExpectedDeliveryDate { get; private set; }

        public ConfirmOrderDialog(Order order)
        {
            InitializeComponent();
            Title = $"Подтверждение заказа №{order.OrderNumber}";
            txtOrderInfo.Text = $"Заказ №{order.OrderNumber}\nПоставщик: {order.SupplierName}";
            dpExpectedDate.SelectedDate = DateTime.Now.AddDays(14);
        }

        private void btnOk_Click(object sender, RoutedEventArgs e)
        {
            if (dpExpectedDate.SelectedDate == null)
            {
                MessageBox.Show("Укажите ожидаемую дату поставки", "Проверка");
                return;
            }

            ExpectedDeliveryDate = dpExpectedDate.SelectedDate.Value;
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