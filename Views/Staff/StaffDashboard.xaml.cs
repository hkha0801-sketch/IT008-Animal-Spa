using System;
using System.Linq;
using Animal_Spa.Services;
using Animal_Spa.Components;
using static Animal_Spa.Components.SessionPresentation;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Threading;

namespace Animal_Spa.Views.Staff
{
    /// <summary>Staff task navigation; identity must be supplied by authentication.</summary>
    public partial class StaffDashboard : UserControl
    {
        private static readonly Brush ActiveBackground = new SolidColorBrush(System.Windows.Media.Color.FromRgb(64, 151, 211));

        private readonly long? _verifiedStaffId;
        private bool _fromNotification;
        private bool _remoteMode;
        private void ShowRemoteShift(bool show) { HomeSection.Visibility=show?Visibility.Collapsed:Visibility.Visible; ScheduleSection.Visibility=show?Visibility.Visible:Visibility.Collapsed; ScheduleNavButton.Background=show?ActiveBackground:Paint("#ABC8E5"); }
        private StaffShiftSnapshot? _shift;
        private int _demoShiftNumber;
        private bool _localShift;
        public StaffDashboard() : this((long?)null) { }
        public StaffDashboard(PetSpaApi api)
        {
            InitializeComponent();
            _verifiedStaffId = api.Session.User.Id;
            _remoteMode = true;
            _staffApi = api;
            StaffCard.LoadProfile(api.Session.User.Id, api.Session.User.FullName);
            StaffCard.LogoutRequested += () => Logout_Click(this, new RoutedEventArgs());
            MyTasks.SessionRequested += id => RemoteRun(() => OpenRemoteTask(id));
            MyTasks.RefreshRequested += () => RemoteRun(RefreshRemoteTasks);
            MyShift.BackRequested += () => RemoteRun(() => RemoteNavigate("home"));
            MyShift.ShiftActionRequested += OpenRemoteShiftDialog;
            Notifications.BackRequested += () => RemoteRun(() => RemoteNavigate("home"));
            Notifications.RefreshRequested += () => RemoteRun(RefreshRemoteNotifications);
            Notifications.RemoteNotificationRequested += n => RemoteRun(() => OpenRemoteNotification(n));
            Loaded += (_, _) => RemoteRun(() => RemoteNavigate("home"));
        }
        public StaffDashboard(long? verifiedStaffId)
        {
            _verifiedStaffId = verifiedStaffId;
            InitializeComponent();
            var staff = verifiedStaffId.HasValue ? BookingWorkflowStore.Current.GetStaffMembers().FirstOrDefault(x => x.Id == verifiedStaffId.Value && x.IsActive) : null;
            StaffCard.LoadProfile(staff?.Id, staff?.Name);
            StaffCard.LogoutRequested += () => Logout_Click(this, new RoutedEventArgs());
            MyTasks.SessionRequested += ShowTask;
            MyShift.BackRequested += () => Navigate("home");
            MyShift.ShiftActionRequested += OpenShiftDialog;
            Notifications.BackRequested += () => Navigate("home");
            Notifications.SessionRequested += id => { Navigate("sessions"); _fromNotification = true; ShowTask(id); };
            Loaded += (_, _) => RefreshSummary();
            Navigate("home");
        }

        private void Navigate_Click(object sender, RoutedEventArgs e)
        {
            if (sender is Button button && button.Tag is string page) { if (_remoteMode) { RemoteRun(() => RemoteNavigate(page)); return; } Navigate(page); }
        }

