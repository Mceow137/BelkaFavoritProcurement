// ProcessRequestDialog.xaml.cs
using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;
using System.Windows;

namespace BelkaFavoritProcurement
{
    public partial class ProcessRequestDialog : Window
    {
        private User _user;
        private int _requestId;
        private PurchaseRequest _request;
        private List<Supplier> _suppliers;
        private ObservableCollection<ContractItemModel> _items;

        public ProcessRequestDialog(User user, int requestId)
        {
            InitializeComponent();
            _user = user;
            _requestId = requestId;
            _items = new ObservableCollection<ContractItemModel>();
            Loaded += (s, e) => Initialize();
        }

        private void Initialize()
        {
            _request = BusinessData.GetRequestWithItems(_requestId);
            _suppliers = BusinessData.GetAllSuppliers();

            txtRequestInfo.Text = $"Заявка №{_request.RequestNumber} от {_request.RequestDate:dd.MM.yyyy}";
            txtCreatedBy.Text = _request.CreatedByName;

            cmbSupplier.ItemsSource = _suppliers;
            cmbSupplier.DisplayMemberPath = "Name";
            cmbSupplier.SelectedValuePath = "Id";

            // Заполняем позиции из заявки
            foreach (var item in _request.Items)
            {
                _items.Add(new ContractItemModel
                {
                    NomenclatureId = item.NomenclatureId,
                    NomenclatureName = item.NomenclatureName,
                    UnitShortName = item.UnitShortName,
                    Quantity = item.RequiredQuantity,
                    Price = 0
                });
            }

            dgItems.ItemsSource = _items;

            txtContractNumber.Text = $"ДОГ-{DateTime.Now:yyyyMM}-{new Random().Next(100, 999)}";
            dpContractDate.SelectedDate = DateTime.Now;
        }

        private void cmbSupplier_SelectionChanged(object sender, System.Windows.Controls.SelectionChangedEventArgs e)
        {
            if (cmbSupplier.SelectedItem != null)
            {
                var supplier = cmbSupplier.SelectedItem as Supplier;
                txtSupplierInfo.Text = $"Контакт: {supplier.ContactPerson}, Тел: {supplier.Phone}";
            }
        }

        private void btnFindSupplier_Click(object sender, RoutedEventArgs e)
        {
            if (_request.Items.Count > 0)
            {
                var materialId = _request.Items[0].NomenclatureId;
                var suppliers = BusinessData.GetSuppliersForMaterial(materialId);

                if (suppliers.Any())
                {
                    cmbSupplier.ItemsSource = suppliers;
                    cmbSupplier.SelectedIndex = 0;
                    MessageBox.Show($"Найдено {suppliers.Count} поставщиков для этого материала",
                        "Поиск поставщиков", MessageBoxButton.OK, MessageBoxImage.Information);
                }
                else
                {
                    MessageBox.Show("Поставщики для данного материала не найдены",
                        "Поиск поставщиков", MessageBoxButton.OK, MessageBoxImage.Warning);
                }
            }
        }

        private void UpdateTotals()
        {
            decimal total = _items.Sum(i => i.Quantity * i.Price);
            lblTotalAmount.Text = $"ИТОГО: {total:N2} ₽";
        }

        private void btnCreateContract_Click(object sender, RoutedEventArgs e)
        {
            if (cmbSupplier.SelectedItem == null)
            {
                MessageBox.Show("Выберите поставщика", "Проверка");
                return;
            }

            if (!_items.All(i => i.Price > 0))
            {
                MessageBox.Show("Укажите цены для всех позиций", "Проверка");
                return;
            }

            try
            {
                var contract = new Contract
                {
                    ContractNumber = txtContractNumber.Text,
                    ContractDate = dpContractDate.SelectedDate ?? DateTime.Now,
                    RequestId = _requestId,
                    SupplierId = ((Supplier)cmbSupplier.SelectedItem).Id,
                    CreatedBy = _user.Id,
                    DeliveryTerms = txtDeliveryTerms.Text,
                    PaymentTerms = txtPaymentTerms.Text,
                    Notes = txtNotes.Text,
                    Items = _items.Select(i => new ContractItem
                    {
                        NomenclatureId = i.NomenclatureId,
                        Quantity = i.Quantity,
                        Price = i.Price
                    }).ToList()
                };

                contract.TotalAmount = _items.Sum(i => i.Quantity * i.Price);

                int contractId = BusinessData.CreateContract(contract);

                if (chkSendForSignature.IsChecked == true)
                {
                    BusinessData.SendContractForSignature(contractId);
                    MessageBox.Show("✅ Договор создан и отправлен на подпись директору!",
                        "Успех", MessageBoxButton.OK, MessageBoxImage.Information);
                }
                else
                {
                    MessageBox.Show("✅ Договор создан (черновик)",
                        "Успех", MessageBoxButton.OK, MessageBoxImage.Information);
                }

                DialogResult = true;
                Close();
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка создания договора: {ex.Message}", "Ошибка");
            }
        }

        private void btnCancel_Click(object sender, RoutedEventArgs e)
        {
            DialogResult = false;
            Close();
        }
    }

    public class ContractItemModel
    {
        public int NomenclatureId { get; set; }
        public string NomenclatureName { get; set; }
        public string UnitShortName { get; set; }
        public decimal Quantity { get; set; }
        public decimal Price { get; set; }
        public decimal Amount => Quantity * Price;
    }
}