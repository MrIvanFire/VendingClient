using System;
using System.Net.Http;
using System.Windows;
using System.Windows.Controls;
using VendingClient.Services;

namespace VendingClient
{
    public partial class AddMachineWindow : Window
    {
        private ApiService _apiService;

        public AddMachineWindow()
        {
            InitializeComponent();
            _apiService = new ApiService();
        }

        private void BtnCancel_Click(object sender, RoutedEventArgs e)
        {
            this.DialogResult = false;
            this.Close();
        }

        private async void BtnCreate_Click(object sender, RoutedEventArgs e)
        {
            // 1. Проверка обязательных полей
            if (string.IsNullOrWhiteSpace(txtAddress.Text))
            {
                MessageBox.Show("Поле 'Адрес' обязательно!", "Ошибка", MessageBoxButton.OK, MessageBoxImage.Warning);
                txtAddress.Focus();
                return;
            }

            if (string.IsNullOrWhiteSpace(txtSerialNumber.Text))
            {
                MessageBox.Show("Поле 'Номер автомата' обязательно!", "Ошибка", MessageBoxButton.OK, MessageBoxImage.Warning);
                txtSerialNumber.Focus();
                return;
            }

            try
            {
                // Получаем выбранные значения из ComboBox
                string selectedModel = "Flavia"; // Значение по умолчанию
                if (cbModel.SelectedItem != null) selectedModel = ((ComboBoxItem)cbModel.SelectedItem).Content.ToString();

                string selectedManufacturer = "Necta"; // Значение по умолчанию
                if (cbManufacturer.SelectedItem != null) selectedManufacturer = ((ComboBoxItem)cbManufacturer.SelectedItem).Content.ToString();

                // Генерируем уникальный инвентарный номер, чтобы не было дублей
                string uniqueInvNumber = "INV-" + DateTime.Now.ToString("yyMMddHHmmss") + new Random().Next(100, 999);

                // Формируем объект СТРОГО по ограничениям БД (см. SQL скрипт)
                var newMachine = new
                {
                    // Обязательные строковые поля
                    name = txtName.Text,
                    location = txtAddress.Text,
                    model = selectedModel,
                    serialNumber = txtSerialNumber.Text.Trim(),
                    inventoryNumber = uniqueInvNumber,

                    // ВАЖНО: Status должен быть одним из: 'working', 'in_service', 'in_maintenance', 'broken'
                    status = "working",

                    // ВАЖНО: PaymentType должен быть одним из: 'both', 'cash', 'card'
                    paymentType = "both",

                    // Даты в формате YYYY-MM-DD (SQL Server поймет)
                    manufacturingDate = DateTime.Today.ToString("yyyy-MM-dd"),
                    commissioningDate = DateTime.Today.ToString("yyyy-MM-dd"),
                    inventoryDate = DateTime.Today.ToString("yyyy-MM-dd"),

                    // Опциональные поля
                    manufacturer = selectedManufacturer,
                    countryOfProduction = "Russia",

                    // Числовые поля (согласно типам в БД)
                    resourceHours = 0,
                    verificationIntervalMonths = 12,
                    maintenanceTime = 1, // Должно быть от 1 до 20

                    // Nullable поля (отправляем null)
                    lastVerificationDate = (object)null,
                    nextMaintenanceDate = (object)null,
                    lastVerificationEmployee = (object)null
                };

                // Отправка на сервер
                await _apiService.PostAsync<dynamic>("api/VendingMachines", newMachine);

                MessageBox.Show("Торговый автомат успешно создан!\nСтатус: working\nОплата: both", "Успех", MessageBoxButton.OK, MessageBoxImage.Information);

                this.DialogResult = true;
                this.Close();
            }
            catch (Exception ex)
            {
                string msg = ex.Message;
                if (ex.InnerException != null)
                    msg += "\n\nПодробности: " + ex.InnerException.Message;

                MessageBox.Show("Ошибка при создании:\n" + msg, "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }
    }
}