using System;
using System.Collections.Generic;
using System.Windows;
using System.Windows.Controls;
using Animal_Spa.Models;

namespace Animal_Spa.Components
{
    public partial class CUSTOMER_DETAIL : UserControl
    {
        // Phát mã khách hàng khi yêu cầu thêm thú cưng, Action<int> nhận phương thức void có tham số int.
        public event Action<int>? AddPetRequested;
        public event Action<CustomerDetailItem>? DeactivateCustomerRequested;
        private void DeactivateCustomer_Click(object sender, RoutedEventArgs e) { if (!_customerMode && _customer != null) DeactivateCustomerRequested?.Invoke(_customer); }
        public event Action<CustomerDetailItem>? EditCustomerRequested;
        public event Action<CustomerDetailItem>? ViewCustomerRequested;
        private void ViewProfile_Click(object sender, RoutedEventArgs e) { if (_customer != null) ViewCustomerRequested?.Invoke(_customer); }
        public event Action<PetDetailItem>? PetRequested;
        private CustomerDetailItem? _customer;
        public CustomerDetailItem? CurrentCustomer => _customer;
        private bool _customerMode;
        private bool _wideLayoutApplied;
        public void UseWideCustomerLayout()
        {
            if (_wideLayoutApplied) return;
            _wideLayoutApplied = true;
            ProfileCanvas.Width = 1630;
            ProfileCanvas.Height = 830;
            ProfileDesign.Width = 1630;
            ProfileDesign.Height = 830;
            foreach (System.Windows.UIElement child in ProfileCanvas.Children)
                if (!double.IsNaN(System.Windows.Controls.Canvas.GetLeft(child)))
                    System.Windows.Controls.Canvas.SetLeft(child, System.Windows.Controls.Canvas.GetLeft(child) - 70);
        }
        public void SetCustomerMode() { _customerMode = true; DeactivateCustomerButton.Visibility = Visibility.Collapsed; ViewProfileButton.Visibility = Visibility.Visible; AddPetSmall.Visibility = AddPetLarge.Visibility = Visibility.Collapsed; }
        private void PetCard_Click(object sender, System.Windows.Input.MouseButtonEventArgs e)
        { if (sender is FrameworkElement { DataContext: PetDetailItem pet }) PetRequested?.Invoke(pet); }


        // Lưu mã và tên khách hàng đang được hiển thị.
        public int? CurrentCustomerId { get; private set; }
        public string CurrentCustomerName { get; private set; } = string.Empty;

        // Khởi tạo các thành phần giao diện chi tiết khách hàng.
        public CUSTOMER_DETAIL()
        {
            InitializeComponent();
            UseWideCustomerLayout();
        }

        // Tải dữ liệu mẫu theo mã khách hàng và hiển thị thông tin cùng danh sách thú cưng.
        public void LoadCustomer(int customerId)
        {
            RenderCustomer(BuildMockCustomer(customerId), false);
        }
        public void LoadApiCustomer(CustomerDetailItem customer) => RenderCustomer(customer, true);
        private void RenderCustomer(CustomerDetailItem customer, bool remote)
        {
            _customer = customer;
            CurrentCustomerId = customer.Id;
            CurrentCustomerName = customer.Name;

            CustomerNameText.Text = customer.Name;
            try { CustomerAvatar.Source = new System.Windows.Media.Imaging.BitmapImage(new Uri(!string.IsNullOrEmpty(customer.PhotoPath) && System.IO.File.Exists(customer.PhotoPath) ? customer.PhotoPath : "pack://application:,,,/Animal-Spa;component/Asset/ICON-COSTUMER.png", UriKind.Absolute)); }
            catch { CustomerAvatar.Source = new System.Windows.Media.Imaging.BitmapImage(new Uri("pack://application:,,,/Animal-Spa;component/Asset/ICON-COSTUMER.png", UriKind.Absolute)); }
            bool inactive = !remote && Animal_Spa.Common.ProfileStatusDemo.IsCustomerInactive(customer.Id);
            DeactivateCustomerButton.Visibility = Visibility.Collapsed;
            DeactivateCustomerButton.IsEnabled = !inactive;
            AddPetSmall.Visibility = AddPetLarge.Visibility = _customerMode || inactive ? Visibility.Collapsed : Visibility.Visible;
            DeactivateCustomerButton.Content = inactive ? "INACTIVE (DEMO)" : "Deactivate Customer";
            if (!remote) foreach (var pet in customer.Pets) pet.IsInactive = Animal_Spa.Common.ProfileStatusDemo.IsPetInactive(pet.Id);
            CustomerPhoneText.Text = customer.Phone;
            AddressText.Text = customer.Address;
            NoteText.Text = customer.Note;

            // ItemsSource cung cấp danh sách thú cưng cho vùng biểu tượng và vùng chi tiết.
            CustomerPetIconsControl.ItemsSource = null;
            PetItemsControl.ItemsSource = null;
            CustomerPetIconsControl.ItemsSource = customer.Pets;
            PetItemsControl.ItemsSource = customer.Pets;
        }

