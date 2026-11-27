using System;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;

namespace Animal_Spa.Components
{
    public partial class CATEGORY : UserControl
    {
        // Các Brush quy định màu nền và viền của thẻ danh mục theo trạng thái chọn.
        private readonly Brush _normalBackground =
            new SolidColorBrush(Color.FromRgb(171, 200, 229));

        private readonly Brush _selectedBackground =
            new SolidColorBrush(Color.FromRgb(67, 139, 221));

        private readonly Brush _selectedBorder =
            new SolidColorBrush(Color.FromRgb(57, 126, 214));

        // Phát tên danh mục được chọn, Action<string> nhận phương thức void có một tham số string.
        public event Action<string>? CategorySelected;
        public event Action? BackRequested;
        private string? _selectedCategory;
        public bool OpenOnCardClick { get; set; }
        private void Back_Click(object sender, RoutedEventArgs e) => BackRequested?.Invoke();
        private void Next_Click(object sender, RoutedEventArgs e) { if (_selectedCategory != null) CategorySelected?.Invoke(_selectedCategory); }

        // Khởi tạo giao diện và đưa các thẻ danh mục về trạng thái ban đầu.
        public CATEGORY()
        {
            InitializeComponent();
            ResetCategoryCards();
        }

        // Ẩn nút thêm danh mục, hiện danh mục chăm sóc móng và đặt lại trạng thái chọn.
        public void SetCustomerMode()
        {
            AddCategoryButton.Visibility = Visibility.Collapsed;
            NailCategoryButton.Visibility = Visibility.Visible;
            ResetCategoryCards();
        }

        // Lấy tên danh mục từ Tag, tô màu thẻ được nhấn và phát sự kiện CategorySelected.
        private void Category_Click(object sender, RoutedEventArgs e)
        {
            if (sender is not Button button || button.Tag is not string category)
            {
                return;
            }

            ResetCategoryCards();
            button.Background = _selectedBackground;
            button.BorderBrush = _selectedBorder;
            _selectedCategory = category;
            NextButton.IsEnabled = true;
            if (OpenOnCardClick) CategorySelected?.Invoke(category);
        }

        // Khôi phục màu nền và viền ban đầu cho tất cả thẻ danh mục.
        private void ResetCategoryCards()
        {
            _selectedCategory = null;
            NextButton.IsEnabled = false;
            BathCategoryButton.Background = _normalBackground;
            HairCategoryButton.Background = _normalBackground;
            EarCategoryButton.Background = _normalBackground;
            NailCategoryButton.Background = _normalBackground;

            BathCategoryButton.BorderBrush = Brushes.Transparent;
            HairCategoryButton.BorderBrush = Brushes.Transparent;
            EarCategoryButton.BorderBrush = Brushes.Transparent;
            NailCategoryButton.BorderBrush = Brushes.Transparent;
        }
    }
}
