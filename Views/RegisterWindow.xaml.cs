using System.Net;
using System.Windows;
using Animal_Spa.Services;

namespace Animal_Spa;

public partial class RegisterWindow : Window
{
    public string Phone => PhoneInput.Text.Trim();

    public RegisterWindow(string phone)
    {
        InitializeComponent();
        PhoneInput.Text = phone;
    }

    private async void Submit_Click(object sender, RoutedEventArgs e)
    {
        var password = PasswordInput.Password;
        var activationToken = ActivationInput.Text.Trim();
        if (Phone.Length == 0 || password.Length < 12 || string.IsNullOrWhiteSpace(password) || activationToken.Length == 0)
        {
            StatusText.Text = "Nhập số điện thoại, mật khẩu từ 12 ký tự và mã kích hoạt.";
            return;
        }

        SubmitButton.IsEnabled = PhoneInput.IsEnabled = PasswordInput.IsEnabled = ActivationInput.IsEnabled = false;
        try
        {
            var reply = await new ApiClient().RegisterAsync(Phone, password, activationToken);
            if (!IsLoaded) return;
            if (reply is { Status: HttpStatusCode.Created, Value.CustomerId: > 0 })
            {
                PasswordInput.Clear();
                ActivationInput.Clear();
                DialogResult = true;
                return;
            }

            StatusText.Text = reply.Status switch
            {
                HttpStatusCode.BadRequest => "Kiểm tra số điện thoại và mã kích hoạt, hoặc liên hệ quầy.",
                HttpStatusCode.Conflict => "Hồ sơ hoặc số điện thoại đã có tài khoản.",
                HttpStatusCode.TooManyRequests => "Vui lòng đợi trước khi thử đăng ký lại.",
                _ => "Chưa nhận được xác nhận đăng ký. Kiểm tra kết nối rồi thử lại."
            };
        }
        finally
        {
            SubmitButton.IsEnabled = PhoneInput.IsEnabled = PasswordInput.IsEnabled = ActivationInput.IsEnabled = true;
        }
    }
}
