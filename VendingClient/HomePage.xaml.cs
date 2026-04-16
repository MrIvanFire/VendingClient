using System;
using System.Collections.ObjectModel;
using System.Linq;
using System.Windows.Controls;
using VendingClient.Services;
using System.Threading.Tasks;
using System.Windows;

namespace VendingClient
{
    public partial class HomePage : Page
    {
        private ApiService _apiService;

        // Модель для автомата (должна совпадать с API)
        public class MachineStats
        {
            public int Id { get; set; }
            public string Status { get; set; } // Тут будет "working", "broken" и т.д.
            public decimal? TotalIncome { get; set; }
        }

        // Модель для продажи
        public class SaleStats
        {
            public decimal Sum { get; set; }
            public DateTime Date { get; set; }
        }

        public HomePage()
        {
            InitializeComponent();
            _apiService = new ApiService();
            LoadDashboardDataAsync();
        }

        private async void LoadDashboardDataAsync()
        {
            try
            {
                // 1. Загружаем все автоматы
                var machines = await _apiService.GetAsync<ObservableCollection<MachineStats>>("api/VendingMachines");

                if (machines != null && machines.Count > 0)
                {
                    UpdateNetworkStats(machines);
                }
                else
                {
                    lblEfficiencyPercent.Text = "0%";
                    lblEfficiencyText.Text = "Нет данных";
                    lblStatusWork.Text = "🟢 Работает: 0";
                    lblStatusRepair.Text = "🟠 В ремонте: 0";
                    lblStatusOff.Text = "🔴 Не работает: 0";
                }

                // 2. Загружаем продажи
                var sales = await _apiService.GetAsync<ObservableCollection<SaleStats>>("api/Sales");
                if (sales != null)
                {
                    UpdateSummaryStats(sales);
                }
                else
                {
                    lblTotalSales.Text = "Продажи: 0 ₽";
                }

                // 3. Новости
                LoadNewsStub();
            }
            catch (Exception ex)
            {
                lblEfficiencyText.Text = "Ошибка загрузки";
                Console.WriteLine("Ошибка дашборда: " + ex.Message);
            }
        }

        private void UpdateNetworkStats(ObservableCollection<MachineStats> machines)
        {
            int total = machines.Count;

            // === ИСПРАВЛЕНИЕ: Считаем по АНГЛИЙСКИМ значениям из БД ===
            // База хранит: 'working', 'in_maintenance', 'broken', 'in_service'

            int working = machines.Count(m =>
                m.Status == "working" || m.Status == "in_service");

            int repair = machines.Count(m =>
                m.Status == "in_maintenance" || m.Status == "maintenance");

            int broken = machines.Count(m =>
                m.Status == "broken");

            // Остальные считаем как "не работают" (на всякий случай)
            int off = broken + (total - working - repair - broken);
            if (off < 0) off = 0;

            // Эффективность
            int percent = total > 0 ? (int)((double)working / total * 100) : 0;

            // Обновляем интерфейс на РУССКОМ
            lblEfficiencyPercent.Text = $"{percent}%";
            lblEfficiencyText.Text = $"{working} из {total} ТА работают";

            lblStatusWork.Text = $"🟢 Работает: {working}";
            lblStatusRepair.Text = $"🟠 В ремонте: {repair}";
            lblStatusOff.Text = $"🔴 Не работает: {off}";
        }

        private void UpdateSummaryStats(ObservableCollection<SaleStats> sales)
        {
            decimal totalSum = sales.Sum(s => s.Sum);
            lblTotalSales.Text = $"Продажи: {totalSum:N2} ₽";

            // Пока заглушки, так как нет отдельных эндпоинтов для инкассации/сервиса
            lblCashouts.Text = "Инкассация: --";
            lblServices.Text = "Обслуживание: --";
        }

        private void LoadNewsStub()
        {
            pnlNews.Children.Clear();
            pnlNews.Children.Add(new TextBlock { Text = "• Система работает в штатном режиме", Margin = new Thickness(0, 0, 0, 5) });
            pnlNews.Children.Add(new TextBlock { Text = "• Обновление данных выполнено успешно", Margin = new Thickness(0, 0, 0, 5) });
        }
    }
}