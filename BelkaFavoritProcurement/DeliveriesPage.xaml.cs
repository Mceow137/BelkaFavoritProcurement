// DeliveriesPage.xaml.cs
using System;
using System.Collections.Generic;
using System.Windows;
using System.Windows.Controls;

namespace BelkaFavoritProcurement
{
    public partial class DeliveriesPage : UserControl
    {
        private List<Order> _pendingDeliveries;

        public DeliveriesPage()
        {
            InitializeComponent();
            Loaded += (s, e) => LoadData();
        }

        private void LoadData()
        {
            try
            {
                _pendingDeliveries = BusinessData.GetOrdersForDelivery();
                dgDeliveries.ItemsSource = _pendingDeliveries;
                lblRecordCount.Text = $"Записей: {_pendingDeliveries.Count}";
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка загрузки поставок: {ex.Message}", "Ошибка");
            }
        }

        private void btnRefresh_Click(object sender, RoutedEventArgs e) => LoadData();

        private void btnReceive_Click(object sender, RoutedEventArgs e)
        {
            var btn = sender as Button;
            if (btn?.Tag != null)
            {
                int orderId = Convert.ToInt32(btn.Tag);
                var user = new User { Id = 1, FullName = "Кладовщик" }; // Нужно получить текущего пользователя

                var dialog = new ReceiveDeliveryDialog(user, orderId);
                dialog.Owner = Window.GetWindow(this);
                if (dialog.ShowDialog() == true)
                {
                    LoadData();
                    MessageBox.Show("✅ Поставка принята!", "Успех");
                }
            }
        }
    }
}