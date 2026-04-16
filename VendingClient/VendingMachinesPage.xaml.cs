using System;
using System.Collections.ObjectModel;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Input;
using VendingClient.Services;
using System.Net.Http;
using Newtonsoft.Json;
using System.Threading.Tasks;

namespace VendingClient
{
    public partial class VendingMachinesPage : Page
    {
        private ApiService _apiService;

        // Модель данных. 
        // ВАЖНО: Свойства должны назваться ТАК ЖЕ, как поля в БД (или используй JsonProperty)
        // В БД у нас: Location, Model, SerialNumber, Status, InventoryNumber...
        // Поля "Name" и "Company" в БД нет, поэтому мы их заполним программно или мапнем на другие.
        public class MachineItem
        {
            public int Id { get; set; }

            // В БД нет поля Name, поэтому сделаем его вычисляемым или замапим на Location для отображения
            // Но лучше просто добавим свойство, которое мы заполним после загрузки
            public string Name { get; set; } = "";
            public string Model { get; set; } = "";      // Есть в БД
            public string Company { get; set; } = "";    // Нет в БД (заглушка)
            public string Address { get; set; } = "";    // Мапим на Location из БД
            public string Status { get; set; } = "";     // Есть в БД (working, broken...)

            // Доп. поля из БД, которые могут пригодиться
            public string SerialNumber { get; set; } = "";
            public string InventoryNumber { get; set; } = "";
        }

        private ObservableCollection<MachineItem> _allItems;
        private ObservableCollection<MachineItem> _filteredItems;
        private int _pageSize = 10;
        private int _currentPage = 1;
        private int _totalPages = 1;

        public VendingMachinesPage()
        {
            InitializeComponent();
            _apiService = new ApiService();
            LoadDataAsync();
        }

        private async void LoadDataAsync()
        {
            try
            {
                // Грузим данные. API вернет список объектов VendingMachine из БД
                // Нам нужно принять их в наш локальный класс MachineItem
                // Если имена свойств совпадают (Model, Status, Location->Address), то Newtonsoft.Json справится.
                // Но так как у нас Address != Location, лучше грузить в dynamic или в класс с атрибутами.

                // Вариант 1: Грузим в класс, где свойства называются точно как в БД, а потом конвертируем.
                var rawData = await _apiService.GetAsync<ObservableCollection<DbMachine>>("api/VendingMachines");

                _allItems = new ObservableCollection<MachineItem>();
                foreach (var item in rawData)
                {
                    // Конвертируем данные из БД в удобный для UI вид
                    _allItems.Add(new MachineItem
                    {
                        Id = item.Id,
                        Model = item.Model,
                        Address = item.Location, // Маппинг: Location -> Address
                        SerialNumber = item.SerialNumber,
                        InventoryNumber = item.InventoryNumber,

                        // Генерируем красивое название: "Модель (Серийный номер)"
                        Name = $"{item.Name}",

                        // Компания - заглушка, так как в БД нет франчайзи в этой таблице (или это Manufacturer)
                        Company = item.Manufacturer ?? "Н/Д",

                        // Переводим статус на русский
                        Status = TranslateStatus(item.Status)
                    });
                }

                _filteredItems = new ObservableCollection<MachineItem>(_allItems);
                ApplyPagination();
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка загрузки: {ex.Message}", "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
                _allItems = new ObservableCollection<MachineItem>();
                _filteredItems = new ObservableCollection<MachineItem>();
                ApplyPagination();
            }
        }

        // Вспомогательный класс, который ТОЧНО соответствует БД
        public class DbMachine
        {
            public int Id { get; set; }
            public string Name { get; set; } = "";
            public string Location { get; set; } = "";
            public string Model { get; set; } = "";
            public string Status { get; set; } = "";
            public string SerialNumber { get; set; } = "";
            public string InventoryNumber { get; set; } = "";
            public string Manufacturer { get; set; }
            // Остальные поля пока не нужны для списка
        }

        // Переводчик статусов
        private string TranslateStatus(string enStatus)
        {
            if (string.IsNullOrEmpty(enStatus)) return "Неизвестно";

            switch (enStatus.ToLower())
            {
                case "working": return "Работает";
                case "in_service": return "На обслуживании";
                case "in_maintenance": return "В ремонте";
                case "broken": return "Сломан";
                default: return enStatus;
            }
        }

