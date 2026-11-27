using System;
using System.ComponentModel;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Threading;

namespace Animal_Spa.Views.Customer
{
    /// <summary>Chỉ hiển thị các component Customer đã có; không dùng booking lễ tân.</summary>
    public partial class CustomerDashboard : UserControl
    {
        private const int MockCustomerId = 3; // Demo only. No authenticated customer id is available yet.

        public CustomerDashboard()
        {
            InitializeComponent();
            if (DesignerProperties.GetIsInDesignMode(this)) return;

            Category.SetCustomerMode();
            Service.SetCustomerMode();
            CustomerDetail.LoadCustomer(MockCustomerId);
            CustomerDetail.SetCustomerMode();
            CustomerDetail.PetRequested += ShowPet;
            CustomerDetail.ViewCustomerRequested += ShowCustomerForm;
            CustomerDetail.EditCustomerRequested += customer => ShowCustomerForm(customer, false);
            FormCustomer.CancelRequested += HideAddPet;
            AddPet.CancelRequested += HideAddPet;
            Category.CategorySelected += ShowServiceCategory;
            Category.BackRequested += () => Navigate("home");
            Service.BackRequested += () => BackToCategories_Click(this, new RoutedEventArgs());
            Service.ServiceSelected += ShowServiceDetail;
            ServiceDetail.SetCustomerBrowseMode();
            ServiceDetail.CloseRequested += HideServiceDetail;
            Navigate("home");
        }

        private void Navigate_Click(object sender, RoutedEventArgs e)
        {
            if (sender is not Button { Tag: string page }) return;
            if (page == "catalog") BackToCategories_Click(sender, e);
            else if (page == "profile") ShowCustomerForm(Animal_Spa.Components.CUSTOMER_DETAIL.BuildMockCustomer(MockCustomerId), false);
            else Navigate(page);
        }

        private void Navigate(string page)
        {
            HomeSection.Visibility = Visibility.Collapsed;
            ProfileSection.Visibility = Visibility.Collapsed;
            CatalogSection.Visibility = Visibility.Collapsed;
            var target = page switch
            {
                "profile" => ProfileSection,
                "catalog" => CatalogSection,
                _ => HomeSection
            };
            target.Visibility = Visibility.Visible;
            Dispatcher.BeginInvoke(new Action(() => ContentScroll.ScrollToTop()), DispatcherPriority.Loaded);
        }

        private void Logout_Click(object sender, RoutedEventArgs e)
        {
            new LoginViews().Show();
            Window.GetWindow(this)?.Close();
        }

        private void ShowPet(Animal_Spa.Models.PetDetailItem pet)
        {
            AddPet.LoadPet(MockCustomerId, pet, true);
            FormCustomer.Visibility = Visibility.Collapsed;
            AddPet.Visibility = Visibility.Visible;
            Navigate("profile");
        }
        private void ShowCustomerForm(Animal_Spa.Models.CustomerDetailItem customer) => ShowCustomerForm(customer, true);
        private void ShowCustomerForm(Animal_Spa.Models.CustomerDetailItem customer, bool readOnly)
        {
            FormCustomer.LoadCustomer(customer, readOnly);
            AddPet.Visibility = Visibility.Collapsed;
            FormCustomer.Visibility = Visibility.Visible;
            Navigate("profile");
        }

        private void HideAddPet()
        {
            FormCustomer.Visibility = Visibility.Collapsed;
            AddPet.Visibility = Visibility.Collapsed;
            Navigate("home");
        }

        private void BackToCategories_Click(object sender, RoutedEventArgs e)
        {
            Category.Visibility = Visibility.Visible;
            ServiceResults.Visibility = Visibility.Collapsed;
            ServiceDetails.Visibility = Visibility.Collapsed;
            Navigate("catalog");
        }

        private void BackToServices_Click(object sender, RoutedEventArgs e) => HideServiceDetail();

        private void ShowServiceCategory(string category)
        {
            Service.LoadCategory(category);
            Category.Visibility = Visibility.Collapsed;
            ServiceResults.Visibility = Visibility.Visible;
            ServiceDetails.Visibility = Visibility.Collapsed;
            Navigate("catalog");
        }

        private void ShowServiceDetail(string name, string description, string duration)
        {
            ServiceDetail.LoadService(name, description, duration);
            Category.Visibility = Visibility.Collapsed;
            ServiceResults.Visibility = Visibility.Collapsed;
            ServiceDetails.Visibility = Visibility.Visible;
            Navigate("catalog");
        }

        private void HideServiceDetail()
        {
            Category.Visibility = Visibility.Collapsed;
            ServiceResults.Visibility = Visibility.Visible;
            ServiceDetails.Visibility = Visibility.Collapsed;
            Navigate("catalog");
        }
    }
}
