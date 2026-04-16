// StorekeeperWorkspace.xaml.cs
using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Controls;


namespace BelkaFavoritProcurement
{
    public partial class StorekeeperWorkspace : UserControl
    {
        private User _user;
        private List<Nomenclature> _lowStockMaterials;
        private List<Nomenclature> _selectedForRequest = new List<Nomenclature>();

        public StorekeeperWorkspace(User user)
        {
            InitializeComponent();
            _user = user;
            Loaded += (s, e) => LoadData();
        }


        private void LoadData()
        {
            try
            {
                _lowStockMaterials = BusinessData.GetLowStockMaterials() ?? new List<Nomenclature>();
                dgLowStock.ItemsSource = _lowStockMaterials;
                lblLowStockCount.Text = _lowStockMaterials.Count.ToString();
                lblUserName.Text = _user.FullName;

                // Загружаем заказы для кладовщика
                var orders = BusinessData.GetOrdersForStorekeeper() ?? new List<Order>();

                // ОТЛАДКА
                System.Diagnostics.Debug.WriteLine($"Orders count: {orders.Count}");
                foreach (var o in orders)
                {
                    System.Diagnostics.Debug.WriteLine($"Order: {o.OrderNumber}, Status: {o.Status}, Expected: {o.ExpectedDeliveryDate}");
                }

                dgPendingDeliveries.ItemsSource = orders;
                lblPendingDeliveries.Text = orders.Count.ToString();

                lblSelectedCount.Text = _selectedForRequest.Count.ToString();
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка загрузки: {ex.Message}", "Ошибка");
            }
        }

        private void btnCheckStock_Click(object sender, RoutedEventArgs e)
        {
            LoadData();
            MessageBox.Show($"Проверка склада выполнена.\nНайдено материалов с низким запасом: {_lowStockMaterials.Count}",
                "Результат проверки", MessageBoxButton.OK, MessageBoxImage.Information);
        }

        private void btnSelectAll_Click(object sender, RoutedEventArgs e)
        {
            _selectedForRequest.Clear();
            _selectedForRequest.AddRange(_lowStockMaterials);
            UpdateSelectedInfo();
        }

        private void btnAddToRequest_Click(object sender, RoutedEventArgs e)
        {
            var material = (sender as Button)?.Tag as Nomenclature;
            if (material != null && !_selectedForRequest.Contains(material))
            {
                _selectedForRequest.Add(material);
                UpdateSelectedInfo();
            }
        }

        private void UpdateSelectedInfo()
        {
            lblSelectedCount.Text = $"Выбрано: {_selectedForRequest.Count}";
            btnCreateRequest.IsEnabled = _selectedForRequest.Count > 0;
        }

        private void btnCreateRequest_Click(object sender, RoutedEventArgs e)
        {
            if (_selectedForRequest.Count == 0)
            {
                MessageBox.Show("Выберите материалы для заявки", "Информация");
                return;
            }

            var dialog = new CreateRequestDialog(_user, _selectedForRequest);
            dialog.Owner = Window.GetWindow(this);

            if (dialog.ShowDialog() == true)
            {
                _selectedForRequest.Clear();
                UpdateSelectedInfo();
                LoadData();
                MessageBox.Show("✅ Заявка на закупку создана и отправлена специалисту по закупкам!",
                    "Успех", MessageBoxButton.OK, MessageBoxImage.Information);
            }
        }

        private void btnReceiveDelivery_Click(object sender, RoutedEventArgs e)
        {
            var order = dgPendingDeliveries.SelectedItem as Order;
            if (order == null)
            {
                MessageBox.Show("Выберите поставку для приемки", "Информация");
                return;
            }

            var dialog = new ReceiveDeliveryDialog(_user, order.Id);
            dialog.Owner = Window.GetWindow(this);

            if (dialog.ShowDialog() == true)
            {
                LoadData();
                MessageBox.Show("✅ Поставка принята! Остатки на складе обновлены.",
                    "Успех", MessageBoxButton.OK, MessageBoxImage.Information);
            }
        }

        private void btnRefresh_Click(object sender, RoutedEventArgs e)
        {
            LoadData();
        }
    }
}