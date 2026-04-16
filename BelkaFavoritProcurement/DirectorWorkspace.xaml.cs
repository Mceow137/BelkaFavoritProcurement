// DirectorWorkspace.xaml.cs
using System;
using System.Collections.Generic;
using System.Windows;
using System.Windows.Controls;

namespace BelkaFavoritProcurement
{
    public partial class DirectorWorkspace : UserControl
    {
        private User _user;
        private List<Contract> _pendingContracts;

        public DirectorWorkspace(User user)
        {
            InitializeComponent();
            _user = user;
            Loaded += (s, e) => LoadData();
        }

        
        private void LoadData()
        {
            try
            {
                _pendingContracts = BusinessData.GetContractsForSignature();
                dgContracts.ItemsSource = _pendingContracts;
                lblPendingCount.Text = _pendingContracts.Count.ToString();
                lblUserName.Text = _user.FullName;

                lblActiveCount.Text = BusinessData.GetActiveContractsCount().ToString();
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка загрузки: {ex.Message}", "Ошибка");
            }
        }

        private void dgContracts_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            var contract = dgContracts.SelectedItem as Contract;
            if (contract != null)
            {
                txtContractDetails.Text =
                    $"Договор №{contract.ContractNumber}\n" +
                    $"Дата: {contract.ContractDate:dd.MM.yyyy}\n" +
                    $"Поставщик: {contract.SupplierName}\n" +
                    $"Сумма: {contract.TotalAmount:N2} ₽\n" +
                    $"Условия поставки: {contract.DeliveryTerms}\n" +
                    $"Условия оплаты: {contract.PaymentTerms}\n" +
                    $"Создал: {contract.CreatedByName}";
            }
        }

        private void btnSign_Click(object sender, RoutedEventArgs e)
        {
            var contract = dgContracts.SelectedItem as Contract;
            if (contract == null)
            {
                MessageBox.Show("Выберите договор для подписания", "Информация");
                return;
            }

            var result = MessageBox.Show(
                $"Подписать договор №{contract.ContractNumber} на сумму {contract.TotalAmount:N2} ₽?",
                "Подтверждение", MessageBoxButton.YesNo, MessageBoxImage.Question);

            if (result == MessageBoxResult.Yes)
            {
                BusinessData.SignContract(contract.Id, _user.Id);
                LoadData();
                MessageBox.Show("✅ Договор подписан! Специалист по закупкам может создавать заказ.", "Успех");
            }
        }

        private void btnReject_Click(object sender, RoutedEventArgs e)
        {
            var contract = dgContracts.SelectedItem as Contract;
            if (contract == null) return;

            var dialog = new RejectReasonDialog();
            dialog.Owner = Window.GetWindow(this);

            if (dialog.ShowDialog() == true)
            {
                BusinessData.RejectContract(contract.Id, dialog.Reason);
                LoadData();
                MessageBox.Show("Договор отклонен", "Информация");
            }
        }

        private void btnRefresh_Click(object sender, RoutedEventArgs e)
        {
            LoadData();
        }
    }
}