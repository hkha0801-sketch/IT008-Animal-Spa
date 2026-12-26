using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;

namespace Animal_Spa.Components
{
    public partial class SERVICE_LIST : UserControl
    {
        // Phát tên, mô tả và thời lượng dịch vụ, Action nhận phương thức void có ba tham số string.
        public event System.Action<string, string, string>? ServiceSelected;
        // Các Brush quy định màu nền, viền và chấm tròn của thẻ dịch vụ theo trạng thái chọn.
        public event System.Action? BackRequested;
        private bool _directBrowse;
        private Button[]? _legacyCards;
        public void SetDirectBrowse(bool enabled)
        {
            _directBrowse = enabled; ListLayout.Height=800; CatalogCards.ItemHeight=220;
            ServiceSearch.Visibility = enabled ? Visibility.Visible : Visibility.Collapsed;
            AddServiceButton.Visibility = enabled ? Visibility.Visible : Visibility.Collapsed;
            ListSubtitle.Text = enabled ? "Find and manage services" : "Find services for the selected pet";
            ServiceBackButton.Visibility = NextButton.Visibility = enabled ? Visibility.Collapsed : Visibility.Visible;
            ServiceSearch.Text = "";
        }
        private void ServiceSearch_Changed(object sender, TextChangedEventArgs e)
        {
            if (CatalogCards == null) return;
            var query = ServiceSearch.Text.Trim();
            foreach (var child in CatalogCards.Children)
                if (child is Button card && card.Tag is string name)
                    card.Visibility = name.IndexOf(query, System.StringComparison.OrdinalIgnoreCase) >= 0 ? Visibility.Visible : Visibility.Collapsed;
            UpdateSearchEmpty();
        }
        private TextBlock? _searchEmpty;
        private void UpdateSearchEmpty()
        {
            if (_searchEmpty != null) CatalogCards.Children.Remove(_searchEmpty);
            _searchEmpty = null;
            if (_directBrowse && !System.Linq.Enumerable.Any(System.Linq.Enumerable.OfType<Button>(CatalogCards.Children), b => b.Visibility == Visibility.Visible))
            { _searchEmpty = CatalogVisuals.Label("No services found"); CatalogCards.Children.Add(_searchEmpty); }
        }
        public void LoadAllDemoServices()
        {
            SetDirectBrowse(true); CategoryNameText.Text = ""; CatalogCards.Children.Clear();
            foreach (var category in new[] { "Bath & Dry", "Hair Trimming", "Ear Cleaning", "Nail Care" })
            {
                LoadCategory(category);
                AddDemoCard(Service1Name.Text, Service1Description.Text, Service1Duration.Text, "DOG");
                AddDemoCard(Service2Name.Text, Service2Description.Text, Service2Duration.Text, "CAT");
                AddDemoCard(Service3Name.Text, Service3Description.Text, Service3Duration.Text, "BEAR");
            }
            CategoryNameText.Text = ""; UpdateSearchEmpty();
        }
        private void AddDemoCard(string name, string description, string duration, string species)
        {
            var card = CatalogVisuals.Card((Style)Resources["Card"], name, duration, species);
            card.Tag = name; card.Click += (_,_) => ServiceSelected?.Invoke(name, description, duration); CatalogCards.Children.Add(card);
        }
        private int _selectedIndex = -1;
        public bool OpenOnCardClick { get; set; }
        public void SetBookingMode() { ListLayout.Height=460; CatalogCards.ItemHeight=180; AddServiceButton.Visibility = Visibility.Collapsed; ListSubtitle.Text = "Find services for the selected pet"; ServiceBackButton.Visibility = Visibility.Visible; }
        public void ClearBookingServices() { SetDirectBrowse(true); CatalogCards.Children.Clear(); UpdateSearchEmpty(); SetBookingMode(); }
        public void SetCustomerMode() => AddServiceButton.Visibility = Visibility.Collapsed;
        private void Back_Click(object sender, RoutedEventArgs e) => BackRequested?.Invoke();
        private void Next_Click(object sender, RoutedEventArgs e)
        {
            switch (_selectedIndex)
            {
                case 0: ServiceSelected?.Invoke(Service1Name.Text, Service1Description.Text, Service1Duration.Text); break;
                case 1: ServiceSelected?.Invoke(Service2Name.Text, Service2Description.Text, Service2Duration.Text); break;
                case 2: ServiceSelected?.Invoke(Service3Name.Text, Service3Description.Text, Service3Duration.Text); break;
            }
        }
        private readonly Brush _normalBackground =
            new SolidColorBrush(Color.FromRgb(171, 200, 229));

        private readonly Brush _selectedBackground =
            new SolidColorBrush(Color.FromRgb(126, 184, 226));

        private readonly Brush _selectedBorder =
            new SolidColorBrush(Color.FromRgb(57, 126, 214));

        private readonly Brush _selectedRadio =
            new SolidColorBrush(Color.FromRgb(78, 166, 232));

