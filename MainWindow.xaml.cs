using System.Windows;
using Animal_Spa.Views.Receptionist;
using Animal_Spa.Views.Customer;
using Animal_Spa.Views.Staff;
using Animal_Spa.Services;
using Animal_Spa.Models;

namespace Animal_Spa;
public partial class MainWindow : Window
{
    private readonly PetSpaApi _api;
    private bool _loggingOut;
    public MainWindow(PetSpaApi api, CustomerDetailItem? profile, ApiCustomer[]? customers)
    {
        _api = api;
        InitializeComponent();
        MainContent.Content = api.Session.Role switch
        {
            "customer" => new CustomerDashboard(api, profile ?? throw new System.InvalidOperationException("Missing customer profile.")),
            "receptionist" or "manager" => new ReceptionistDashboard(api, customers ?? throw new System.InvalidOperationException("Missing customer list.")),
            "staff" => new StaffDashboard(api),
            _ => throw new System.InvalidOperationException("Unsupported account role.")
        };
        Closed += (_, _) => _api.Dispose();
    }
    public async void SignOut()
    {
        if (_loggingOut) return;
        _loggingOut = true; IsEnabled = false;
        try { await _api.LogoutAsync(); }
        catch { MessageBox.Show("Local session cleared. Server logout could not be confirmed.", "Logout"); }
        new LoginViews().Show(); Close();
    }
}
