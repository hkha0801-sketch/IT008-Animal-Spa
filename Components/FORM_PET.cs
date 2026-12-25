using System;
using System.ComponentModel;
using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using Microsoft.Win32;
using Animal_Spa.Models;

namespace Animal_Spa.Components
{
    public partial class FORM_PET : UserControl
    {
        private PetDetailItem? _loadedPet;
        public event Action<PetDetailItem>? DeactivatePetRequested;
        public event Action<int, PetDetailItem>? SaveRequested;
        public void EnableDeactivation(bool enabled) {
            DeactivatePetButton.Visibility = enabled && Mode == "EDIT" && _loadedPet != null ? Visibility.Visible : Visibility.Collapsed;
            if (Mode == "EDIT") { CancelButton.Visibility = Visibility.Collapsed; SaveButton.IsEnabled = enabled; }
        }
        private void DeactivatePet_Click(object sender, RoutedEventArgs e) { if (Mode == "EDIT" && _loadedPet != null && DeactivatePetButton.Visibility == Visibility.Visible) DeactivatePetRequested?.Invoke(_loadedPet); }
        public void UseCompactLayout() {
            FormSurface.Width = 1450; FormSurface.Height = 710;
            if (FormCanvas.Children[0] is FrameworkElement e0) { Canvas.SetLeft(e0,25); Canvas.SetTop(e0,25); e0.Width=440; }
            if (FormCanvas.Children[1] is FrameworkElement e1) { Canvas.SetLeft(e1,490); Canvas.SetTop(e1,25); e1.Width=440; }
            if (FormCanvas.Children[2] is FrameworkElement e2) { Canvas.SetLeft(e2,25); Canvas.SetTop(e2,138); }
            if (FormCanvas.Children[3] is FrameworkElement e3) { Canvas.SetLeft(e3,25); Canvas.SetTop(e3,260); e3.Width=905; }
            if (FormCanvas.Children[4] is FrameworkElement e4) { Canvas.SetLeft(e4,25); Canvas.SetTop(e4,385); e4.Width=330; }
            if (FormCanvas.Children[5] is FrameworkElement e5) { Canvas.SetLeft(e5,375); Canvas.SetTop(e5,385); e5.Width=265; }
            if (FormCanvas.Children[6] is FrameworkElement e6) { Canvas.SetLeft(e6,660); Canvas.SetTop(e6,385); e6.Width=270; }
            if (FormCanvas.Children[7] is FrameworkElement e7) { Canvas.SetLeft(e7,960); Canvas.SetTop(e7,25); e7.Width=465; e7.Height=515; }
            if (FormCanvas.Children[8] is FrameworkElement e8) { Canvas.SetLeft(e8,960); Canvas.SetTop(e8,620); e8.Width=235; }
            if (FormCanvas.Children[9] is FrameworkElement e9) { Canvas.SetLeft(e9,960); Canvas.SetTop(e9,620); e9.Width=235; }
            if (FormCanvas.Children[10] is FrameworkElement e10) { Canvas.SetLeft(e10,1210); Canvas.SetTop(e10,620); e10.Width=215; }
            if (FormCanvas.Children[11] is FrameworkElement e11) { Canvas.SetLeft(e11,25); Canvas.SetTop(e11,565); e11.Width=905; }
            MaleRadioButton.Width = FemaleRadioButton.Width = 420;
            MaleRadioButton.FontSize = FemaleRadioButton.FontSize = 32;
            MaleRadioButton.Height = FemaleRadioButton.Height = 65;
            FemaleRadioButton.Margin = new Thickness(20,0,0,0);
            MaleRadioButton.Style = FemaleRadioButton.Style = (Style)FindResource("GenderRadioStyle");
        }
        public void UseCustomerLayout()
        {
            FormSurface.Width = 704; FormSurface.Height = 800;
            if (FormCanvas.Children[0] is FrameworkElement e0) { Canvas.SetLeft(e0,20); Canvas.SetTop(e0,24); e0.Width=320; }
            if (FormCanvas.Children[1] is FrameworkElement e1) { Canvas.SetLeft(e1,360); Canvas.SetTop(e1,24); e1.Width=324; }
            if (FormCanvas.Children[2] is FrameworkElement e2) { Canvas.SetLeft(e2,20); Canvas.SetTop(e2,100); }
            if (FormCanvas.Children[3] is FrameworkElement e3) { Canvas.SetLeft(e3,20); Canvas.SetTop(e3,185); e3.Width=664; }
            if (FormCanvas.Children[4] is FrameworkElement e4) { Canvas.SetLeft(e4,20); Canvas.SetTop(e4,270); e4.Width=288; }
            if (FormCanvas.Children[5] is FrameworkElement e5) { Canvas.SetLeft(e5,20); Canvas.SetTop(e5,346); e5.Width=288; }
            if (FormCanvas.Children[6] is FrameworkElement e6) { Canvas.SetLeft(e6,20); Canvas.SetTop(e6,422); e6.Width=288; }
            if (FormCanvas.Children[7] is FrameworkElement e7) { Canvas.SetLeft(e7,332); Canvas.SetTop(e7,280); e7.Width=352; e7.Height=352; }
            if (FormCanvas.Children[8] is FrameworkElement e8) { Canvas.SetLeft(e8,20); Canvas.SetTop(e8,742); e8.Width=140; }
            if (FormCanvas.Children[9] is FrameworkElement e9) { Canvas.SetLeft(e9,554); Canvas.SetTop(e9,742); e9.Width=130; }
            if (FormCanvas.Children[10] is FrameworkElement e10) { Canvas.SetLeft(e10,554); Canvas.SetTop(e10,742); e10.Width=130; }
            if (FormCanvas.Children[11] is FrameworkElement e11) { Canvas.SetLeft(e11,20); Canvas.SetTop(e11,680); e11.Width=664; }
            foreach (UIElement child in FormCanvas.Children)
            {
                if (child is StackPanel panel)
                {
                    foreach (UIElement item in panel.Children)
                    {
                        if (item is TextBlock label) { label.FontSize = 19; label.Margin = new Thickness(0,0,0,4); }
                        if (item is Border field) { field.Height = 42; if (field.Child is TextBox box) { box.FontSize = 17; box.Padding = new Thickness(10,3,10,3); } }
                        if (item is ComboBox combo) { combo.Height = 42; combo.FontSize = 17; }
                    }
                }
                if (child is Button button) { button.Height = 38; button.FontSize = 18; }
            }
            StatusText.FontSize = 15;
            MaleRadioButton.Width = FemaleRadioButton.Width = 150;
            MaleRadioButton.FontSize = FemaleRadioButton.FontSize = 17;
        }
        public string Mode { get; private set; } = "ADD";
        private bool _apiMode;
        public void UseApiMode() { _apiMode = true; }
        private void SetMode(string mode)
        {
            Mode = mode;
            DeactivatePetButton.Visibility = Visibility.Collapsed;
            CancelButton.Visibility = Visibility.Visible; SaveButton.IsEnabled = true;
            bool view = mode == "VIEW";
            PetNameTextBox.IsReadOnly = view;
            SpeciesTextBox.IsReadOnly = view;
            SpecialTextBox.IsReadOnly = view;
            BirthDayTextBox.IsReadOnly = view;
            WeightTextBox.IsReadOnly = view;
            HeightTextBox.IsReadOnly = view;
            MaleRadioButton.IsEnabled = FemaleRadioButton.IsEnabled = !view;
            UploadPhotoArea.IsHitTestVisible = !view && !_apiMode;
            UploadPhotoArea.Cursor = view || _apiMode ? Cursors.Arrow : Cursors.Hand;
            SaveButton.Visibility = view ? Visibility.Collapsed : Visibility.Visible;
            CancelButton.Content = view ? "BACK" : "Cancel";
            Canvas.SetLeft(CancelButton, FormSurface.Width == 704 ? 554 : FormSurface.Height == 710 ? 960 : view ? 985 : 780);
            SaveButton.Content = mode == "EDIT" ? "Save Changes" : "Save";
        }
        public void LoadPet(int customerId, PetDetailItem pet, bool readOnly = true)
        {
            PrepareForCustomer(customerId);
            _loadedPet = pet;
            PetNameTextBox.Text = pet.Name;
            SpeciesTextBox.Text = pet.Type;
            BirthDayTextBox.Text = pet.DateOfBirth;
            SpecialTextBox.Text = pet.SpecialNote;
            WeightTextBox.Text = pet.Weight;
            HeightTextBox.Text = pet.Height;
            MaleRadioButton.IsChecked = pet.Gender == "Male";
            FemaleRadioButton.IsChecked = pet.Gender == "Female";
            if (!string.IsNullOrEmpty(pet.PhotoPath) && File.Exists(pet.PhotoPath)) { try { SetUploadImage(LoadBitmapWithoutLockingFile(pet.PhotoPath)); _selectedPhotoPath = pet.PhotoPath; } catch { LoadDefaultUploadFrame(); } }
            SetMode(readOnly ? "VIEW" : "EDIT");
        }
        // Phát thông báo khi hủy thêm thú cưng, Action nhận phương thức void không tham số.
        public event Action? CancelRequested;

