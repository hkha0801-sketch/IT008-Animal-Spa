using System.Globalization;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using Animal_Spa.Models;
using Animal_Spa.Services;

namespace Animal_Spa.Components;

public partial class BOOKING_LIST : UserControl
{
    private static readonly string[] Statuses =
        { "ALL", "COMPLETED", "CONFIRMED", "PAID", "PENDING", "CANCELLED", "CHECKED_IN" };
    private const int PageSize = 6;
    private int _limit = PageSize;
    private IReadOnlyList<ReceptionistBooking> _rows = Array.Empty<ReceptionistBooking>();
    private HashSet<long> _handedOver = new();
    private bool _remote;
    private bool _ready;
    public event Action<long>? ViewRequested;
    public event Action<long, string>? ActionRequested;

    public BOOKING_LIST()
    {
        InitializeComponent();
        Status.ItemsSource = Statuses.Select(s => s == "ALL" ? "All Status" : s.Replace('_', ' ')).ToArray();
        Status.SelectedIndex = 0;
        foreach (var status in Statuses.Where(s => s != "CHECKED_IN"))
        {
            var chip = new Button { Content = status, Tag = status, Margin = new Thickness(0, 0, 5, 0) };
            chip.Click += (_, _) => Status.SelectedIndex = Array.IndexOf(Statuses, status);
            Chips.Children.Add(chip);
        }
        _ready = true;
        Render();
    }

    public void LoadRemote(IReadOnlyList<ReceptionistBooking> rows, HashSet<long> handedOver)
    {
        _remote = true;
        _rows = rows;
        _handedOver = handedOver;
        Render();
    }

    public void Refresh()
    {
        if (!_remote)
        {
            var store = BookingWorkflowStore.Current;
            _rows = store.GetBookings().ToList();
            _handedOver = store.GetSessions().Select(s => s.BookingId).ToHashSet();
        }
        Render();
    }

    private void Filter_Changed(object sender, TextChangedEventArgs e) => Reset();
    private void Date_Changed(object sender, SelectionChangedEventArgs e) => Reset();
    private void Status_Changed(object sender, SelectionChangedEventArgs e) => Reset();
    private void Reset()
    {
        if (!_ready) return;
        _limit = PageSize;
        ListScroll.ScrollToTop();
        Render();
    }

    private void More_Click(object sender, RoutedEventArgs e)
    {
        _limit += PageSize;
        Render();
    }

    private void Action_Click(object sender, RoutedEventArgs e)
    {
        if (sender is not Button { DataContext: BookingRow row, Tag: string action, IsEnabled: true }) return;
        if (action == "detail") ViewRequested?.Invoke(row.Booking.Id);
        else ActionRequested?.Invoke(row.Booking.Id, action);
    }

    private static int StatusOrder(string status)
    {
        int index = Array.IndexOf(Statuses, status);
        return index < 0 ? int.MaxValue : index;
    }

    private void Render()
    {
        var status = Status.SelectedIndex < 0 ? "ALL" : Statuses[Status.SelectedIndex];
        foreach (Button chip in Chips.Children)
        {
            bool active = Equals(chip.Tag, status);
            chip.Background = new SolidColorBrush(active ? Color.FromRgb(68,155,224) : Color.FromRgb(239,245,251));
            chip.Foreground = active ? Brushes.White : Foreground;
        }
        var query = Search.Text.Trim();
        bool Matches(string value) => value.Contains(query, StringComparison.OrdinalIgnoreCase);
        var list = _rows.Where(b => (status == "ALL" || b.Status == status)
            && (Date.SelectedDate == null || b.BookingTime.LocalDateTime.Date == Date.SelectedDate.Value.Date)
            && (Matches(b.CustomerId.ToString()) || Matches(b.ContactPhone) || Matches(b.CustomerName)
                || Matches(b.BookingCode) || Matches(b.PetName)))
            .OrderBy(b => StatusOrder(b.Status))
            .ThenBy(b => b.BookingTime).ThenBy(b => b.Id).ToList();

        Rows.ItemsSource = list.Take(_limit).Select(b => new BookingRow(b, _handedOver.Contains(b.Id), _remote)).ToArray();
        Empty.Text = _rows.Count == 0 ? "No bookings yet. Create a booking first." : "No bookings match your filters.";
        Empty.Visibility = list.Count == 0 ? Visibility.Visible : Visibility.Collapsed;
        Count.Text = $"Showing {Math.Min(_limit, list.Count)} of {list.Count} bookings";
        More.IsEnabled = list.Count > _limit;
    }

    private sealed record BookingRow(ReceptionistBooking Booking, bool HandedOver, bool Remote)
    {
        public string Title => $"#{Booking.BookingCode} — {Booking.CustomerName}";
        public string Subtitle => $"{Booking.PetName}  •  {Booking.BookingTime.LocalDateTime:HH:mm}";
        public string Summary => $"{Title}\n{Booking.BookingTimeText} · {Booking.ContactPhone}\n{Booking.ServiceSummary}";
        public string Total => Booking.Services.Sum(s => s.UnitPrice).ToString("N0", CultureInfo.GetCultureInfo("vi-VN")) + "đ";
        public string AnimalIcon => "/Animal-Spa;component/Asset/animal/" + (Booking.PetSpecies.ToUpperInvariant() switch
        {
            "DOG" => "DOG.png", "CAT" => "CAT.png", "HAMSTER" => "HAMSTER.png", _ => "BEAR.png"
        });
        public string StatusLabel => Booking.Status.Replace('_', ' ');
        public string StatusColor => Booking.Status switch
        {
            "COMPLETED" or "PAID" => "#24795B",
            "CANCELLED" => "#B74F45",
            "PENDING" => "#95680B",
            _ => "#347FB9"
        };
        public bool CanAssign => Booking.Status == "CONFIRMED" && !HandedOver;
        public bool CanBill => Remote && Booking.Status is "COMPLETED" or "PAID";
        public bool CanCancel => Booking.Status == "PENDING";
        public string RoomHint => CanAssign ? "Choose room & staff" : HandedOver
            ? "Already assigned. See the session group." : "Confirm this booking first.";
        public string BillingHint => !Remote ? "Sign in to use billing." : CanBill
            ? (Booking.Status == "PAID" ? "View paid invoice" : "Create or view invoice")
            : "Billing requires a completed or paid booking.";
        public string CancelHint => CanCancel ? "Cancel booking" : "Only pending bookings can be cancelled here.";
    }
}
