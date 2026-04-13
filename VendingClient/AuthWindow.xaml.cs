using System.Windows;
using System.Windows.Controls;
using VendingClient.Services;
using VendingClient;
namespace VendingClient
{
    public partial class AuthWindow : Window
    {
        private ApiService _apiService;

        public AuthWindow()
        {
            InitializeComponent();
            _apiService = new ApiService();
        }

        // Переключение между Входом и Регистрацией
        private void Tab_Changed(object sender, RoutedEventArgs e)
        {
            if (rbLogin.IsChecked == true)
            {
                pnlLogin.Visibility = Visibility.Visible;
                pnlRegister.Visibility = Visibility.Collapsed;
                lblTitle.Text = "Вход в систему";
                lblLoginError.Text = "";
                lblRegError.Text = "";
            }
            else
            {
                pnlLogin.Visibility = Visibility.Collapsed;
                pnlRegister.Visibility = Visibility.Visible;
                lblTitle.Text = "Регистрация нового пользователя";
                lblLoginError.Text = "";
                lblRegError.Text = "";
            }
        }

        // ЛОГИКА ВХОДА 
        private async void BtnLogin_Click(object sender, RoutedEventArgs e)
        {
            lblLoginError.Text = "Проверка...";

            if (string.IsNullOrWhiteSpace(txtLoginEmail.Text))
            {
                lblLoginError.Text = "Введите Email";
                return;
            }

            try
            {
                var loginData = new { email = txtLoginEmail.Text, password = txtLoginPass.Password };

                // Запрос к API
                dynamic result = await _apiService.PostAsync<dynamic>("api/Auth/login", loginData);

                // Успех! Сохраняем токен
                _apiService.SetToken(result.token);

                // === ИСПРАВЛЕНИЕ ЗДЕСЬ ===
                // Открываем твое текущее главное окно (которое ты верстал)
                // Оно у тебя называется MainWindow
                var mainWnd = new MainWindow();
                mainWnd.Show();

                this.Close(); // Закрываем окно авторизации
            }
            catch (System.Exception ex)
            {
                lblLoginError.Text = "Ошибка: " + ex.Message;
            }
        }

        // ЛОГИКА РЕГИСТРАЦИИ (Заглушка)
        private async void BtnRegister_Click(object sender, RoutedEventArgs e)
        {
            lblRegError.Text = "Регистрация...";

            if (string.IsNullOrWhiteSpace(txtRegName.Text) || string.IsNullOrWhiteSpace(txtRegEmail.Text))
            {
                lblRegError.Text = "Заполните все поля";
                return;
            }

            try
            {
                // Данные для регистрации
                var registerData = new
                {
                    fullName = txtRegName.Text,
                    email = txtRegEmail.Text,
                    password = txtRegPass.Password,
                    role = "operator" // По умолчанию даем роль оператора
                };

                // Отправляем POST запрос на создание пользователя
                // Эндпоинт: api/Users (стандартный CRUD контроллер)
                await _apiService.PostAsync<dynamic>("api/Users", registerData);

                MessageBox.Show("Успешная регистрация! Теперь войдите.", "Готово", MessageBoxButton.OK, MessageBoxImage.Information);

                // Возвращаем на вкладку входа
                rbLogin.IsChecked = true;
                txtRegName.Text = "";
                txtRegEmail.Text = "";
                txtRegPass.Password = "";
            }
            catch (System.Exception ex)
            {
                lblRegError.Text = "Ошибка: " + ex.Message;
            }
        }
    }
}