        private void Navigate(string page)
        {
            TaskDialogHost.Content = null; TaskDetailHost.Content = null; TaskDetailArea.Visibility = Visibility.Collapsed;
            ShiftDialogHost.Content = null;
            MyShift.Visibility = Visibility.Visible;
            HomeSection.Visibility = Visibility.Collapsed;
            SessionsSection.Visibility = Visibility.Collapsed;
            ScheduleSection.Visibility = Visibility.Collapsed;
            StaffProfileSection.Visibility = Visibility.Collapsed;

            (StackPanel section, Button nav, string title, string description) target = page switch
            {
                "sessions" => (SessionsSection, SessionsNavButton, "MY TASKS", "Your assigned service sessions"),
                "schedule" => (ScheduleSection, ScheduleNavButton, "MY SHIFT", "View and manage your working shift"),
                "staffprofile" => (StaffProfileSection, StaffProfileNavButton, "NOTIFICATIONS", "Assignments and service reminders"),
                _ => (HomeSection, HomeNavButton, "", ""),
            };
            target.section.Visibility = Visibility.Visible;
            _fromNotification = false;
            if(page == "sessions") ShowTasks();
            if(page == "schedule") {
                if (!_verifiedStaffId.HasValue && (_shift == null || _shift.State == "COMPLETED")) NewDemoShift();
                RenderShift();
            }
            if(page == "staffprofile") Notifications.LoadStaff(_verifiedStaffId);
            RefreshSummary();
            foreach (Button b in new[] { HomeNavButton, SessionsNavButton, ScheduleNavButton, StaffProfileNavButton })
            {
                b.Background = b == HomeNavButton ? Paint("#D9D9D9") : b == target.nav ? ActiveBackground : Paint("#ABC8E5");
                b.Foreground = Brushes.Black;
            }
            Dispatcher.BeginInvoke(new Action(() => ContentScroll.ScrollToTop()), DispatcherPriority.Loaded);
        }

        private void ShowTasks()
        {
            if (_fromNotification) { _fromNotification = false; Navigate("staffprofile"); return; }
            TaskDialogHost.Content = null; TaskDetailHost.Content = null; TaskDetailArea.Visibility = Visibility.Collapsed;
            MyTasks.Visibility = Visibility.Visible;
            MyTasks.LoadStaff(_verifiedStaffId);
        }
        private void ShowTask(long id)
        {
            if (!_verifiedStaffId.HasValue || _verifiedStaffId.Value <= 0) return;
            var store = BookingWorkflowStore.Current;
            var session = store.GetSessions().FirstOrDefault(x => x.Id == id);
            if (!store.GetStaffMembers().Any(x => x.Id == _verifiedStaffId.Value && x.IsActive) || session == null || session.StaffId != _verifiedStaffId.Value || State(session) == "CANCELLED") return;
            var detail = new SESSION_DETAIL();
            detail.BackRequested += ShowTasks;
            detail.StaffSessionChanged += changedId => { RefreshSummary(); ShowTask(changedId); };
            detail.DialogRequested += (dialog, wireBack) => {
                TaskDetailHost.Visibility = Visibility.Collapsed;
                TaskDialogHost.Content = dialog;
                wireBack(() => { if (!ReferenceEquals(TaskDialogHost.Content, dialog)) return; TaskDialogHost.Content = null; TaskDetailHost.Visibility = Visibility.Visible; });
            };
            detail.LoadSession(id, _verifiedStaffId.Value);
            TaskDialogHost.Content = null;
            TaskDetailHost.Content = detail;
            TaskDetailHost.Visibility = Visibility.Visible;
            MyTasks.Visibility = Visibility.Collapsed;
            TaskDetailArea.Visibility = Visibility.Visible;
        }

        // The authenticated shift provider may supply a snapshot later; no invented shift hours.
        public void LoadShiftSnapshot(StaffShiftSnapshot? shift)
        {
            _localShift = false;
            _shift = _verifiedStaffId.HasValue && _verifiedStaffId.Value > 0 && shift?.StaffId == _verifiedStaffId.Value ? shift : null;
            RefreshSummary();
            RenderShift();
        }

        private void NewDemoShift()
        {
            _localShift = true;
            _shift = new StaffShiftSnapshot(0, $"DEMO-SH{++_demoShiftNumber:000}", "Offline demo staff", DateTime.Today, "08:00", "17:00", "SCHEDULED", null, null);
        }

        private void RenderShift()
        {
            if (_localShift && _shift != null) MyShift.LoadOfflineDemo(_shift);
            else MyShift.LoadStaff(_verifiedStaffId, _shift);
        }

