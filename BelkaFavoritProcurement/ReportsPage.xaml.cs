// ReportsPage.xaml.cs
using System;
using System.Data;
using System.Windows;
using System.Windows.Controls;


namespace BelkaFavoritProcurement
{
    public partial class ReportsPage : UserControl
    {
        public ReportsPage()
        {
            InitializeComponent();
            Loaded += (s, e) =>
            {
                dpDateFrom.SelectedDate = new DateTime(DateTime.Now.Year, 1, 1);
                dpDateTo.SelectedDate = DateTime.Now;
            };
        }

        private void ReportType_Checked(object sender, RoutedEventArgs e)
        {
            if (!IsLoaded) return;

            if (rbPurchases.IsChecked == true)
                lblReportTitle.Text = "Отчет по закупкам";
            else if (rbStock.IsChecked == true)
                lblReportTitle.Text = "Отчет по складу";
            else if (rbSuppliers.IsChecked == true)
                lblReportTitle.Text = "Отчет по поставщикам";
            else if (rbABC.IsChecked == true)
                lblReportTitle.Text = "ABC-анализ";
        }

        private void btnGenerate_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                DateTime from = dpDateFrom.SelectedDate ?? DateTime.Now.AddMonths(-1);
                DateTime to = dpDateTo.SelectedDate ?? DateTime.Now;

                lblReportPeriod.Text = $"Период: {from:dd.MM.yyyy} - {to:dd.MM.yyyy}";

                DataTable reportData = null;

                if (rbPurchases.IsChecked == true)
                {
                    reportData = GetPurchasesReport(from, to);
                }
                else if (rbStock.IsChecked == true)
                {
                    reportData = GetStockReport();
                }
                else if (rbSuppliers.IsChecked == true)
                {
                    reportData = GetSuppliersReport();
                }
                else if (rbABC.IsChecked == true)
                {
                    reportData = GetABCReport();
                }

                dgReportData.ItemsSource = reportData?.DefaultView;
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка формирования отчета: {ex.Message}", "Ошибка");
            }
        }

        private DataTable GetPurchasesReport(DateTime from, DateTime to)
        {
            var dt = new DataTable();
            dt.Columns.Add("Месяц", typeof(string));
            dt.Columns.Add("Количество заказов", typeof(int));
            dt.Columns.Add("Сумма", typeof(decimal));

            // Тестовые данные
            dt.Rows.Add("Январь", 5, 1250000m);
            dt.Rows.Add("Февраль", 7, 1890000m);
            dt.Rows.Add("Март", 6, 1560000m);

            return dt;
        }

        private DataTable GetStockReport()
        {
            var materials = BusinessData.GetAllMaterials();
            var dt = new DataTable();
            dt.Columns.Add("Материал", typeof(string));
            dt.Columns.Add("Текущий запас", typeof(decimal));
            dt.Columns.Add("Мин. запас", typeof(decimal));
            dt.Columns.Add("Статус", typeof(string));

            foreach (var m in materials)
            {
                string status = m.CurrentStock <= 0 ? "Отсутствует" :
                               m.CurrentStock <= m.MinStock ? "Низкий" : "Норма";
                dt.Rows.Add(m.Name, m.CurrentStock, m.MinStock ?? 0, status);
            }

            return dt;
        }

        private DataTable GetSuppliersReport()
        {
            var suppliers = BusinessData.GetAllSuppliers();
            var dt = new DataTable();
            dt.Columns.Add("Поставщик", typeof(string));
            dt.Columns.Add("Контакт", typeof(string));
            dt.Columns.Add("Телефон", typeof(string));
            dt.Columns.Add("Рейтинг", typeof(int));

            foreach (var s in suppliers)
            {
                dt.Rows.Add(s.Name, s.ContactPerson, s.Phone, s.Rating);
            }

            return dt;
        }

        private DataTable GetABCReport()
        {
            var dt = new DataTable();
            dt.Columns.Add("Категория", typeof(string));
            dt.Columns.Add("Количество материалов", typeof(int));
            dt.Columns.Add("Доля в обороте", typeof(string));

            dt.Rows.Add("A", 5, "80%");
            dt.Rows.Add("B", 12, "15%");
            dt.Rows.Add("C", 30, "5%");

            return dt;
        }

        private void btnExport_Click(object sender, RoutedEventArgs e)
        {
            MessageBox.Show("Экспорт в Excel (в разработке)", "Информация");
        }

        private void btnPrint_Click(object sender, RoutedEventArgs e)
        {
            MessageBox.Show("Печать (в разработке)", "Информация");
        }
    }
}