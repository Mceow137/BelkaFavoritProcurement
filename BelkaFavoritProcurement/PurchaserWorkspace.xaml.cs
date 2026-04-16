// PurchaserWorkspace.xaml.cs - ПОЛНОСТЬЮ ИСПРАВЛЕННАЯ ВЕРСИЯ
using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Controls;


namespace BelkaFavoritProcurement
{
    public partial class PurchaserWorkspace : UserControl
    {
        private User _user;
        private List<PurchaseRequest> _pendingRequests;
        private List<Contract> _signedContracts;
        private List<Order> _allOrders;
        private PurchaseRequest _selectedRequest;
        private Contract _selectedContract;

        public PurchaserWorkspace(User user)
        {
            InitializeComponent();
            _user = user;
            Loaded += (s, e) => LoadData();
        }

        private void LoadData()
        {
            try
            {
                // Заявки
                _pendingRequests = BusinessData.GetPendingRequests() ?? new List<PurchaseRequest>();
                dgRequests.ItemsSource = _pendingRequests;
                lblPendingRequests.Text = _pendingRequests.Count.ToString();

                // Подписанные договоры
                _signedContracts = BusinessData.GetSignedContracts() ?? new List<Contract>();
                dgSignedContracts.ItemsSource = _signedContracts;
                lblSignedContracts.Text = _signedContracts.Count.ToString();

                System.Diagnostics.Debug.WriteLine($"Loaded {_signedContracts.Count} signed contracts");

                // Договоры на подписи
                var pendingContracts = BusinessData.GetContractsForSignature() ?? new List<Contract>();
                lblPendingSignatures.Text = pendingContracts.Count.ToString();

                // Все заказы
                _allOrders = BusinessData.GetAllOrders() ?? new List<Order>();
                dgOrders.ItemsSource = _allOrders;
                lblActiveOrders.Text = _allOrders.Count(o => o.Status != "Completed" && o.Status != "Cancelled").ToString();

                lblUserName.Text = _user.FullName;
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка загрузки: {ex.Message}", "Ошибка");
            }
        }

        private void TabControl_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            if (IsLoaded) LoadData();
        }

        private void btnRefresh_Click(object sender, RoutedEventArgs e)
        {
            LoadData();
        }

        // ========== ЗАЯВКИ ==========
        private void dgRequests_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            _selectedRequest = dgRequests.SelectedItem as PurchaseRequest;
            lblSelectedRequest.Text = _selectedRequest != null
                ? $"Выбрана заявка №{_selectedRequest.RequestNumber}"
                : "Заявка не выбрана";
        }

        private void dgRequests_MouseDoubleClick(object sender, System.Windows.Input.MouseButtonEventArgs e)
        {
            if (_selectedRequest != null) ProcessRequest(_selectedRequest);
        }

        private void btnProcessSelected_Click(object sender, RoutedEventArgs e)
        {
            if (_selectedRequest == null)
            {
                MessageBox.Show("Выберите заявку из таблицы", "Информация");
                return;
            }
            ProcessRequest(_selectedRequest);
        }

        private void btnProcessRequest_Click(object sender, RoutedEventArgs e)
        {
            var button = sender as Button;
            if (button?.Tag is PurchaseRequest request)
            {
                ProcessRequest(request);
            }
        }

        private void ProcessRequest(PurchaseRequest request)
        {
            try
            {
                var dialog = new ProcessRequestDialog(_user, request.Id);
                dialog.Owner = Window.GetWindow(this);

                if (dialog.ShowDialog() == true)
                {
                    LoadData();
                    MessageBox.Show("✅ Договор создан и отправлен на подпись директору!", "Успех");
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка: {ex.Message}", "Ошибка");
            }
        }

        // ========== ДОГОВОРЫ ==========
        private void dgContracts_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            _selectedContract = dgSignedContracts.SelectedItem as Contract;
            lblSelectedContract.Text = _selectedContract != null
                ? $"Выбран договор №{_selectedContract.ContractNumber}"
                : "Договор не выбран";
        }

        private void dgContracts_MouseDoubleClick(object sender, System.Windows.Input.MouseButtonEventArgs e)
        {
            if (_selectedContract != null) CreateOrderFromContract(_selectedContract);
        }

        private void btnCreateOrderFromSelected_Click(object sender, RoutedEventArgs e)
        {
            if (_selectedContract == null)
            {
                MessageBox.Show("Выберите договор из таблицы", "Информация");
                return;
            }
            CreateOrderFromContract(_selectedContract);
        }

        private void btnCreateOrder_Click(object sender, RoutedEventArgs e)
        {
            var button = sender as Button;
            if (button?.Tag is Contract contract)
            {
                CreateOrderFromContract(contract);
            }
        }

        private void CreateOrderFromContract(Contract contract)
        {
            try
            {
                var dialog = new CreateOrderDialog(_user, contract);
                dialog.Owner = Window.GetWindow(this);

                if (dialog.ShowDialog() == true)
                {
                    LoadData();
                    MessageBox.Show("✅ Заказ создан!", "Успех");
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка: {ex.Message}", "Ошибка");
            }
        }

        // ========== ЗАКАЗЫ ==========
        private void btnSendOrder_Click(object sender, RoutedEventArgs e)
        {
            var btn = sender as Button;
            if (btn?.Tag != null)
            {
                int orderId = Convert.ToInt32(btn.Tag);
                BusinessData.SendOrderToSupplier(orderId);
                LoadData();
                MessageBox.Show("✅ Заказ отправлен поставщику!", "Успех");
            }
        }

        private void btnConfirmOrder_Click(object sender, RoutedEventArgs e)
        {
            var btn = sender as Button;
            if (btn?.Tag != null)
            {
                int orderId = Convert.ToInt32(btn.Tag);
                var order = _allOrders.FirstOrDefault(o => o.Id == orderId);

                if (order != null)
                {
                    var dialog = new ConfirmOrderDialog(order);
                    dialog.Owner = Window.GetWindow(this);
                    if (dialog.ShowDialog() == true)
                    {
                        BusinessData.ConfirmOrder(orderId, dialog.ExpectedDeliveryDate);
                        LoadData();
                        MessageBox.Show("✅ Заказ подтвержден!", "Успех");
                    }
                }
            }
        }

        private void btnShipOrder_Click(object sender, RoutedEventArgs e)
        {
            var btn = sender as Button;
            if (btn?.Tag != null)
            {
                int orderId = Convert.ToInt32(btn.Tag);
                BusinessData.ShipOrder(orderId);
                LoadData();
                MessageBox.Show("✅ Заказ в пути!", "Успех");
            }
        }

        private void btnViewOrder_Click(object sender, RoutedEventArgs e)
        {
            var btn = sender as Button;
            if (btn?.Tag != null)
            {
                int orderId = Convert.ToInt32(btn.Tag);
                var order = BusinessData.GetOrderById(orderId);

                if (order != null)
                {
                    string message = $"Заказ №{order.OrderNumber}\n" +
                                    $"Поставщик: {order.SupplierName}\n" +
                                    $"Статус: {order.Status}\n" +
                                    $"Сумма: {order.TotalAmount:N2} ₽";
                    MessageBox.Show(message, "Детали заказа");
                }
            }
        }
    }
}