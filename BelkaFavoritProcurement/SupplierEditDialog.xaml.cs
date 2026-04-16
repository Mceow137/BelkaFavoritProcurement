// SupplierEditDialog.xaml.cs

using System;
using System.Linq;
using System.Windows;

namespace BelkaFavoritProcurement
{
    public partial class SupplierEditDialog : Window
    {
        private int? _supplierId;
        private Supplier _supplier;

        public SupplierEditDialog(int? supplierId = null)
        {
            InitializeComponent();
            _supplierId = supplierId;
            _supplier = new Supplier { IsActive = true, Rating = 3 };

            if (supplierId.HasValue)
            {
                Title = "Редактирование поставщика";
                LoadSupplier();
            }
            else
            {
                Title = "Новый поставщик";
            }
        }

        private void LoadSupplier()
        {
            try
            {
                var suppliers = BusinessData.GetAllSuppliers();
                _supplier = suppliers.FirstOrDefault(s => s.Id == _supplierId);
                if (_supplier != null)
                {
                    txtName.Text = _supplier.Name;
                    txtINN.Text = _supplier.INN;
                    txtContactPerson.Text = _supplier.ContactPerson;
                    txtPhone.Text = _supplier.Phone;
                    txtEmail.Text = _supplier.Email;
                    cmbRating.SelectedIndex = _supplier.Rating - 1;
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка загрузки: {ex.Message}", "Ошибка");
            }
        }

        private void btnSave_Click(object sender, RoutedEventArgs e)
        {
            if (string.IsNullOrWhiteSpace(txtName.Text))
            {
                MessageBox.Show("Введите наименование", "Проверка");
                return;
            }

            _supplier.Name = txtName.Text;
            _supplier.INN = txtINN.Text;
            _supplier.ContactPerson = txtContactPerson.Text;
            _supplier.Phone = txtPhone.Text;
            _supplier.Email = txtEmail.Text;
            _supplier.Rating = cmbRating.SelectedIndex + 1;

            // Здесь нужно добавить метод SaveSupplier в BusinessData
            MessageBox.Show("Поставщик сохранен (функция в разработке)", "Информация");
            DialogResult = true;
            Close();
        }

        private void btnCancel_Click(object sender, RoutedEventArgs e)
        {
            DialogResult = false;
            Close();
        }
    }
}