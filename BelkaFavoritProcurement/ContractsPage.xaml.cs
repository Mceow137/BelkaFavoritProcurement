
using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Controls;

namespace BelkaFavoritProcurement
{
    public partial class ContractsPage : UserControl
    {
        private List<Contract> _allContracts;

        public ContractsPage()
        {
            InitializeComponent();
            Loaded += (s, e) => LoadData();
        }

        private void LoadData()
        {
            try
            {
                _allContracts = BusinessData.GetContractsForSignature();
                // Добавляем все договоры
                dgContracts.ItemsSource = _allContracts;
                lblRecordCount.Text = $"Записей: {_allContracts.Count}";
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка загрузки договоров: {ex.Message}", "Ошибка");
            }
        }

        private void cmbStatus_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            if (_allContracts == null) return;

            if (cmbStatus.SelectedIndex == 0)
            {
                dgContracts.ItemsSource = _allContracts;
            }
            else
            {
                var status = (cmbStatus.SelectedItem as ComboBoxItem)?.Tag?.ToString();
                var filtered = _allContracts.Where(c => c.Status == status).ToList();
                dgContracts.ItemsSource = filtered;
            }
        }

        private void btnRefresh_Click(object sender, RoutedEventArgs e) => LoadData();

        private void btnNewContract_Click(object sender, RoutedEventArgs e)
        {
            MessageBox.Show("Создание договора (в разработке)", "Информация");
        }

        private void btnViewContract_Click(object sender, RoutedEventArgs e)
        {
            var btn = sender as Button;
            if (btn?.Tag != null)
            {
                int contractId = Convert.ToInt32(btn.Tag);
                var contract = _allContracts.FirstOrDefault(c => c.Id == contractId);

                if (contract != null)
                {
                    string message = $"Договор №{contract.ContractNumber}\n" +
                                    $"Дата: {contract.ContractDate:dd.MM.yyyy}\n" +
                                    $"Поставщик: {contract.SupplierName}\n" +
                                    $"Сумма: {contract.TotalAmount:N2} ₽\n" +
                                    $"Статус: {contract.Status}\n" +
                                    $"Условия: {contract.DeliveryTerms}";

                    MessageBox.Show(message, "Детали договора");
                }
            }
        }
    }
}