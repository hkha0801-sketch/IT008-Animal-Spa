using Animal_Spa.Services;
using System;
using System.Windows;
using System.Windows.Media;

namespace Animal_Spa
{
    public partial class LoginViews : Window
    {
        private string _selectedRole = "Customer";

        private bool _isPasswordVisible = false;

        private readonly SolidColorBrush ActiveColor =
            new SolidColorBrush(Color.FromRgb(131, 184, 228));

        private readonly SolidColorBrush TransparentColor =
            Brushes.Transparent;

        public LoginViews()
        {
            InitializeComponent();
        }

        private void SelectRole(string role)
        {
            _selectedRole = role;
            UsernameLabel.Text = role == "Receptionist" ? "Phone / Username" : "Phone Number";
            LoginHint.Text = role == "Receptionist" ? "Staff phone or demo admin username" : "Sign in with your registered phone number";
            LoginTitle.Text = role == "Receptionist" ? "RECEP LOGIN" : role.ToUpperInvariant() + " LOGIN";
            CustomerButton.Background = role == "Customer" ? ActiveColor : TransparentColor;
            StaffButton.Background = role == "Staff" ? ActiveColor : TransparentColor;
            RecepButton.Background = role == "Receptionist" ? ActiveColor : TransparentColor;
            ErrorText.Text = "";
        }

        private void CustomerButton_Click(object sender, RoutedEventArgs e) => SelectRole("Customer");
        private void StaffButton_Click(object sender, RoutedEventArgs e) => SelectRole("Staff");
        private void RecepButton_Click(object sender, RoutedEventArgs e) => SelectRole("Receptionist");

        private void ShowPasswordButton_Click(object sender, RoutedEventArgs e)
        {
            if (_isPasswordVisible)
            {

                PasswordInput.Password = PasswordVisibleInput.Text;

                PasswordVisibleInput.Visibility = Visibility.Collapsed;
                PasswordInput.Visibility = Visibility.Visible;

                ShowPasswordButton.ToolTip = "Show password";

                PasswordInput.Focus();

                _isPasswordVisible = false;
            }
            else
            {

                PasswordVisibleInput.Text = PasswordInput.Password;

                PasswordInput.Visibility = Visibility.Collapsed;
                PasswordVisibleInput.Visibility = Visibility.Visible;

                ShowPasswordButton.ToolTip = "Hide password";

                PasswordVisibleInput.Focus();

                PasswordVisibleInput.CaretIndex =
                    PasswordVisibleInput.Text.Length;

                _isPasswordVisible = true;
            }
        }

        // Backend authentication; the role selector is not an authorization grant.
        private async void LoginButton_Click(object sender, RoutedEventArgs e)
        {
            string username = UsernameTextBox.Text.Trim();

            string password = _isPasswordVisible
                ? PasswordVisibleInput.Text
                : PasswordInput.Password;

            ErrorText.Text = "";

            if (string.IsNullOrWhiteSpace(username))
            {
                ErrorText.Text = _selectedRole == "Receptionist" ? "Enter phone or username." : "Please enter your phone number.";

                UsernameTextBox.Focus();

                return;
            }

            if (string.IsNullOrWhiteSpace(password))
            {
                ErrorText.Text = "Please enter your password.";

                if (_isPasswordVisible)
                {
                    PasswordVisibleInput.Focus();
                }
                else
                {
                    PasswordInput.Focus();
                }

                return;
            }

            

            LoginButton.IsEnabled = CustomerButton.IsEnabled = StaffButton.IsEnabled = RecepButton.IsEnabled = false;
            PetSpaApi? api = null;
            try
            {
                // The demo account never authenticates with the server or receives a token.
                if (username.Equals("admin", StringComparison.OrdinalIgnoreCase))
                {
                    if (_selectedRole != "Receptionist" || password != "123456")
                    {
                        ErrorText.Text = _selectedRole == "Receptionist" ? "Incorrect demo password." : "Select RECEP for admin.";
                        return;
                    }
                    var demo = new MainWindow(new Views.Admin.AdminDashboard());
                    PasswordInput.Clear();
                    PasswordVisibleInput.Clear();
                    demo.Show();
                    Close();
                    return;
                }
                api = new PetSpaApi();
                var session = await api.LoginAsync(username, password, _selectedRole.ToLowerInvariant());
                var profile = session.Role == "customer" ? await api.GetCustomerAsync(session.User.Id) : null;
                var customers = session.Role is "receptionist" or "manager" ? await api.GetCustomersAsync() : null;
                var dashboardWindow = new MainWindow(api, profile, customers);
                dashboardWindow.Show();
                api = null; // Ownership transferred to the dashboard window.
                PasswordInput.Clear(); PasswordVisibleInput.Clear();
                Close();
            }
            catch (Exception ex) { ErrorText.Text = ex.Message; }
            finally { api?.Dispose(); LoginButton.IsEnabled = CustomerButton.IsEnabled = StaffButton.IsEnabled = RecepButton.IsEnabled = true; }
        }
    }
}
