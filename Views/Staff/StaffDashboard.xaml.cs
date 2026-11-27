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
        private static readonly Brush ActiveBackground = new SolidColorBrush(Color.FromRgb(64, 151, 211));

        private readonly long? _verifiedStaffId;
        private bool _fromNotification;
        private StaffShiftSnapshot? _shift;
        public StaffDashboard() : this(null) { }
        public StaffDashboard(long? verifiedStaffId)
        {
            _verifiedStaffId = verifiedStaffId;
            InitializeComponent();
            var staff = verifiedStaffId.HasValue ? BookingWorkflowStore.Current.GetStaffMembers().FirstOrDefault(x => x.Id == verifiedStaffId.Value && x.IsActive) : null;
            StaffCard.LoadProfile(staff?.Id, staff?.Name);
            StaffCard.LogoutRequested += () => Logout_Click(this, new RoutedEventArgs());
            MyTasks.SessionRequested += ShowTask;
            TaskDetail.BackRequested += ShowTasks;
            MyShift.BackRequested += () => Navigate("home");
            Notifications.BackRequested += () => Navigate("home");
            Notifications.SessionRequested += id => { Navigate("sessions"); _fromNotification = true; ShowTask(id); };
            Loaded += (_, _) => RefreshSummary();
            Navigate("home");
        }

        private void Navigate_Click(object sender, RoutedEventArgs e)
        {
            if (sender is Button button && button.Tag is string page) Navigate(page);
        }

        private void Navigate(string page)
        {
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
            if(page == "schedule") { MyShift.LoadStaff(_verifiedStaffId); if (_shift != null) MyShift.LoadStaff(_verifiedStaffId, _shift); }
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
            TaskDetail.Visibility = Visibility.Collapsed;
            MyTasks.Visibility = Visibility.Visible;
            MyTasks.LoadStaff(_verifiedStaffId);
        }
        private void ShowTask(long id)
        {
            if (!_verifiedStaffId.HasValue || _verifiedStaffId.Value <= 0) return;
            var store = BookingWorkflowStore.Current;
            var session = store.GetSessions().FirstOrDefault(x => x.Id == id);
            if (!store.GetStaffMembers().Any(x => x.Id == _verifiedStaffId.Value && x.IsActive) || session == null || session.StaffId != _verifiedStaffId.Value || State(session) == "CANCELLED") return;
            TaskDetail.LoadSession(id, _verifiedStaffId.Value);
            MyTasks.Visibility = Visibility.Collapsed;
            TaskDetail.Visibility = Visibility.Visible;
        }

        // The authenticated shift provider may supply a snapshot later; no invented shift hours.
        public void LoadShiftSnapshot(StaffShiftSnapshot? shift)
        {
            _shift = _verifiedStaffId.HasValue && _verifiedStaffId.Value > 0 && shift?.StaffId == _verifiedStaffId.Value ? shift : null;
            RefreshSummary();
            MyShift.LoadStaff(_verifiedStaffId, _shift);
        }

        private void RefreshSummary()
        {
            var store = BookingWorkflowStore.Current;
            var staff = _verifiedStaffId.HasValue ? store.GetStaffMembers().FirstOrDefault(x => x.Id == _verifiedStaffId.Value && x.IsActive) : null;
            var shift = staff != null ? _shift : null;
            string? hours = shift == null ? null : $"{shift.ScheduledStart} – {shift.ScheduledEnd}";
            StaffCard.LoadProfile(staff?.Id, staff?.Name, hours);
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
            new LoginViews().Show();
            Window.GetWindow(this)?.Close();
        }
    }
}