        private void OpenShiftDialog()
        {
            var expected = _shift;
            if (expected == null || expected.State is not ("SCHEDULED" or "WORKING")) return;
            bool canConfirm = _localShift;
            void Back() { ShiftDialogHost.Content = null; MyShift.Visibility = Visibility.Visible; RenderShift(); }
            void Confirm()
            {
                if (!_localShift || !ReferenceEquals(_shift, expected)) { Back(); return; }
                string now = DateTime.Now.ToString("dd/MM/yyyy HH:mm:ss");
                _shift = expected.State == "SCHEDULED" ? expected with { State = "WORKING", ActualStart = now } : expected with { State = "COMPLETED", ActualEnd = now };
                Back(); RefreshSummary();
            }
            if (expected.State == "SCHEDULED")
            {
                var d = new START_SHIFT_DIALOG();
                d.LoadContext($"Shift {expected.Id}", $"Scheduled: {expected.ScheduledStart} – {expected.ScheduledEnd}", canConfirm);
                d.CancelRequested += Back; d.ConfirmRequested += Confirm; ShiftDialogHost.Content = d;
            }
            else
            {
                var d = new END_SHIFT_DIALOG();
                d.LoadContext($"Shift {expected.Id}", "Status: WORKING", canConfirm);
                d.CancelRequested += Back; d.ConfirmRequested += Confirm; ShiftDialogHost.Content = d;
            }
            MyShift.Visibility = Visibility.Collapsed;
        }

        private void RefreshSummary()
        {
            var store = BookingWorkflowStore.Current;
            var staff = _verifiedStaffId.HasValue ? store.GetStaffMembers().FirstOrDefault(x => x.Id == _verifiedStaffId.Value && x.IsActive) : null;
            var shift = staff != null || _localShift ? _shift : null;
            string? hours = shift == null ? null : $"{shift.ScheduledStart} – {shift.ScheduledEnd}";
            StaffCard.LoadProfile(staff?.Id, staff?.Name, hours);
            if (_localShift) StaffCard.LoadOfflineDemo(hours);
            ShiftHours.Text = hours ?? "—";
            ShiftStatus.Text = shift?.State ?? "UNAVAILABLE";
            ShiftStatus.Foreground = Paint(ShiftStatus.Text == "SCHEDULED" ? "#946C19" : ShiftStatus.Text is "WORKING" or "COMPLETED" ? "#28765B" : "#526D80");
            AssignedTaskCards.Children.Clear();
            if (staff == null)
            {
                AssignedTaskCards.Children.Add(Text("Staff identity not verified. Assigned tasks are unavailable.", 15));
                return;
            }
            var rooms = store.GetRooms();
            var sessions = store.GetSessions().Where(x => x.StaffId == staff.Id && (State(x) is "WAITING" or "IN_PROGRESS")).OrderBy(x => x.StartTime).ThenBy(x => x.Id).ToList();
            foreach (var session in sessions)
            {
                var booking = store.GetBooking(session.BookingId);
                var row = new DockPanel();
                Mascot(row, booking.PetSpecies);
                var info = new StackPanel();
                Heading(info, Service(booking), State(session));
                info.Children.Add(Text($"{booking.PetName} · {rooms.FirstOrDefault(x => x.Id == session.RoomId)?.Name ?? "Unknown room"}", 14));
                row.Children.Add(info);
                var tile = new Button { Content = row, Background = Paint("#ABC8E5"), Foreground = Brushes.Black, BorderThickness = new Thickness(0), Padding = new Thickness(10), Margin = new Thickness(0,0,0,8), HorizontalContentAlignment = HorizontalAlignment.Stretch, Cursor = System.Windows.Input.Cursors.Hand, Style = (Style)Resources["DashboardButtonStyle"] };
                tile.Click += (_, _) => { Navigate("sessions"); ShowTask(session.Id); };
                AssignedTaskCards.Children.Add(tile);
            }
            if (sessions.Count == 0) AssignedTaskCards.Children.Add(Text("No active assigned tasks.", 15));
        }

        private void Logout_Click(object sender, RoutedEventArgs e)
        {
            if (Window.GetWindow(this) is MainWindow main) { main.SignOut(); return; }
            new LoginViews().Show();
            Window.GetWindow(this)?.Close();
        }
    }
}
