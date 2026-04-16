// CreateOrderDialog.xaml.cs
using System;
using System.Windows;


namespace BelkaFavoritProcurement
{
    public partial class CreateOrderDialog : Window
    {
        private User _user;
        private Contract _contract;

        public CreateOrderDialog(User user, Contract contract)
        {
            InitializeComponent();
            _user = user;
            _contract = contract;
            Loaded += (s, e) => Initialize();
        }

        private void Initialize()
        {
            txtOrderNumber.Text = $"ЗАК-{DateTime.Now:yyyyMM}-{new Random().Next(100, 999)}";
            dpOrderDate.SelectedDate = DateTime.Now;
            dpExpectedDate.SelectedDate = DateTime.Now.AddDays(14);

            txtContractInfo.Text = $"Договор №{_contract.ContractNumber} от {_contract.ContractDate:dd.MM.yyyy}";
            txtSupplier.Text = _contract.SupplierName;
            txtTotalAmount.Text = $"{_contract.TotalAmount:N2} ₽";
            txtDeliveryTerms.Text = _contract.DeliveryTerms;
            txtPaymentTerms.Text = _contract.PaymentTerms;
        }

        private void btnCreate_Click(object sender, RoutedEventArgs e)
        {
            if (dpExpectedDate.SelectedDate == null)
            {
                MessageBox.Show("Укажите ожидаемую дату поставки", "Проверка");
                return;
            }

            try
            {
                var order = new Order
                {
                    OrderNumber = txtOrderNumber.Text,
                    OrderDate = dpOrderDate.SelectedDate ?? DateTime.Now,
                    ContractId = _contract.Id,
                    SupplierId = _contract.SupplierId,
                    CreatedBy = _user.Id,
                    ExpectedDeliveryDate = dpExpectedDate.SelectedDate,
                    Status = "Draft",
                    Notes = txtNotes.Text
                };

                int orderId = BusinessData.CreateOrderFromContract(order);

                if (orderId > 0)
                {
                    DialogResult = true;
                    Close();
                }
                else
                {
                    MessageBox.Show("Не удалось создать заказ", "Ошибка");
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка создания заказа: {ex.Message}", "Ошибка");
            }
        }

        private void btnCancel_Click(object sender, RoutedEventArgs e)
        {
            DialogResult = false;
            Close();
        }
    }
}