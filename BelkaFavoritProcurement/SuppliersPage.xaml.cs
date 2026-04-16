// SuppliersPage.xaml.cs - ИСПРАВЛЕННАЯ ВЕРСИЯ
using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Controls;


namespace BelkaFavoritProcurement
{
    public partial class SuppliersPage : UserControl
    {
        private List<Supplier> _allSuppliers = new List<Supplier>();
        private Supplier _selectedSupplier;

        public SuppliersPage()
        {
            InitializeComponent();
            Loaded += (s, e) => LoadData();
        }

        private void LoadData()
        {
            try
            {
                _allSuppliers = BusinessData.GetAllSuppliers() ?? new List<Supplier>();
                ApplyFilters();
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка загрузки поставщиков: {ex.Message}", "Ошибка");
                _allSuppliers = new List<Supplier>();
            }
        }

        private void ApplyFilters()
        {
            // Проверка на null
            if (_allSuppliers == null)
            {
                _allSuppliers = new List<Supplier>();
            }

            var filtered = _allSuppliers.AsEnumerable();

            // Поиск по тексту
            if (!string.IsNullOrWhiteSpace(txtSearch.Text))
            {
                string search = txtSearch.Text.ToLower();
                filtered = filtered.Where(s =>
                    (s.Name != null && s.Name.ToLower().Contains(search)) ||
                    (s.INN != null && s.INN.Contains(search)) ||
                    (s.ContactPerson != null && s.ContactPerson.ToLower().Contains(search)));
            }

            // Фильтр по рейтингу
            if (cmbRating.SelectedIndex > 0)
            {
                int minRating = cmbRating.SelectedIndex;
                filtered = filtered.Where(s => s.Rating >= minRating);
            }

            var filteredList = filtered.ToList();
            dgSuppliers.ItemsSource = filteredList;
            lblRecordCount.Text = $"Записей: {filteredList.Count}";
        }

        private void txtSearch_TextChanged(object sender, TextChangedEventArgs e)
        {
            if (IsLoaded) ApplyFilters();
        }

        private void cmbRating_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            if (IsLoaded) ApplyFilters();
        }

        private void btnClearFilter_Click(object sender, RoutedEventArgs e)
        {
            txtSearch.Text = "";
            cmbRating.SelectedIndex = 0;
        }

        private void btnRefresh_Click(object sender, RoutedEventArgs e)
        {
            LoadData();
        }

        private void dgSuppliers_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            _selectedSupplier = dgSuppliers.SelectedItem as Supplier;
            lblSelected.Text = _selectedSupplier != null ? $"Выбран: {_selectedSupplier.Name}" : "Выбран: нет";
        }

        private void btnAdd_Click(object sender, RoutedEventArgs e)
        {
            var dialog = new SupplierEditDialog();
            dialog.Owner = Window.GetWindow(this);
            if (dialog.ShowDialog() == true)
            {
                LoadData();
            }
        }

        private void btnEdit_Click(object sender, RoutedEventArgs e)
        {
            if (_selectedSupplier == null)
            {
                MessageBox.Show("Выберите поставщика", "Информация");
                return;
            }

            var dialog = new SupplierEditDialog(_selectedSupplier.Id);
            dialog.Owner = Window.GetWindow(this);
            if (dialog.ShowDialog() == true)
            {
                LoadData();
            }
        }

        private void btnViewMaterials_Click(object sender, RoutedEventArgs e)
        {
            var btn = sender as Button;
            if (btn?.Tag != null)
            {
                int supplierId = Convert.ToInt32(btn.Tag);
                var dialog = new SupplierMaterialsDialog(supplierId);
                dialog.Owner = Window.GetWindow(this);
                dialog.ShowDialog();
            }
        }
    }
}