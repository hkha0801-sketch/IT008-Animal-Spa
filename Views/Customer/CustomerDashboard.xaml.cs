using Animal_Spa.Services;
using Animal_Spa.Models;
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
        private CatalogFlow? _catalog;
        private const int MockCustomerId = 3; // Demo only. No authenticated customer id is available yet.

        public CustomerDashboard() : this(null, null) { }
        public CustomerDashboard(PetSpaApi? api, CustomerDetailItem? profile)
        {
            InitializeComponent();
            if (DesignerProperties.GetIsInDesignMode(this)) return;

            FormCustomer.UseCustomerLayout();
            AddPet.UseCustomerLayout();
            Category.SetCustomerMode();
            Service.SetCustomerMode();
            Category.OpenOnCardClick = true;
            Service.OpenOnCardClick = true;
            if (api == null) CustomerDetail.LoadCustomer(MockCustomerId);
            else {
                FormCustomer.UseApiMode(); AddPet.UseApiMode();
                CustomerDetail.LoadApiCustomer(profile ?? throw new InvalidOperationException("Missing profile."));
                _catalog = new CatalogFlow(api,Category,Service,ServiceDetail,
                    ()=>{Category.Visibility=Visibility.Visible; ServiceResults.Visibility=ServiceDetails.Visibility=Visibility.Collapsed; Navigate("catalog");},
                    ()=>{Category.Visibility=ServiceDetails.Visibility=Visibility.Collapsed; ServiceResults.Visibility=Visibility.Visible; Navigate("catalog");},
                    ()=>{Category.Visibility=ServiceResults.Visibility=Visibility.Collapsed; ServiceDetails.Visibility=Visibility.Visible; Navigate("catalog");});
            }
            CustomerDetail.SetCustomerMode();
            CustomerDetail.UseWideCustomerLayout();
            CustomerDetail.PetRequested += ShowPet;
            CustomerDetail.ViewCustomerRequested += ShowCustomerForm;
            CustomerDetail.EditCustomerRequested += ShowCustomerForm;
            FormCustomer.CancelRequested += HideAddPet;
            AddPet.CancelRequested += HideAddPet;
            Category.CategorySelected += ShowServiceCategory;
            Category.BackRequested += () => Navigate("home");
            if (api == null) Service.BackRequested += () => BackToCategories_Click(this, new RoutedEventArgs());
            Service.ServiceSelected += ShowServiceDetail;
            ServiceDetail.SetCustomerBrowseMode();
            if (api == null) ServiceDetail.CloseRequested += HideServiceDetail;
            Navigate("home");
        }

        private void Navigate_Click(object sender, RoutedEventArgs e)
        {
            if (sender is not Button { Tag: string page }) return;
            if (page == "catalog")
            {
                if (_catalog != null) { _catalog.Open(); return; }
                Category.SetCustomerMode();
                BackToCategories_Click(sender, e);
            }
            else if (page == "profile")
            {
                if (CustomerDetail.CurrentCustomer is { } customer) ShowCustomerForm(customer);
            }
            else Navigate(page);
        }

        private void Navigate(string page)
        {
            HomeSection.Visibility = Visibility.Collapsed;
            ProfileSection.Visibility = Visibility.Collapsed;
            CatalogSection.Visibility = Visibility.Collapsed;
            FrameworkElement target = page switch
            {
                "profile" => ProfileSection,
                "catalog" => CatalogSection,
                _ => HomeSection
            };
            target.Visibility = Visibility.Visible;
            ContentScroll.Visibility = page == "catalog" ? Visibility.Visible : Visibility.Collapsed;
            Dispatcher.BeginInvoke(new Action(() => ContentScroll.ScrollToTop()), DispatcherPriority.Loaded);
        }

        private void Logout_Click(object sender, RoutedEventArgs e)
        {
            if (Window.GetWindow(this) is MainWindow main) { main.SignOut(); return; }
            new LoginViews().Show();
            Window.GetWindow(this)?.Close();
        }

        private void ShowPet(Animal_Spa.Models.PetDetailItem pet)
        {
            // Resolve the selected card against the currently displayed owner, not a second mock lookup.
            var customer = CustomerDetail.CurrentCustomer;
            if (customer == null) return;
            var selectedPet = customer.Pets.Find(item => item.Id == pet.Id);
            if (selectedPet == null) return;
            AddPet.LoadPet(customer.Id, selectedPet, true);
            FormCustomer.Visibility = Visibility.Collapsed;
            AddPet.Visibility = Visibility.Visible;
            Navigate("profile");
        }
        private void ShowCustomerForm(Animal_Spa.Models.CustomerDetailItem customer)
        {
            FormCustomer.LoadCustomer(customer, true);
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
