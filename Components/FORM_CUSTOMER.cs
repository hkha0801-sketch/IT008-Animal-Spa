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
        public string Mode { get; private set; } = "ADD";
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
            AddressField.Visibility = view ? Visibility.Collapsed : Visibility.Visible;
            UploadPhotoArea.IsHitTestVisible = !view;
            UploadPhotoArea.Cursor = view ? Cursors.Arrow : Cursors.Hand;
            SaveButton.Visibility = view ? Visibility.Collapsed : Visibility.Visible;
            CancelButton.Content = view ? "BACK" : "Cancel";
            SaveButton.Content = mode == "EDIT" ? "Save Changes" : "Save";
        }
        public void LoadCustomer(CustomerDetailItem customer, bool readOnly = true)
        {
            ClearForm();
            CustomerNameTextBox.Text = customer.Name;
            PhoneNumberTextBox.Text = customer.Phone;
            EmailTextBox.Text = customer.Email;
            AddressTextBox.Text = customer.Address;
            NoteTextBox.Text = customer.Note;
            foreach (ComboBoxItem item in GenderComboBox.Items)
                if (Equals(item.Content, customer.Gender)) GenderComboBox.SelectedItem = item;
            SetMode(readOnly ? "VIEW" : "EDIT");
        }
        public void PrepareForAdd() { ClearForm(); SetMode("ADD"); }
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
            if (Mode == "VIEW") return;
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
        private void Save_Click(object sender, RoutedEventArgs e)
        {
            if (Mode == "VIEW") return;
            StatusText.Text = "UI ready — Save is not connected to customer creation yet.";
        }
        // Xử lý khi nhấn Cancel: xóa form và phát sự kiện CancelRequested.
        private void Cancel_Click(object sender, RoutedEventArgs e)
        {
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
