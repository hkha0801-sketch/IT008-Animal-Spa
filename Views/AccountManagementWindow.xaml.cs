using System.Linq;
using System.Net;
using System.Windows;
using System.Windows.Controls;
using Animal_Spa.Models;
using Animal_Spa.Services;

namespace Animal_Spa;

public partial class AccountManagementWindow : Window
{
    private readonly LoginResponse session;
    private readonly bool issueActivation;
    private readonly ApiClient api = new();

    public bool SessionExpired { get; private set; }

    public AccountManagementWindow(LoginResponse session, bool issueActivation)
    {
        this.session = session;
        this.issueActivation = issueActivation;
        InitializeComponent();
        Title = issueActivation ? "Cấp mã kích hoạt cho khách hàng" : "Quản lý tài khoản nhân viên";
        ProfileLabel.Text = issueActivation ? "Chọn hồ sơ của khách đã được xác minh" : "Chọn hồ sơ nhân viên";
        StaffControls.Visibility = issueActivation ? Visibility.Collapsed : Visibility.Visible;
    }

    private async void LoadProfiles(object sender, RoutedEventArgs e)
    {
        SetBusy(true);
        ProfileList.ItemsSource = null;
        StatusText.Text = "Đang tải hồ sơ…";
        try
        {
            var reply = issueActivation ? await api.GetCustomersAsync(session) : await api.GetStaffAsync(session);
            if (!IsLoaded || EndExpiredSession(reply.Status)) return;
            if (reply.Status is not (HttpStatusCode.OK or HttpStatusCode.NotFound))
            {
                StatusText.Text = FailureMessage(reply.Status);
                return;
            }

            var profiles = (reply.Value ?? [])
                .Where(profile => issueActivation ? profile.Status == "ACTIVE"
                    : session.Role == "admin" || profile.Role is "STAFF" or "RECEPTIONIST")
                .ToArray();
            ProfileList.ItemsSource = profiles;
            StatusText.Text = profiles.Length == 0 ? "Không có hồ sơ phù hợp." : "";
        }
        finally
        {
            SetBusy(false);
        }
    }

    private void ProfileChanged(object sender, SelectionChangedEventArgs e)
    {
        if (!IsInitialized) return;
        PasswordInput.Clear();
        ActivationOutput.Clear();
        ActivationOutput.Visibility = Visibility.Collapsed;
        SubmitButton.IsEnabled = ReloadButton.IsEnabled && ProfileList.SelectedItem is AccountProfile;
    }

    private void ActionChanged(object sender, SelectionChangedEventArgs e)
    {
        if (PasswordControls is null) return;
        PasswordInput.Clear();
        PasswordControls.Visibility = ActionList.SelectedIndex < 2 ? Visibility.Visible : Visibility.Collapsed;
    }

    private async void Submit_Click(object sender, RoutedEventArgs e)
    {
        if (ProfileList.SelectedItem is not AccountProfile profile) return;
        var action = ActionList.SelectedIndex;
        var password = PasswordInput.Password;
        if (!issueActivation && action < 2 && (password.Length < 12 || string.IsNullOrWhiteSpace(password)))
        {
            StatusText.Text = "Nhập mật khẩu mới từ 12 ký tự.";
            return;
        }

        SetBusy(true);
        ActivationOutput.Clear();
        ActivationOutput.Visibility = Visibility.Collapsed;
        try
        {
            if (issueActivation)
            {
                var reply = await api.IssueActivationAsync(session, profile.Id);
                if (!IsLoaded || EndExpiredSession(reply.Status)) return;
                if (reply is { Status: HttpStatusCode.OK, Value.ActivationToken.Length: > 0 })
                {
                    ActivationOutput.Text = reply.Value.ActivationToken;
                    ActivationOutput.Visibility = Visibility.Visible;
                    StatusText.Text = "Trao mã này cho khách đã xác minh. Mã có hiệu lực 15 phút.";
                }
                else
                {
                    StatusText.Text = FailureMessage(reply.Status);
                }
                return;
            }

            var status = action == 0
                ? (await api.CreateStaffAccountAsync(session, profile.Id, password)).Status
                : (await api.UpdateStaffAccountAsync(session, profile.Id, action == 1
                    ? (object)new { password } : new { isEnabled = action == 3 })).Status;
            if (!IsLoaded || EndExpiredSession(status)) return;
            PasswordInput.Clear();
            StatusText.Text = status is HttpStatusCode.Created or HttpStatusCode.NoContent
                ? "Đã lưu thay đổi tài khoản." : FailureMessage(status);
        }
        finally
        {
            SetBusy(false);
        }
    }

    private bool EndExpiredSession(HttpStatusCode? status)
    {
        if (status != HttpStatusCode.Unauthorized) return false;
        SessionExpired = true;
        Close();
        return true;
    }

    private void SetBusy(bool busy)
    {
        ProfileList.IsEnabled = StaffControls.IsEnabled = ReloadButton.IsEnabled = !busy;
        SubmitButton.IsEnabled = !busy && ProfileList.SelectedItem is AccountProfile;
    }

    private static string FailureMessage(HttpStatusCode? status) => status switch
    {
        HttpStatusCode.BadRequest => "Kiểm tra thông tin đã nhập.",
        HttpStatusCode.Forbidden => "Bạn không có quyền thực hiện thao tác này.",
        HttpStatusCode.NotFound => "Hồ sơ hoặc tài khoản không còn phù hợp với thao tác đã chọn.",
        HttpStatusCode.Conflict => "Tài khoản đã tồn tại, số đăng nhập bị trùng hoặc trạng thái hiện tại không cho phép thao tác.",
        _ => "Máy chủ chưa xác nhận thao tác. Kiểm tra kết nối rồi thử lại."
    };
}
