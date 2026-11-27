using System;
using System.Linq;
using Animal_Spa.Services;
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
            if(page == "schedule") MyShift.LoadStaff(_verifiedStaffId);
            if(page == "staffprofile") Notifications.LoadStaff(_verifiedStaffId);
            PageTitle.Text = target.title;
            PageDescription.Text = target.description;
            foreach (Button b in new[] { HomeNavButton, SessionsNavButton, ScheduleNavButton, StaffProfileNavButton })
            {
                b.Background = b == target.nav ? ActiveBackground : Brushes.Transparent;
                b.Foreground = Brushes.White;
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
            TaskDetail.LoadSession(id, _verifiedStaffId.Value);
            MyTasks.Visibility = Visibility.Collapsed;
            TaskDetail.Visibility = Visibility.Visible;
        }

        private void Logout_Click(object sender, RoutedEventArgs e)
        {
            new LoginViews().Show();
            Window.GetWindow(this)?.Close();
        }
    }
}
