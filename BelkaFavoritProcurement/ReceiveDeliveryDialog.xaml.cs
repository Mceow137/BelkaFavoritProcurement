// ReceiveDeliveryDialog.xaml.cs
using System;
using System.Collections.ObjectModel;
using System.Linq;
using System.Windows;


namespace BelkaFavoritProcurement
{
    public partial class ReceiveDeliveryDialog : Window
    {
        private User _user;
        private int _orderId;
        private Order _order;
        private ObservableCollection<DeliveryItemModel> _items;

        public ReceiveDeliveryDialog(User user, int orderId)
        {
            InitializeComponent();
            _user = user;
            _orderId = orderId;
            _items = new ObservableCollection<DeliveryItemModel>();
            Loaded += (s, e) => Initialize();
        }

        private void Initialize()
        {
            _order = BusinessData.GetOrderWithItems(_orderId);

            txtDeliveryNumber.Text = $"ПОСТ-{DateTime.Now:yyyyMM}-{new Random().Next(100, 999)}";
            dpDeliveryDate.SelectedDate = DateTime.Now;
            txtOrderInfo.Text = $"Заказ №{_order.OrderNumber} от {_order.OrderDate:dd.MM.yyyy}";
            txtSupplier.Text = _order.SupplierName;
            txtReceivedBy.Text = _user.FullName;

            // Загружаем склады
            cmbWarehouse.ItemsSource = new[]
            {
                new { Id = 1, Name = "Основной склад" },
                new { Id = 2, Name = "Склад химикатов" }
            };
            cmbWarehouse.SelectedIndex = 0;

            // Заполняем позиции
            foreach (var item in _order.Items)
            {
                var remaining = item.Quantity - item.ReceivedQuantity;
                if (remaining > 0)
                {
                    _items.Add(new DeliveryItemModel
                    {
                        NomenclatureId = item.NomenclatureId,
                        NomenclatureName = item.NomenclatureName,
                        UnitShortName = item.UnitShortName,
                        OrderedQuantity = item.Quantity,
                        RemainingToReceive = remaining,
                        ReceivedQuantity = remaining,
                        AcceptedQuantity = remaining,
                        Price = item.Price,
                        QualityStatus = "Accepted"
                    });
                }
            }

            dgItems.ItemsSource = _items;
            UpdateTotals();
        }

        private void UpdateTotals()
        {
            lblTotalReceived.Text = $"Получено: {_items.Sum(i => i.ReceivedQuantity):N2}";
            lblTotalAccepted.Text = $"Принято: {_items.Sum(i => i.AcceptedQuantity):N2}";
            lblTotalRejected.Text = $"Брак: {_items.Sum(i => i.RejectedQuantity):N2}";
            lblTotalAmount.Text = $"Сумма: {_items.Sum(i => i.AcceptedQuantity * i.Price):N2} ₽";
        }

        private void dgItems_CellEditEnding(object sender, System.Windows.Controls.DataGridCellEditEndingEventArgs e)
        {
            UpdateTotals();
        }

        private void btnPost_Click(object sender, RoutedEventArgs e)
        {
            if (!_items.Any())
            {
                MessageBox.Show("Нет позиций для приемки", "Проверка");
                return;
            }

            try
            {
                var delivery = new Delivery
                {
                    DeliveryNumber = txtDeliveryNumber.Text,
                    DeliveryDate = dpDeliveryDate.SelectedDate ?? DateTime.Now,
                    OrderId = _orderId,
                    SupplierId = _order.SupplierId,
                    WarehouseId = 1, // Можно сделать выбор
                    ReceivedBy = _user.Id,
                    InvoiceNumber = txtInvoiceNumber.Text,
                    Notes = txtNotes.Text,
                    Items = _items.Select(i => new DeliveryItem
                    {
                        NomenclatureId = i.NomenclatureId,
                        OrderedQuantity = i.OrderedQuantity,
                        ReceivedQuantity = i.ReceivedQuantity,
                        AcceptedQuantity = i.AcceptedQuantity,
                        RejectedQuantity = i.RejectedQuantity,
                        Price = i.Price,
                        QualityStatus = i.QualityStatus,
                        RejectReason = i.RejectReason,
                        BatchNumber = i.BatchNumber,
                        CertificateNumber = i.CertificateNumber
                    }).ToList()
                };

                int deliveryId = BusinessData.CreateDelivery(delivery);
                BusinessData.PostDelivery(deliveryId);

                DialogResult = true;
                Close();
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка приемки: {ex.Message}", "Ошибка");
            }
        }

        private void btnCancel_Click(object sender, RoutedEventArgs e)
        {
            DialogResult = false;
            Close();
        }
    }

    public class DeliveryItemModel
    {
        public int NomenclatureId { get; set; }
        public string NomenclatureName { get; set; }
        public string UnitShortName { get; set; }
        public decimal OrderedQuantity { get; set; }
        public decimal RemainingToReceive { get; set; }
        public decimal ReceivedQuantity { get; set; }
        public decimal AcceptedQuantity { get; set; }
        public decimal RejectedQuantity { get; set; }
        public decimal Price { get; set; }
        public string QualityStatus { get; set; }
        public string RejectReason { get; set; }
        public string BatchNumber { get; set; }
        public string CertificateNumber { get; set; }
    }
}