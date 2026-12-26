using System.Globalization;
using System.Windows;
using System.Windows.Controls;

namespace Animal_Spa.Components
{
    public partial class SERVICE_DETAIL : UserControl
    {
        private readonly Dictionary<string, string> _currentPrices = new();
        private static readonly CultureInfo Vietnamese = CultureInfo.GetCultureInfo("vi-VN");
        public event Action? CloseRequested;

        public SERVICE_DETAIL() => InitializeComponent();

        private void Cancel_Click(object sender, RoutedEventArgs e) => CloseRequested?.Invoke();

        public void LoadService(string name, string description, string duration)
        {
            ApplyPricingForService(name);
            ShowSummary(name, description, duration,
                _currentPrices.Values.Select(price => decimal.Parse(price.TrimEnd('đ'), Vietnamese)));
        }

        private void ShowSummary(string name, string description, string duration, IEnumerable<decimal> prices)
        {
            ServiceNameText.Text = name;
            DescriptionText.Text = description;
            var values = prices.ToArray();
            string Format(decimal value) => value.ToString("#,0.##", Vietnamese);
            SummaryPrice.Text = values.Length == 0 ? "—" : values.Min() == values.Max()
                ? Format(values.Min()) : $"{Format(values.Min())}–{Format(values.Max())}";
            SummaryDuration.Text = duration.EndsWith(" min") && duration != "1 min" ? duration + "s" : duration;
            DescriptionScroll.ScrollToTop();
        }

        private void ApplyPricingForService(string serviceName)
        {
            switch (serviceName)
            {
                case "Premium Bath":
                    SetPricing("180.000đ", "250.000đ", "150.000đ", "220.000đ", "100.000đ", "160.000đ");
                    break;

                case "Bath + Dry Combo":
                    SetPricing("150.000đ", "220.000đ", "130.000đ", "190.000đ", "85.000đ", "140.000đ");
                    break;

                case "Basic Trim":
                    SetPricing("140.000đ", "200.000đ", "120.000đ", "180.000đ", "80.000đ", "130.000đ");
                    break;

                case "Style Trim":
                    SetPricing("180.000đ", "250.000đ", "160.000đ", "220.000đ", "100.000đ", "150.000đ");
                    break;

                case "Full Groom":
                    SetPricing("250.000đ", "350.000đ", "220.000đ", "320.000đ", "140.000đ", "210.000đ");
                    break;

                case "Basic Ear Clean":
                    SetPricing("60.000đ", "80.000đ", "55.000đ", "75.000đ", "40.000đ", "55.000đ");
                    break;

                case "Deep Ear Clean":
                    SetPricing("90.000đ", "120.000đ", "80.000đ", "110.000đ", "55.000đ", "75.000đ");
                    break;

                case "Ear Care":
                    SetPricing("110.000đ", "140.000đ", "100.000đ", "130.000đ", "65.000đ", "90.000đ");
                    break;

                case "Basic Nail Trim":
                    SetPricing("70.000đ", "90.000đ", "60.000đ", "80.000đ", "40.000đ", "55.000đ");
                    break;

                case "Nail Grinding":
                    SetPricing("90.000đ", "120.000đ", "80.000đ", "105.000đ", "50.000đ", "70.000đ");
                    break;

                case "Paw Care":
                    SetPricing("120.000đ", "160.000đ", "100.000đ", "140.000đ", "65.000đ", "90.000đ");
                    break;

                default:
                    SetDefaultPricing();
                    break;
            }
        }

        // Áp dụng bảng giá mặc định khi khởi tạo hoặc khi tên dịch vụ chưa có bảng giá riêng.
        public IReadOnlyDictionary<string,string> GetPricing(string serviceName) { ApplyPricingForService(serviceName); return new Dictionary<string,string>(_currentPrices); }

        private void SetDefaultPricing()
        {
            SetPricing("120.000đ", "180.000đ", "100.000đ", "150.000đ", "70.000đ", "120.000đ");
        }

        // Lưu giá demo theo loài và cân nặng cho luồng đặt lịch.
        private void SetPricing(
            string dogUnder,
            string dogOver,
            string catUnder,
            string catOver,
            string hamsterUnder,
            string hamsterOver)
        {
            _currentPrices.Clear();
            _currentPrices["Dog|Under 10kg"] = dogUnder;
            _currentPrices["Dog|Over 10kg"] = dogOver;
            _currentPrices["Cat|Under 10kg"] = catUnder;
            _currentPrices["Cat|Over 10kg"] = catOver;
            _currentPrices["Hamster|Under 10kg"] = hamsterUnder;
            _currentPrices["Hamster|Over 10kg"] = hamsterOver;
        }
    }
}