        // Lưu mã khách hàng sở hữu thú cưng đang được thêm.
        public int? CurrentCustomerId { get; private set; }
        // Lưu đường dẫn ảnh thú cưng mà người dùng đã chọn.
        private string? _selectedPhotoPath;

        // Khởi tạo giao diện và tải ảnh mặc định khi chạy ứng dụng.
        public FORM_PET()
        {
            InitializeComponent();

            // Bỏ qua việc tải ảnh khi giao diện đang mở trong trình thiết kế.
            if (DesignerProperties.GetIsInDesignMode(this))
            {
                return;
            }

            LoadDefaultUploadFrame();
        }

        // Chuẩn bị form trống và giữ mã khách hàng được truyền vào.
        public void PrepareForCustomer(int customerId)
        {
            _loadedPet = null;
            SetMode("ADD");
            CurrentCustomerId = customerId;
            ClearForm(keepCustomer: true);
        }

        // Tải ảnh mặc định cho vùng chọn ảnh thú cưng.
        private void LoadDefaultUploadFrame()
        {
            try
            {
                var uri = new Uri(
                    "pack://application:,,,/Animal-Spa;component/Asset/FRAME-UPLOAD.jpg",
                    UriKind.Absolute);

                // BitmapImage đại diện cho hình ảnh lấy từ URI tài nguyên của ứng dụng.
                var bitmap = new BitmapImage();
                bitmap.BeginInit();
                bitmap.UriSource = uri;
                bitmap.CacheOption = BitmapCacheOption.OnLoad;
                bitmap.EndInit();
                bitmap.Freeze();

                SetUploadImage(bitmap, Stretch.Uniform);
            }
            catch
            {
                UploadRectangle.Fill = new SolidColorBrush(Color.FromRgb(245, 245, 245));
                UploadFallback.Visibility = Visibility.Visible;
            }
        }

