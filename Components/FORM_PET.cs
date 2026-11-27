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
            FormSurface.Height = 710;
            if (FormCanvas.Children[0] is FrameworkElement e0) { Canvas.SetLeft(e0,25); Canvas.SetTop(e0,25); e0.Width=390; }
            if (FormCanvas.Children[1] is FrameworkElement e1) { Canvas.SetLeft(e1,435); Canvas.SetTop(e1,25); e1.Width=390; }
            if (FormCanvas.Children[2] is FrameworkElement e2) { Canvas.SetLeft(e2,25); Canvas.SetTop(e2,130); }
            if (FormCanvas.Children[3] is FrameworkElement e3) { Canvas.SetLeft(e3,25); Canvas.SetTop(e3,245); e3.Width=800; }
            if (FormCanvas.Children[4] is FrameworkElement e4) { Canvas.SetLeft(e4,25); Canvas.SetTop(e4,365); e4.Width=350; }
            if (FormCanvas.Children[5] is FrameworkElement e5) { Canvas.SetLeft(e5,395); Canvas.SetTop(e5,365); e5.Width=200; }
            if (FormCanvas.Children[6] is FrameworkElement e6) { Canvas.SetLeft(e6,615); Canvas.SetTop(e6,365); e6.Width=210; }
            if (FormCanvas.Children[7] is FrameworkElement e7) { Canvas.SetLeft(e7,850); Canvas.SetTop(e7,25); e7.Width=325; e7.Height=480; }
            if (FormCanvas.Children[8] is FrameworkElement e8) { Canvas.SetLeft(e8,850); Canvas.SetTop(e8,600); e8.Width=150; }
            if (FormCanvas.Children[9] is FrameworkElement e9) { Canvas.SetLeft(e9,850); Canvas.SetTop(e9,600); e9.Width=150; }
            if (FormCanvas.Children[10] is FrameworkElement e10) { Canvas.SetLeft(e10,1020); Canvas.SetTop(e10,600); e10.Width=150; }
            if (FormCanvas.Children[11] is FrameworkElement e11) { Canvas.SetLeft(e11,25); Canvas.SetTop(e11,610); e11.Width=800; }
        }
        public string Mode { get; private set; } = "ADD";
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
            UploadPhotoArea.IsHitTestVisible = !view;
            UploadPhotoArea.Cursor = view ? Cursors.Arrow : Cursors.Hand;
            SaveButton.Visibility = view ? Visibility.Collapsed : Visibility.Visible;
            CancelButton.Content = view ? "BACK" : "Cancel";
            Canvas.SetLeft(CancelButton, FormSurface.Height == 710 ? 850 : view ? 985 : 780);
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
            if (Mode == "VIEW") return;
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
        private void Save_Click(object sender, RoutedEventArgs e)
        {
            if (Mode == "VIEW") return;
            if (CurrentCustomerId is not int customerId || SaveRequested == null) { StatusText.Text = "Save is unavailable."; return; }
            if (string.IsNullOrWhiteSpace(PetNameTextBox.Text) || string.IsNullOrWhiteSpace(SpeciesTextBox.Text)) { StatusText.Text = "Name and species are required."; return; }
            var pet = _loadedPet ?? new PetDetailItem();
            pet.Name = PetNameTextBox.Text.Trim(); pet.Type = SpeciesTextBox.Text.Trim();
            pet.Gender = MaleRadioButton.IsChecked == true ? "Male" : FemaleRadioButton.IsChecked == true ? "Female" : "";
            pet.SpecialNote = SpecialTextBox.Text.Trim(); pet.DateOfBirth = BirthDayTextBox.Text.Trim();
            pet.Weight = WeightTextBox.Text.Trim(); pet.Height = HeightTextBox.Text.Trim();
            pet.PhotoPath = _selectedPhotoPath;
            SaveRequested.Invoke(customerId, pet);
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