        // Khởi tạo giao diện và đưa các thẻ dịch vụ về trạng thái ban đầu.
        public SERVICE_LIST()
        {
            InitializeComponent();
            _legacyCards = new[] { ServiceCard1, ServiceCard2, ServiceCard3 };
            ResetServiceCards();
        }

        // Hiển thị tên danh mục, tải ba dịch vụ tương ứng và xóa trạng thái chọn trước đó.
        public void LoadCategory(string category)
        {
            if (!_directBrowse && _legacyCards != null) { CatalogCards.Children.Clear(); foreach(var card in _legacyCards) CatalogCards.Children.Add(card); }
            CategoryNameText.Text = category;

            switch (category)
            {
                case "Bath & Dry":
                    SetServices(
                        "Premium Bath",
                        "Deep clean + conditioner",
                        "90 mins",
                        "Basic Bath",
                        "Quick clean + dry",
                        "60 mins",
                        "Bath + Dry Combo",
                        "Clean + dry + deodorizing",
                        "80 mins");
                    break;

                case "Hair Trimming":
                    SetServices(
                        "Basic Trim",
                        "Simple coat trimming",
                        "45 mins",
                        "Style Trim",
                        "Shape + styling",
                        "60 mins",
                        "Full Groom",
                        "Complete trim + finishing",
                        "90 mins");
                    break;

                case "Ear Cleaning":
                    SetServices(
                        "Basic Ear Clean",
                        "Gentle outer-ear cleaning",
                        "20 mins",
                        "Deep Ear Clean",
                        "Detailed ear hygiene",
                        "30 mins",
                        "Ear Care",
                        "Clean + deodorizing care",
                        "25 mins");
                    break;

                case "Nail Care":
                    SetServices(
                        "Basic Nail Trim",
                        "Simple nail trimming",
                        "20 mins",
                        "Nail Grinding",
                        "Smooth nail finishing",
                        "30 mins",
                        "Paw Care",
                        "Nail + paw care",
                        "35 mins");
                    break;

                default:
                    SetServices(
                        "Service 1",
                        "Service description",
                        "30 mins",
                        "Service 2",
                        "Service description",
                        "45 mins",
                        "Service 3",
                        "Service description",
                        "60 mins");
                    break;
            }

            ResetServiceCards();
        }

        // Gán tên, mô tả và thời lượng cho từng thẻ trong ba thẻ dịch vụ.
        private void SetServices(
            string name1,
            string description1,
            string duration1,
            string name2,
            string description2,
            string duration2,
            string name3,
            string description3,
            string duration3)
        {
            Service1Name.Text = name1;
            Service1Description.Text = description1;
            Service1Duration.Text = duration1;

            Service2Name.Text = name2;
            Service2Description.Text = description2;
            Service2Duration.Text = duration2;

            Service3Name.Text = name3;
            Service3Description.Text = description3;
            Service3Duration.Text = duration3;
        }

        // Lấy chỉ số dịch vụ từ Tag, đánh dấu thẻ và phát thông tin qua ServiceSelected.
        private void ServiceCard_Click(object sender, RoutedEventArgs e)
        {
            if (sender is Button button &&
                int.TryParse(button.Tag?.ToString(), out int index))
            {
                SelectService(index);

                _selectedIndex = index;
                NextButton.IsEnabled = true;
                if (OpenOnCardClick) Next_Click(sender, e);
            }
        }

        // Xóa đánh dấu cũ và chọn thẻ dịch vụ theo chỉ số từ 0 đến 2.
        private void SelectService(int index)
        {
            ResetServiceCards();

            switch (index)
            {
                case 0:
                    SetSelected(ServiceCard1, Radio1);
                    break;
                case 1:
                    SetSelected(ServiceCard2, Radio2);
                    break;
                case 2:
                    SetSelected(ServiceCard3, Radio3);
                    break;
            }
        }

        // Tô màu nền, viền và chấm tròn để biểu thị thẻ dịch vụ đang được chọn.
        private void SetSelected(Button card, System.Windows.Shapes.Ellipse radio)
        {
            card.BorderBrush = _selectedBorder;
            card.Background = _selectedBackground;
            radio.Fill = _selectedRadio;
        }

        // Khôi phục màu nền, viền và chấm tròn ban đầu cho tất cả thẻ dịch vụ.
        private void ResetServiceCards()
        {
            _selectedIndex = -1;
            NextButton.IsEnabled = false;
            ServiceCard1.Background = _normalBackground;
            ServiceCard2.Background = _normalBackground;
            ServiceCard3.Background = _normalBackground;

            ServiceCard1.BorderBrush = Brushes.Transparent;
            ServiceCard2.BorderBrush = Brushes.Transparent;
            ServiceCard3.BorderBrush = Brushes.Transparent;

            Radio1.Fill = Brushes.Transparent;
            Radio2.Fill = Brushes.Transparent;
            Radio3.Fill = Brushes.Transparent;
        }
    }
}