        private void ApplyPagination()
        {
            if (dgMachines == null || lblStats == null) return;

            if (_filteredItems == null || _filteredItems.Count == 0)
            {
                _totalPages = 0;
                dgMachines.ItemsSource = null;
                lblStats.Text = "Записей: 0 из 0";
                if (pnlPageNumbers != null) pnlPageNumbers.Children.Clear();
                if (btnPrev != null) btnPrev.IsEnabled = false;
                if (btnNext != null) btnNext.IsEnabled = false;
                return;
            }

            _totalPages = (int)Math.Ceiling((double)_filteredItems.Count / _pageSize);
            if (_currentPage > _totalPages) _currentPage = _totalPages;
            if (_currentPage < 1) _currentPage = 1;

            var skip = (_currentPage - 1) * _pageSize;
            var items = _filteredItems.Skip(skip).Take(_pageSize).ToList();

            dgMachines.ItemsSource = items;

            int startRecord = skip + 1;
            int endRecord = Math.Min(skip + _pageSize, _filteredItems.Count);
            lblStats.Text = $"Записей {startRecord}-{endRecord} из {_filteredItems.Count}";

            RenderPageNumbers();

            if (btnPrev != null) btnPrev.IsEnabled = _currentPage > 1;
            if (btnNext != null) btnNext.IsEnabled = _currentPage < _totalPages;
        }

        private void RenderPageNumbers()
        {
            if (pnlPageNumbers == null) return;
            pnlPageNumbers.Children.Clear();
            if (_totalPages <= 1) return;

            int startPage = Math.Max(1, _currentPage - 2);
            int endPage = Math.Min(_totalPages, _currentPage + 2);

            if (_currentPage <= 3) endPage = Math.Min(_totalPages, 5);
            if (_currentPage >= _totalPages - 2) startPage = Math.Max(1, _totalPages - 4);

            for (int i = startPage; i <= endPage; i++)
            {
                Button btn = new Button();
                btn.Content = i.ToString();
                btn.Width = 35;
                btn.Height = 35;
                btn.Margin = new Thickness(2, 0, 2, 0);
                btn.FontSize = 14;
                btn.Cursor = Cursors.Hand;
                btn.Background = Brushes.White;
                btn.Foreground = Brushes.Black;
                btn.BorderBrush = Brushes.Black;
                btn.BorderThickness = new Thickness(1);

                if (i == _currentPage)
                {
                    btn.Background = new SolidColorBrush(Color.FromRgb(0, 86, 179));
                    btn.Foreground = Brushes.White;
                    btn.FontWeight = FontWeights.Bold;
                }

                int pageIndex = i;
                btn.Click += (s, e) => { _currentPage = pageIndex; ApplyPagination(); };

                pnlPageNumbers.Children.Add(btn);
            }
        }

        private void CbPageSize_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            if (cbPageSize.SelectedItem is ComboBoxItem item)
            {
                _pageSize = int.Parse(item.Content.ToString());
                _currentPage = 1;
                ApplyPagination();
            }
        }

        private void TxtSearch_TextChanged(object sender, TextChangedEventArgs e)
        {
            if (_allItems == null) return;
            string query = txtSearch.Text.ToLower();

            var filtered = _allItems.Where(x =>
                (x.Name != null && x.Name.ToLower().Contains(query)) ||
                (x.Model != null && x.Model.ToLower().Contains(query)) ||
                (x.Address != null && x.Address.ToLower().Contains(query)) ||
                (x.SerialNumber != null && x.SerialNumber.ToLower().Contains(query)) ||
                x.Id.ToString().Contains(query)
            ).ToList();

            _filteredItems = new ObservableCollection<MachineItem>(filtered);
            _currentPage = 1;
            ApplyPagination();
        }

        private void BtnPrev_Click(object sender, RoutedEventArgs e) { if (_currentPage > 1) { _currentPage--; ApplyPagination(); } }
        private void BtnNext_Click(object sender, RoutedEventArgs e) { if (_currentPage < _totalPages) { _currentPage++; ApplyPagination(); } }

        private void BtnExport_Click(object sender, RoutedEventArgs e)
        {
            MessageBox.Show("Экспорт пока не реализован (нужен метод GetFileAsync в ApiService).");
        }

        private async void BtnDelete_Click(object sender, RoutedEventArgs e)
        {
            if (sender is Button btn && btn.DataContext is MachineItem machine)
            {
                var result = MessageBox.Show($"Удалить автомат #{machine.Id}?\n\n{machine.Name}", "Подтверждение", MessageBoxButton.YesNo, MessageBoxImage.Warning);
                if (result == MessageBoxResult.Yes)
                {
                    try
                    {
                        await _apiService.DeleteAsync($"api/VendingMachines/{machine.Id}");
                        MessageBox.Show("Удалено успешно");
                        LoadDataAsync();
                    }
                    catch (Exception ex)
                    {
                        MessageBox.Show($"Ошибка: {ex.Message}");
                    }
                }
            }
        }

        private void BtnAdd_Click(object sender, RoutedEventArgs e)
        {
            var addWindow = new AddMachineWindow();
            addWindow.Owner = Application.Current.MainWindow;
            bool? result = addWindow.ShowDialog();
            if (result == true) LoadDataAsync();
        }
    }
}