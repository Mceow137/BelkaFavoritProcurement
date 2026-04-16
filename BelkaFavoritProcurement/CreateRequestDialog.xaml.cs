// CreateRequestDialog.xaml.cs
using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;
using System.Windows;

namespace BelkaFavoritProcurement
{
    public partial class CreateRequestDialog : Window
    {
        private User _user;
        private List<Nomenclature> _materials;
        private ObservableCollection<RequestItemModel> _items;
        private List<Warehouse> _warehouses;

        public CreateRequestDialog(User user, List<Nomenclature> materials)
        {
            InitializeComponent();
            _user = user;
            _materials = materials;
            _items = new ObservableCollection<RequestItemModel>();

            Loaded += (s, e) => Initialize();
        }

        private void Initialize()
        {
            txtRequestNumber.Text = $"ЗАЯВ-{DateTime.Now:yyyyMM}-{new Random().Next(100, 999)}";
            dpRequestDate.SelectedDate = DateTime.Now;
            txtCreatedBy.Text = _user.FullName;

            // Загружаем склады
            _warehouses = new List<Warehouse>
            {
                new Warehouse { Id = 1, Name = "Основной склад" },
                new Warehouse { Id = 2, Name = "Склад химикатов" },
                new Warehouse { Id = 3, Name = "Склад готовой продукции" }
            };
            cmbWarehouse.ItemsSource = _warehouses;
            cmbWarehouse.SelectedIndex = 0;

            // Заполняем позиции
            foreach (var m in _materials)
            {
                _items.Add(new RequestItemModel
                {
                    NomenclatureId = m.Id,
                    NomenclatureName = m.Name,
                    UnitShortName = m.UnitShortName,
                    CurrentStock = m.CurrentStock,
                    MinStock = m.MinStock ?? 0,
                    RequiredQuantity = Math.Max((m.MinStock ?? 0) - m.CurrentStock + (m.OptimalStock ?? 0) * 0.3m, 0)
                });
            }

            dgItems.ItemsSource = _items;
            UpdateTotals();
        }

        private void UpdateTotals()
        {
            lblTotalItems.Text = $"Позиций: {_items.Count}";
            lblTotalQuantity.Text = $"Общее количество: {_items.Sum(i => i.RequiredQuantity):N2}";
        }

        private void btnSend_Click(object sender, RoutedEventArgs e)
        {
            if (!_items.Any(i => i.RequiredQuantity > 0))
            {
                MessageBox.Show("Укажите количество для заказа", "Проверка");
                return;
            }

            try
            {
                var request = new PurchaseRequest
                {
                    RequestNumber = txtRequestNumber.Text,
                    RequestDate = dpRequestDate.SelectedDate ?? DateTime.Now,
                    CreatedBy = _user.Id,
                    WarehouseId = ((Warehouse)cmbWarehouse.SelectedItem).Id,
                    Notes = txtNotes.Text,
                    Items = _items.Where(i => i.RequiredQuantity > 0).Select(i => new PurchaseRequestItem
                    {
                        NomenclatureId = i.NomenclatureId,
                        CurrentStock = i.CurrentStock,
                        RequiredQuantity = i.RequiredQuantity,
                        Notes = i.Notes
                    }).ToList()
                };

                BusinessData.CreateRequest(request);
                DialogResult = true;
                Close();
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка создания заявки: {ex.Message}", "Ошибка");
            }
        }

        private void btnCancel_Click(object sender, RoutedEventArgs e)
        {
            DialogResult = false;
            Close();
        }
    }

    public class RequestItemModel
    {
        public int NomenclatureId { get; set; }
        public string NomenclatureName { get; set; }
        public string UnitShortName { get; set; }
        public decimal CurrentStock { get; set; }
        public decimal MinStock { get; set; }
        public decimal RequiredQuantity { get; set; }
        public string Notes { get; set; }
        public decimal Shortage => MinStock - CurrentStock;
    }
}