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
    public partial class FORM_CUSTOMER : UserControl
    {
        private CustomerDetailItem? _loadedCustomer;
        public event Action<CustomerDetailItem>? SaveRequested;
        public event Action<CustomerDetailItem>? DeactivateRequested;
        public void EnableDeactivation(bool enabled) {
            if (Mode != "EDIT") return;
            CancelButton.Content = "Deactivate";
            CancelButton.Background = new SolidColorBrush(Color.FromRgb(198,93,89));
            CancelButton.IsEnabled = enabled;
            SaveButton.IsEnabled = enabled;
        }
        public void UseCompactLayout() {
            FormSurface.Width = 1450; FormSurface.Height = 660;
            void Place(int i, double x, double y, double w) { if (FormCanvas.Children[i] is FrameworkElement e) { Canvas.SetLeft(e,x); Canvas.SetTop(e,y); e.Width=w; } }
            Place(0,105,75,460); UploadPhotoArea.Height=440;
            Place(1,770,24,340); Place(2,1130,24,280);
            Place(3,770,150,640); Place(4,770,275,640);
            Place(6,770,400,640); Place(5,770,525,640);
            Place(7,40,590,275); Place(8,405,590,275); Place(9,40,535,650);
            if (FormCanvas.Children[5] is StackPanel note && note.Children[1] is Border field) field.Height=56;
            StatusText.FontSize=17;
        }
        public void UseCustomerLayout()
        {
            FormSurface.Width = 704; FormSurface.Height = 800;
            if (FormCanvas.Children[0] is FrameworkElement e0) { Canvas.SetLeft(e0,20); Canvas.SetTop(e0,24); e0.Width=300; e0.Height=300; }
            if (FormCanvas.Children[1] is FrameworkElement e1) { Canvas.SetLeft(e1,344); Canvas.SetTop(e1,24); e1.Width=204; }
            if (FormCanvas.Children[2] is FrameworkElement e2) { Canvas.SetLeft(e2,564); Canvas.SetTop(e2,24); e2.Width=120; }
            if (FormCanvas.Children[3] is FrameworkElement e3) { Canvas.SetLeft(e3,344); Canvas.SetTop(e3,100); e3.Width=340; }
            if (FormCanvas.Children[4] is FrameworkElement e4) { Canvas.SetLeft(e4,344); Canvas.SetTop(e4,176); e4.Width=340; }
            if (FormCanvas.Children[5] is FrameworkElement e5) { Canvas.SetLeft(e5,344); Canvas.SetTop(e5,252); e5.Width=340; }
            if (FormCanvas.Children[6] is FrameworkElement e6) { Canvas.SetLeft(e6,20); Canvas.SetTop(e6,350); e6.Width=300; }
            if (FormCanvas.Children[7] is FrameworkElement e7) { Canvas.SetLeft(e7,20); Canvas.SetTop(e7,742); e7.Width=125; }
            if (FormCanvas.Children[8] is FrameworkElement e8) { Canvas.SetLeft(e8,160); Canvas.SetTop(e8,742); e8.Width=125; }
            if (FormCanvas.Children[9] is FrameworkElement e9) { Canvas.SetLeft(e9,20); Canvas.SetTop(e9,685); e9.Width=664; }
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
            if (FormCanvas.Children[5] is StackPanel note && note.Children[1] is Border fieldNote) fieldNote.Height = 410;
        }
        public string Mode { get; private set; } = "ADD";
        private bool _apiMode;
        public void UseApiMode() { _apiMode = true; }
        private void SetMode(string mode)
        {
            Mode = mode;
            bool view = mode == "VIEW";
            CustomerNameTextBox.IsReadOnly = view;
            PhoneNumberTextBox.IsReadOnly = view;
            AddressTextBox.IsReadOnly = view;
            EmailTextBox.IsReadOnly = view;
            NoteTextBox.IsReadOnly = view;
            GenderComboBox.IsEnabled = !view;
            AddressField.Visibility = view && !_apiMode ? Visibility.Collapsed : Visibility.Visible;
            UploadPhotoArea.IsHitTestVisible = !view && !_apiMode;
            UploadPhotoArea.Cursor = view || _apiMode ? Cursors.Arrow : Cursors.Hand;
            SaveButton.Visibility = view ? Visibility.Collapsed : Visibility.Visible;
            CancelButton.Content = view ? "BACK" : "Cancel";
            CancelButton.Background = new SolidColorBrush(Color.FromRgb(217,217,217));
            CancelButton.IsEnabled = SaveButton.IsEnabled = true;
            SaveButton.Content = "Save";
        }
        public void LoadCustomer(CustomerDetailItem customer, bool readOnly = true)
        {
            ClearForm();
            _loadedCustomer = customer;
            CustomerNameTextBox.Text = customer.Name;
            PhoneNumberTextBox.Text = customer.Phone;
            EmailTextBox.Text = customer.Email;
            AddressTextBox.Text = customer.Address;
            NoteTextBox.Text = customer.Note;
            foreach (ComboBoxItem item in GenderComboBox.Items)
                if (Equals(item.Content, customer.Gender)) GenderComboBox.SelectedItem = item;
            if (!string.IsNullOrEmpty(customer.PhotoPath) && File.Exists(customer.PhotoPath)) { try { SetUploadImage(LoadBitmapWithoutLockingFile(customer.PhotoPath)); _selectedPhotoPath = customer.PhotoPath; } catch { LoadDefaultUploadFrame(); } }
            SetMode(readOnly ? "VIEW" : "EDIT");
        }
        public void PrepareForAdd() { ClearForm(); _loadedCustomer = null; SetMode("ADD"); }
        // Event phát thông báo, action quy định chỉ phương thức void không tham số mới được đăng ký nhận thông báo
        public event Action? CancelRequested;

        private string? _selectedPhotoPath;

        public FORM_CUSTOMER()
        {
            InitializeComponent();

            if (DesignerProperties.GetIsInDesignMode(this))
            {
                return;
            }

            LoadDefaultUploadFrame();
        }

        // Tải ảnh mặc định
        private void LoadDefaultUploadFrame()
        {
            try
            {
                var uri = new Uri(
                    "pack://application:,,,/Animal-Spa;component/Asset/FRAME-UPLOAD.jpg",
                    UriKind.Absolute);
                // BitmapImage đại diện cho kiểu hình ảnh lấy từ file/URI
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
                UploadFallback.Visibility = Visibility.Visible;
            }
        }
        // Khi người dùng nhấp vào vùng ảnh, mở cửa sổ chọn ảnh từ máy tính.
        private void UploadPhotoArea_MouseLeftButtonUp(object sender, MouseButtonEventArgs e)
        {
            // Dialog tạo hộp thoại cho phép người dùng duyệt file từ máy tính.
            if (Mode == "VIEW" || _apiMode) return;
            var dialog = new OpenFileDialog
            {
                Title = "Choose customer photo",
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
        // Đọc file ảnh, tạo BitmapImage và đóng file sau khi đọc xong.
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
        // Hiển thị ảnh lên UploadRectangle bằng ImageBrush.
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

        // Xử lí khi nhấn Save
        private void Save_Click(object sender, RoutedEventArgs e) => RequestSave();
        public bool HasChanges => Mode == "EDIT" && _loadedCustomer != null && (CustomerNameTextBox.Text.Trim()!=_loadedCustomer.Name || PhoneNumberTextBox.Text.Trim()!=_loadedCustomer.Phone || EmailTextBox.Text.Trim()!=_loadedCustomer.Email || AddressTextBox.Text.Trim()!=_loadedCustomer.Address || NoteTextBox.Text.Trim()!=_loadedCustomer.Note || ((GenderComboBox.SelectedItem as ComboBoxItem)?.Content?.ToString() ?? "")!=_loadedCustomer.Gender || _selectedPhotoPath!=_loadedCustomer.PhotoPath);
        public bool RequestSave()
        {
            if (Mode == "VIEW") return false;
            if (string.IsNullOrWhiteSpace(CustomerNameTextBox.Text) || string.IsNullOrWhiteSpace(PhoneNumberTextBox.Text)) { StatusText.Text = "Name and phone are required."; return false; }
            if (SaveRequested == null) { StatusText.Text = "Save is unavailable."; return false; }
            var c = new CustomerDetailItem { Id = _loadedCustomer?.Id ?? 0, Pets = _loadedCustomer?.Pets ?? new System.Collections.Generic.List<PetDetailItem>() };
            c.Name = CustomerNameTextBox.Text.Trim(); c.Phone = PhoneNumberTextBox.Text.Trim();
            c.Email = EmailTextBox.Text.Trim(); c.Address = AddressTextBox.Text.Trim(); c.Note = NoteTextBox.Text.Trim();
            c.Gender = (GenderComboBox.SelectedItem as ComboBoxItem)?.Content?.ToString() ?? "";
            c.PhotoPath = _selectedPhotoPath;
            SaveRequested.Invoke(c);
            return true;
        }
        // Xử lý khi nhấn Cancel: xóa form và phát sự kiện CancelRequested.
        private void Cancel_Click(object sender, RoutedEventArgs e)
        {
            if (Mode == "EDIT" && _loadedCustomer != null && Equals(CancelButton.Content,"Deactivate")) { DeactivateRequested?.Invoke(_loadedCustomer); return; }
            ClearForm();
            CancelRequested?.Invoke();
        }
        // Xóa thông tin đã nhập, bỏ ảnh đã chọn và khôi phục trạng thái ban đầu.
        public void ClearForm()
        {
            CustomerNameTextBox.Clear();
            GenderComboBox.SelectedIndex = -1;
            PhoneNumberTextBox.Clear();
            AddressTextBox.Clear();
            EmailTextBox.Clear();
            NoteTextBox.Clear();
            StatusText.Text = string.Empty;
            _selectedPhotoPath = null;

            UploadRectangle.Fill = new SolidColorBrush(Color.FromRgb(245, 245, 245));
            UploadFallback.Visibility = Visibility.Visible;
            LoadDefaultUploadFrame();
        }
    }
}
