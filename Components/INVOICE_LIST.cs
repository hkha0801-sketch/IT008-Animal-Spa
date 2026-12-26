using System.Collections.ObjectModel;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using Animal_Spa.Models;

namespace Animal_Spa.Components;

public partial class INVOICE_LIST : UserControl
{
    public event Action<BillingFilter>? SearchRequested;
    public event Action? MoreRequested;
    public event Action<long>? ViewRequested, DiscountRequested;
    public event Action<ApiInvoiceSummary>? QrRequested;
    private readonly HashSet<long> _ids = new();
    private readonly ObservableCollection<Row> _rows = new();
    private bool _resetting;

    private sealed record Row(ApiInvoiceSummary Invoice, bool Manager, bool Pending)
    {
        public string Code => $"#INV{Invoice.Id:000}";
        public string Subtitle => $"Booking #{Invoice.BookingId}  ·  {Invoice.CreatedAt?.ToLocalTime():dd/MM/yyyy}";
        public string Total => BillingRules.Money(Invoice.TotalAmount);
        public string Status => "● " + Invoice.Status;
        public Brush Color => Invoice.Status == "PAID" ? Brushes.SeaGreen : Brushes.DarkGoldenrod;
        public bool CanDiscount => Manager && Invoice.Status == "UNPAID" && !Pending;
        public bool CanViewQr => Invoice.CanViewPaymentQr(Pending);
        public string DiscountHint => !Manager ? "Apply Discount requires a manager." :
            Pending ? "Resolve the pending payment first." : CanDiscount ? "Apply Discount" : "Paid invoice";
        public string QrHint => Invoice.Status == "PAID" ? "Already paid" :
            Pending ? "Resolve the pending payment first." : CanViewQr ? "View QR" : "Payment QR unavailable";
    }

    public INVOICE_LIST()
    {
        InitializeComponent();
        Rows.ItemsSource = _rows;
        UpdateChips();
    }

    public void ResetFilters()
    {
        _resetting = true;
        BookingIdInput.Clear();
        DateInput.SelectedDate = null;
        StatusInput.SelectedIndex = 0;
        _resetting = false;
        UpdateChips();
    }

    public void ShowLoading()
    {
        ErrorText.Text = "";
        _rows.Clear();
        _ids.Clear();
        ListScroll.ScrollToTop();
        Empty.Visibility = Visibility.Collapsed;
        Count.Text = "Loading invoices...";
        More.IsEnabled = false;
    }

    public void ShowError(string message, bool canRetryMore = false)
    {
        ErrorText.Text = message;
        Count.Text = $"Showing {_ids.Count} invoices";
        More.IsEnabled = canRetryMore;
    }

    public void SetPage(ApiInvoicePage page, bool append, bool manager, Func<long,bool> pending)
    {
        ErrorText.Text = "";
        if (!append) { _rows.Clear(); _ids.Clear(); }
        foreach (var invoice in page.Items)
        {
            if (_ids.Contains(invoice.Id)) continue;
            var row = new Row(invoice, manager, invoice.Status == "UNPAID" && pending(invoice.Id));
            _ids.Add(invoice.Id);
            _rows.Add(row);
        }
        Empty.Visibility = _rows.Count == 0 ? Visibility.Visible : Visibility.Collapsed;
        Count.Text = $"Showing {_ids.Count} invoices";
        More.IsEnabled = !string.IsNullOrEmpty(page.NextCursor);
    }

    private void View_Click(object sender, RoutedEventArgs e)
    {
        if (sender is Button { DataContext: Row row }) ViewRequested?.Invoke(row.Invoice.Id);
    }

    private void Discount_Click(object sender, RoutedEventArgs e)
    {
        if (sender is Button { DataContext: Row row } && row.CanDiscount) DiscountRequested?.Invoke(row.Invoice.Id);
    }

    private void Qr_Click(object sender, RoutedEventArgs e)
    {
        if (sender is Button { DataContext: Row row } && row.CanViewQr) QrRequested?.Invoke(row.Invoice);
    }

    private void UpdateChips()
    {
        foreach (Button chip in Chips.Children)
        {
            bool active = Chips.Children.IndexOf(chip) == StatusInput.SelectedIndex;
            chip.Background = new SolidColorBrush(active ? Color.FromRgb(68,155,224) : Color.FromRgb(217,217,217));
            chip.Foreground = active ? Brushes.White : Foreground;
        }
    }

    private void Status_Changed(object sender, SelectionChangedEventArgs e)
    {
        if (_resetting || Chips == null) return;
        UpdateChips();
        Search_Click(sender,e);
    }

    private void Chip_Click(object sender, RoutedEventArgs e)
    {
        int index = Chips.Children.IndexOf((Button)sender);
        if (StatusInput.SelectedIndex == index) Search_Click(sender,e);
        else StatusInput.SelectedIndex = index;
    }

    private void Search_Click(object sender, RoutedEventArgs e)
    {
        long? id = null;
        var value = BookingIdInput.Text.Trim().TrimStart('#');
        if (value.StartsWith("BK-", StringComparison.OrdinalIgnoreCase)) value = value[3..];
        if (BookingIdInput.Text.Trim().Length > 0)
        {
            if (!long.TryParse(value, out var parsed) || parsed <= 0)
            {
                ErrorText.Text = "Enter a valid booking ID.";
                return;
            }
            id = parsed;
        }
        ErrorText.Text = "";
        var status = (StatusInput.SelectedItem as ComboBoxItem)?.Tag?.ToString();
        SearchRequested?.Invoke(new BillingFilter(id, status == "ALL" ? null : status,
            DateInput.SelectedDate is DateTime date ? DateOnly.FromDateTime(date) : null));
    }
    private void Clear_Click(object sender, RoutedEventArgs e) { ResetFilters(); Search_Click(sender,e); }
    private void More_Click(object sender, RoutedEventArgs e) => MoreRequested?.Invoke();
}
