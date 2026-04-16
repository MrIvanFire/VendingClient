using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using VendingClient.Services; // Не забудь про сервис, если нужен выход

namespace VendingClient
{
    public partial class MainWindow : Window
    {
        private ApiService _apiService;

        public MainWindow()
        {
            InitializeComponent();
            _apiService = new ApiService(); // Или передай из AuthWindow

            // При запуске сразу грузим Главную страницу
            MainFrame.Navigate(new HomePage());

            lblUserName.Text = "Автоматов А.А.";
            lblUserRole.Text = "Администратор";
        }

        private void Profile_Click(object sender, MouseButtonEventArgs e) => ProfilePopup.IsOpen = !ProfilePopup.IsOpen;
        private void BtnProfile_Click(object sender, RoutedEventArgs e) { ProfilePopup.IsOpen = false; MessageBox.Show("Профиль"); }

        // Кнопка ГЛАВНАЯ
        private void BtnHome_Click(object sender, RoutedEventArgs e)
        {
            MainFrame.Navigate(new HomePage());
        }

        // Кнопка МОНИТОР ТА (пока заглушка, потом создадим страницу)
        private void BtnMonitor_Click(object sender, RoutedEventArgs e)
        {
            // MainFrame.Navigate(new MonitorPage()); // Потом раскомментируем
            MessageBox.Show("Здесь будет страница Монитор ТА");
        }

        private void BtnLogout_Click(object sender, RoutedEventArgs e)
        {
            if (MessageBox.Show("Выйти?", "Выход", MessageBoxButton.YesNo) == MessageBoxResult.Yes)
            {
                this.Close();
                new AuthWindow().Show();
            }
        }
        // Переменная для хранения состояния меню
        private bool is_admin_open = false;

        private void BtnAdminHeader_Click(object sender, RoutedEventArgs e)
        {
            is_admin_open = !is_admin_open;
            AdminSubMenu.Visibility = is_admin_open ? Visibility.Visible : Visibility.Collapsed;

            // Меняем стрелочку
            BtnAdminHeader.Content = is_admin_open ? "▲ Администрирование" : "▼ Администрирование";
        }

        // Обработчик клика на "Торговые автоматы"
        private void BtnVendingMachines_Click(object sender, RoutedEventArgs e)
        {
            // Открываем нашу новую страницу
            MainFrame.Navigate(new VendingMachinesPage());
        }

        // Не забудь обработчик для Главной, если он был
    }
}