        // Khi người dùng nhấp vào vùng ảnh, mở cửa sổ chọn ảnh từ máy tính.
        private void UploadPhotoArea_MouseLeftButtonUp(object sender, MouseButtonEventArgs e)
        {
            // OpenFileDialog cho phép duyệt và chọn một file ảnh có sẵn.
            if (Mode == "VIEW" || _apiMode) return;
            var dialog = new OpenFileDialog
            {
                Title = "Choose pet photo",
                Filter = "Image files (*.png;*.jpg;*.jpeg;*.bmp)|*.png;*.jpg;*.jpeg;*.bmp|All files (*.*)|*.*",
                CheckFileExists = true,
                Multiselect = false
            };

            if (dialog.ShowDialog() != true)
                return;

            try
            {
                var bitmap = LoadBitmapWithoutLockingFile(dialog.FileName);
                SetUploadImage(bitmap);

                _selectedPhotoPath = dialog.FileName;
                StatusText.Text = "Photo selected. Click the photo again to replace it.";
            }
            catch (Exception ex)
            {
                StatusText.Text = $"Could not load image: {ex.Message}";
            }
        }

        // Đọc toàn bộ ảnh vào bộ nhớ và đóng file sau khi đọc xong.
        private static BitmapImage LoadBitmapWithoutLockingFile(string path)
        {
            using var stream = File.OpenRead(path);

            var bitmap = new BitmapImage();
            bitmap.BeginInit();
            bitmap.CacheOption = BitmapCacheOption.OnLoad;
            bitmap.StreamSource = stream;
            bitmap.EndInit();
            bitmap.Freeze();

            return bitmap;
        }

