
using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Controls;

namespace BelkaFavoritProcurement
{
    public partial class OrdersPage : UserControl
    {
        private List<Order> _allOrders;

        public OrdersPage()
        {
            InitializeComponent();
            Loaded += (s, e) => LoadData();
        }

        private void LoadData()
        {
            try
            {
                _allOrders = BusinessData.GetOrdersForDelivery();
                // Добавляем все статусы
                dgOrders.ItemsSource = _allOrders;
                lblRecordCount.Text = $"Записей: {_allOrders.Count}";
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка загрузки заказов: {ex.Message}", "Ошибка");
            }
        }

        private void cmbStatus_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            if (_allOrders == null) return;

            if (cmbStatus.SelectedIndex == 0)
            {
                dgOrders.ItemsSource = _allOrders;
            }
            else
            {
                var status = (cmbStatus.SelectedItem as ComboBoxItem)?.Tag?.ToString();
                var filtered = _allOrders.Where(o => o.Status == status).ToList();
                dgOrders.ItemsSource = filtered;
            }
        }

        private void btnRefresh_Click(object sender, RoutedEventArgs e) => LoadData();

        private void btnNewOrder_Click(object sender, RoutedEventArgs e)
        {
            MessageBox.Show("Создание заказа (в разработке)", "Информация");
        }

        private void btnViewOrder_Click(object sender, RoutedEventArgs e)
        {
            var btn = sender as Button;
            if (btn?.Tag != null)
            {
                int orderId = Convert.ToInt32(btn.Tag);
                var order = BusinessData.GetOrderWithItems(orderId);

                string message = $"Заказ №{order.OrderNumber}\n" +
                                $"Поставщик: {order.SupplierName}\n" +
                                $"Статус: {order.Status}\n" +
                                $"Позиций: {order.Items.Count}\n" +
                                $"Сумма: {order.TotalAmount:N2} ₽";

                MessageBox.Show(message, "Детали заказа");
            }
        }
    }
}