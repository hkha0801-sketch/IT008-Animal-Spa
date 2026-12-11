using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using Animal_Spa.Models;
namespace Animal_Spa.Components;
public partial class INVOICE_LIST : UserControl
{
    public event Action<BillingFilter>? SearchRequested;
    public event Action? MoreRequested;
    public event Action<long>? ViewRequested;
    private readonly HashSet<long> _ids = new();
    public INVOICE_LIST() { InitializeComponent(); }
    public void ResetFilters() { BookingIdInput.Clear(); DateInput.SelectedDate = null; StatusInput.SelectedIndex = 0; }
    public void ShowLoading() { ErrorText.Text = ""; Rows.Children.Clear(); _ids.Clear(); Count.Text = "Loading invoices..."; More.IsEnabled = false; }
    public void ShowError(string message, bool canRetryMore = false) { ErrorText.Text = message; Count.Text = $"Showing {_ids.Count} invoices"; More.IsEnabled = canRetryMore; }
    public void SetPage(ApiInvoicePage page, bool append)
    {
        ErrorText.Text = "";
        if (!append) { Rows.Children.Clear(); _ids.Clear(); }
        foreach (var invoice in page.Items)
        {
            if (!_ids.Add(invoice.Id)) continue;
            var row = new DockPanel();
            var view = new Button { Content = "View Detail", VerticalAlignment = VerticalAlignment.Center }; view.Click += (_, _) => ViewRequested?.Invoke(invoice.Id); DockPanel.SetDock(view, Dock.Right); row.Children.Add(view);
            var total = new TextBlock { Text = BillingRules.Money(invoice.TotalAmount), FontWeight = FontWeights.Bold, Margin = new Thickness(8), VerticalAlignment = VerticalAlignment.Center }; DockPanel.SetDock(total, Dock.Right); row.Children.Add(total);
            var status = new TextBlock { Text = "● " + invoice.Status, Foreground = invoice.Status == "PAID" ? Brushes.SeaGreen : Brushes.DarkGoldenrod, Margin = new Thickness(8), VerticalAlignment = VerticalAlignment.Center }; DockPanel.SetDock(status, Dock.Right); row.Children.Add(status);
            var icon = new Image { Width = 42, Height = 48, Margin = new Thickness(0,0,8,0), Source = new System.Windows.Media.Imaging.BitmapImage(new Uri("/Animal-Spa;component/Asset/animal/DOG.png", UriKind.Relative)) }; DockPanel.SetDock(icon,Dock.Left); row.Children.Add(icon);
            row.Children.Add(new StackPanel { Children = { new TextBlock { Text = $"#INV{invoice.Id:000}", FontWeight = FontWeights.Bold, FontSize = 16 }, new TextBlock { Text = $"Booking #{invoice.BookingId}  ·  {invoice.CreatedAt?.ToLocalTime():dd/MM/yyyy}", Foreground = Brushes.SlateGray, TextWrapping = TextWrapping.Wrap } } });
            Rows.Children.Add(new Border { Background = Brushes.White, CornerRadius = new CornerRadius(8), Padding = new Thickness(10), Margin = new Thickness(0,0,0,12), Child = row });
        }
        if (_ids.Count == 0 && Rows.Children.Count == 0) Rows.Children.Add(new TextBlock { Text = "No invoices match your filters.", HorizontalAlignment = HorizontalAlignment.Center, Margin = new Thickness(20), Foreground = Brushes.SlateGray });
        Count.Text = $"Showing {_ids.Count} invoices"; More.IsEnabled = !string.IsNullOrEmpty(page.NextCursor);
    }
    private void Search_Click(object sender, RoutedEventArgs e)
    {
        long? id = null; var value = BookingIdInput.Text.Trim();
        if (value.Length > 0) { if (!long.TryParse(value, out var parsed) || parsed <= 0) { ErrorText.Text = "Enter a valid numeric booking ID."; return; } id = parsed; }
        ErrorText.Text = ""; var status = (StatusInput.SelectedItem as ComboBoxItem)?.Content?.ToString();
        SearchRequested?.Invoke(new BillingFilter(id, status == "ALL" ? null : status, DateInput.SelectedDate is DateTime date ? DateOnly.FromDateTime(date) : null));
    }
    private void Clear_Click(object sender, RoutedEventArgs e) { ResetFilters(); Search_Click(sender,e); }
    private void More_Click(object sender, RoutedEventArgs e) => MoreRequested?.Invoke();
}