        // Tạo dữ liệu khách hàng mẫu và các thú cưng tương ứng với mã được truyền vào.
        private static readonly Dictionary<int, CustomerDetailItem> Profiles = new();
        public static CustomerDetailItem BuildMockCustomer(int customerId)
        {
            if (!Profiles.TryGetValue(customerId, out var profile)) Profiles[customerId] = profile = CreateMockCustomer(customerId);
            return profile;
        }
        public static void SaveProfile(CustomerDetailItem profile) => Profiles[profile.Id] = profile;
        private static CustomerDetailItem CreateMockCustomer(int customerId)
        {
            if (customerId == 3)
            {
                return new CustomerDetailItem
                {
                    Id = 3,
                    Name = "KHA BÙI",
                    Phone = "+84xxxxxx647",
                    Address = "335, LONG HÀO, THỦ ĐỨC",
                    Note = "YÊU CẦU CAO VỀ VỆ SINH LÔNG",
                    Pets = new List<PetDetailItem>
                    {
                        CreatePet(301, "BICKY", "Cat", "MIU", "12/06/2021", "CAT.png"),
                        CreatePet(302, "BICKY", "Cat", "MIU", "12/06/2021", "CAT.png"),
                        CreatePet(303, "BICKY", "Dog", "GOLDEN", "12/06/2021", "DOG.png")
                    }
                };
            }

            int petCount = customerId == 5 ? 2 : 1;
            var pets = new List<PetDetailItem>
            {
                CreatePet(customerId * 100 + 1, "MILO", "Dog", "CORGI", "10/08/2022", "DOG.png")
            };

            if (petCount > 1)
            {
                pets.Add(CreatePet(customerId * 100 + 2, "MIMI", "Cat", "MIU", "18/03/2023", "CAT.png"));
            }

            return new CustomerDetailItem
            {
                Id = customerId,
                Name = "VÕ HẢI",
                Phone = "+84xxxxxx647",
                Address = "THỦ ĐỨC, TP. HỒ CHÍ MINH",
                Note = "CHƯA CÓ GHI CHÚ ĐẶC BIỆT",
                Pets = pets
            };
        }

        // Tạo đối tượng thú cưng và đường dẫn biểu tượng từ thông tin được truyền vào.
        private static PetDetailItem CreatePet(
            int id,
            string name,
            string type,
            string breed,
            string dateOfBirth,
            string iconFile)
        {
            return new PetDetailItem
            {
                Id = id,
                Name = name,
                Type = type,
                Weight = type == "Cat" ? "4" : "12",
                Breed = breed,
                DateOfBirth = dateOfBirth,
                AnimalIcon = $"/Animal-Spa;component/Asset/animal/{iconFile}"
            };
        }

        // Hiển thị thông báo về chức năng sửa thông tin cho khách hàng hiện tại.
        private void EditCustomer_Click(object sender, RoutedEventArgs e)
        {
            if (_customer != null) EditCustomerRequested?.Invoke(_customer);
        }

        // Phát sự kiện AddPetRequested kèm mã khách hàng hiện tại khi nhấn thêm thú cưng.
        private void AddPet_Click(object sender, RoutedEventArgs e)
        {
            if (!_customerMode && CurrentCustomerId is int customerId)
            {
                AddPetRequested?.Invoke(customerId);
            }
        }
    }
}