        // Hiển thị ảnh lên UploadRectangle bằng ImageBrush và ẩn nội dung thay thế.
        private void SetUploadImage(ImageSource imageSource, Stretch stretch = Stretch.UniformToFill)
        {
            UploadRectangle.Fill = new ImageBrush(imageSource)
            {
                Stretch = stretch,
                AlignmentX = AlignmentX.Center,
                AlignmentY = AlignmentY.Center
            };

            UploadFallback.Visibility = Visibility.Collapsed;
        }

        // Hiển thị trạng thái form và mã khách hàng nếu có khi nhấn Save.
        private void Save_Click(object sender, RoutedEventArgs e) => RequestSave();
        public bool HasChanges => Mode == "EDIT" && _loadedPet != null && (PetNameTextBox.Text.Trim()!=_loadedPet.Name || SpeciesTextBox.Text.Trim()!=_loadedPet.Type || SpecialTextBox.Text.Trim()!=_loadedPet.SpecialNote || BirthDayTextBox.Text.Trim()!=_loadedPet.DateOfBirth || WeightTextBox.Text.Trim()!=_loadedPet.Weight || HeightTextBox.Text.Trim()!=_loadedPet.Height || (MaleRadioButton.IsChecked == true ? "Male" : FemaleRadioButton.IsChecked == true ? "Female" : "")!=_loadedPet.Gender || _selectedPhotoPath!=_loadedPet.PhotoPath);
        public bool RequestSave()
        {
            if (Mode == "VIEW") return false;
            if (CurrentCustomerId is not int customerId || SaveRequested == null) { StatusText.Text = "Save is unavailable."; return false; }
            if (string.IsNullOrWhiteSpace(PetNameTextBox.Text) || string.IsNullOrWhiteSpace(SpeciesTextBox.Text)) { StatusText.Text = "Name and species are required."; return false; }
            var pet = new PetDetailItem { Id = _loadedPet?.Id ?? 0, Breed = _loadedPet?.Breed ?? "", AnimalIcon = _loadedPet?.AnimalIcon ?? "", IsInactive = _loadedPet?.IsInactive ?? false };
            pet.Name = PetNameTextBox.Text.Trim(); pet.Type = SpeciesTextBox.Text.Trim();
            pet.Gender = MaleRadioButton.IsChecked == true ? "Male" : FemaleRadioButton.IsChecked == true ? "Female" : "";
            pet.SpecialNote = SpecialTextBox.Text.Trim(); pet.DateOfBirth = BirthDayTextBox.Text.Trim();
            pet.Weight = WeightTextBox.Text.Trim(); pet.Height = HeightTextBox.Text.Trim();
            pet.PhotoPath = _selectedPhotoPath;
            SaveRequested.Invoke(customerId, pet);
            return true;
        }

        // Xóa form, bỏ mã khách hàng và phát sự kiện CancelRequested khi nhấn Cancel.
        private void Cancel_Click(object sender, RoutedEventArgs e)
        {
            ClearForm(keepCustomer: false);
            CancelRequested?.Invoke();
        }

        // Xóa thông tin đã nhập và khôi phục ảnh mặc định, keepCustomer quyết định giữ mã khách hàng.
        public void ClearForm(bool keepCustomer = false)
        {
            PetNameTextBox.Clear();
            SpeciesTextBox.Clear();
            MaleRadioButton.IsChecked = false;
            FemaleRadioButton.IsChecked = false;
            SpecialTextBox.Clear();
            BirthDayTextBox.Clear();
            WeightTextBox.Clear();
            HeightTextBox.Clear();
            StatusText.Text = string.Empty;
            _selectedPhotoPath = null;

            if (!keepCustomer)
            {
                CurrentCustomerId = null;
                _loadedPet = null;
            }

            UploadRectangle.Fill = new SolidColorBrush(Color.FromRgb(245, 245, 245));
            UploadFallback.Visibility = Visibility.Visible;
            LoadDefaultUploadFrame();
        }
    }
}
