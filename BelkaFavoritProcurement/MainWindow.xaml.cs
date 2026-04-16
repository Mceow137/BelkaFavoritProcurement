// MainWindow.xaml.cs - ИСПРАВЛЕННАЯ ВЕРСИЯ
using System;
using System.Windows;
using System.Windows.Controls;

namespace BelkaFavoritProcurement
{
    public partial class MainWindow : Window
    {
        private User _currentUser;
        private StorekeeperWorkspace _storekeeperWorkspace;
        private PurchaserWorkspace _purchaserWorkspace;
        private DirectorWorkspace _directorWorkspace;

        public MainWindow(User user)
        {
            InitializeComponent();
            _currentUser = user;
            Loaded += MainWindow_Loaded;
        }

        private void MainWindow_Loaded(object sender, RoutedEventArgs e)
        {
            lblUserInfo.Text = $"{_currentUser.FullName} ({_currentUser.RoleName})";
            lblDate.Text = DateTime.Now.ToString("dd.MM.yyyy");

            // Создаем рабочие места
            _storekeeperWorkspace = new StorekeeperWorkspace(_currentUser);
            _purchaserWorkspace = new PurchaserWorkspace(_currentUser);
            _directorWorkspace = new DirectorWorkspace(_currentUser);

            // Настраиваем видимость кнопок и показываем нужное рабочее место
            switch (_currentUser.RoleId)
            {
                case UserRole.Storekeeper:
                    ConfigureStorekeeper();
                    break;
                case UserRole.Purchaser:
                    ConfigurePurchaser();
                    break;
                case UserRole.Director:
                    ConfigureDirector();
                    break;
                default:
                    ConfigureAdmin();
                    break;
            }
        }

        private void ConfigureStorekeeper()
        {
            Title = $"КЛАДОВЩИК - {_currentUser.FullName}";

            btnStock.Visibility = Visibility.Visible;
            btnRequests.Visibility = Visibility.Visible;
            btnDeliveries.Visibility = Visibility.Visible;

            mainContent.Content = _storekeeperWorkspace;
        }

        private void ConfigurePurchaser()
        {
            Title = $"СПЕЦИАЛИСТ ПО ЗАКУПКАМ - {_currentUser.FullName}";

            btnRequests.Visibility = Visibility.Visible;
            btnSuppliers.Visibility = Visibility.Visible;
            btnContracts.Visibility = Visibility.Visible;
            btnOrders.Visibility = Visibility.Visible;

            mainContent.Content = _purchaserWorkspace;
        }

        private void ConfigureDirector()
        {
            Title = $"ДИРЕКТОР - {_currentUser.FullName}";

            btnContracts.Visibility = Visibility.Visible;
            btnReports.Visibility = Visibility.Visible;

            mainContent.Content = _directorWorkspace;
        }

        private void ConfigureAdmin()
        {
            Title = $"АДМИНИСТРАТОР - {_currentUser.FullName}";

            btnStock.Visibility = Visibility.Visible;
            btnRequests.Visibility = Visibility.Visible;
            btnSuppliers.Visibility = Visibility.Visible;
            btnContracts.Visibility = Visibility.Visible;
            btnOrders.Visibility = Visibility.Visible;
            btnDeliveries.Visibility = Visibility.Visible;
            btnReports.Visibility = Visibility.Visible;

            mainContent.Content = _storekeeperWorkspace;
        }

        // Обработчики кнопок
        private void btnStock_Click(object sender, RoutedEventArgs e)
        {
            mainContent.Content = _storekeeperWorkspace;
            lblStatus.Text = "Склад";
        }

        private void btnRequests_Click(object sender, RoutedEventArgs e)
        {
            if (_currentUser.RoleId == UserRole.Storekeeper)
                mainContent.Content = _storekeeperWorkspace;
            else if (_currentUser.RoleId == UserRole.Purchaser)
                mainContent.Content = _purchaserWorkspace;

            lblStatus.Text = "Заявки";
        }



        private void btnReports_Click(object sender, RoutedEventArgs e)
        {
            ShowReportsPage();
            lblStatus.Text = "Отчёты";
        }

        

        private void btnLogout_Click(object sender, RoutedEventArgs e)
        {
            new LoginWindow().Show();
            Close();
        }
        // MainWindow.xaml.cs - обновленные методы Show
        private void ShowSuppliersPage()
        {
            mainContent.Content = new SuppliersPage();
            lblStatus.Text = "Поставщики";
        }

        private void ShowOrdersPage()
        {
            mainContent.Content = new OrdersPage();
            lblStatus.Text = "Заказы";
        }

        private void ShowContractsPage()
        {
            mainContent.Content = new ContractsPage();
            lblStatus.Text = "Договоры";
        }

        private void ShowReportsPage()
        {
            mainContent.Content = new ReportsPage();
            lblStatus.Text = "Отчёты";
        }

        private void ShowDeliveriesPage()
        {
            mainContent.Content = new DeliveriesPage();
            lblStatus.Text = "Поставки";
        }

        // Обновить обработчики кнопок
        private void btnSuppliers_Click(object sender, RoutedEventArgs e)
        {
            ShowSuppliersPage();
        }

        private void btnOrders_Click(object sender, RoutedEventArgs e)
        {
            ShowOrdersPage();
        }

        private void btnContracts_Click(object sender, RoutedEventArgs e)
        {
            if (_currentUser.RoleId == UserRole.Purchaser || _currentUser.RoleId == UserRole.Director)
                ShowContractsPage();
            else if (_currentUser.RoleId == UserRole.Director)
                mainContent.Content = _directorWorkspace;
        }

        private void btnDeliveries_Click(object sender, RoutedEventArgs e)
        {
            ShowDeliveriesPage();
        }

    }
}