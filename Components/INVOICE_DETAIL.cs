using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Documents;
using Animal_Spa.Models;
namespace Animal_Spa.Components;
public partial class INVOICE_DETAIL : UserControl
{
    public event Action? BackRequested, PaymentRequested, DiscountRequested;
    private ApiInvoice? _invoice;
    private static readonly Brush Pale = new SolidColorBrush(Color.FromRgb(238,245,250));
    public INVOICE_DETAIL() { InitializeComponent(); }
    public void LoadInvoice(ApiInvoice invoice, bool manager, bool pendingPayment = false)
    {
        _invoice = invoice; var paid = invoice.Status == "PAID";
        InvoiceCode.Text = Subtitle.Text = $"#INV{invoice.Id:000}";
        StatusText.Text = "● " + invoice.Status; StatusText.Foreground = paid ? Brushes.SeaGreen : Brushes.DarkGoldenrod;
        Fields.Children.Clear(); ItemRows.Children.Clear(); PaymentRows.Children.Clear();
        Field(Fields, "Booking ID", $"#{invoice.BookingId}"); Field(Fields, "Customer", invoice.CustomerName); Field(Fields, "Pet", invoice.PetName); Field(Fields, "Invoice Date", invoice.CreatedAt?.ToLocalTime().ToString("dd/MM/yyyy"));
        foreach (var item in invoice.Items)
        {
            var row = new DockPanel(); var amount = new TextBlock { Text = BillingRules.Money(item.Amount ?? item.UnitPrice), FontWeight = FontWeights.Bold, VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(8,0,0,0) }; DockPanel.SetDock(amount,Dock.Right); row.Children.Add(amount);
            var info = new StackPanel(); info.Children.Add(new TextBlock { Text = item.ServiceName ?? item.Description ?? $"Service line #{item.BookingDetailId ?? item.Id}", FontWeight = FontWeights.Bold }); if (!string.IsNullOrWhiteSpace(item.Description) && item.Description != item.ServiceName) info.Children.Add(new TextBlock { Text = item.Description, Foreground = Brushes.SlateGray }); row.Children.Add(info); ItemRows.Children.Add(new Border { Background = Pale, Padding = new Thickness(12), CornerRadius = new CornerRadius(6), Margin = new Thickness(0,0,0,8), Child = row });
        }
        Subtotal.Text = BillingRules.Money(invoice.Subtotal); Discount.Text = "−" + BillingRules.Money(invoice.DiscountAmount); Total.Text = BillingRules.Money(invoice.TotalAmount);
        PaymentSection.Visibility = paid || invoice.Payments.Length > 0 ? Visibility.Visible : Visibility.Collapsed;
        foreach (var p in invoice.Payments) { var grid = new System.Windows.Controls.Primitives.UniformGrid { Columns = 3, Margin = new Thickness(0,8,0,0) }; Field(grid,"Payment Method",p.PaymentMethod); Field(grid,"Payment Status",p.Status); Field(grid,"Paid Amount",BillingRules.Money(p.Amount)); Field(grid,"Paid At",(p.PaidAt ?? invoice.PaidAt)?.ToLocalTime().ToString("dd/MM/yyyy HH:mm")); Field(grid,"Reference",p.TransactionReference); PaymentRows.Children.Add(grid); }
        AmountDue.Text = BillingRules.Money(paid ? 0 : invoice.TotalAmount);
        PaymentButton.Visibility = paid ? Visibility.Collapsed : Visibility.Visible; PaymentButton.Content = pendingPayment ? "Reconcile / Retry Payment" : "Receive Payment";
        DiscountButton.Visibility = manager && !paid && !pendingPayment ? Visibility.Visible : Visibility.Collapsed;
        Hint.Text = paid ? "Payment recorded. Invoice is read-only." : pendingPayment ? "A previous payment attempt needs reconciliation. Do not collect money again." : "Awaiting full payment.";
    }
    private static void Field(Panel panel,string label,string? value) { var s = new StackPanel { Margin = new Thickness(0,0,8,10) }; s.Children.Add(new TextBlock { Text=label, FontWeight=FontWeights.Bold }); s.Children.Add(new Border { Background=Pale, CornerRadius=new CornerRadius(5), Padding=new Thickness(8), Child=new TextBlock { Text=string.IsNullOrWhiteSpace(value)?"—":value } }); panel.Children.Add(s); }
    private void Back_Click(object sender,RoutedEventArgs e)=>BackRequested?.Invoke();
    private void Pay_Click(object sender,RoutedEventArgs e)=>PaymentRequested?.Invoke();
    private void Discount_Click(object sender,RoutedEventArgs e)=>DiscountRequested?.Invoke();
    private void Print_Click(object sender,RoutedEventArgs e)
    {
        if (_invoice is not { } i) return;
        try {
            var doc = new FlowDocument { FontFamily = new FontFamily("Arial"), FontSize=14, PagePadding=new Thickness(36) };
            doc.Blocks.Add(new Paragraph(new Run($"PET SPA — INVOICE #INV{i.Id:000}")) { FontSize=22, FontWeight=FontWeights.Bold });
            void Add(string s)=>doc.Blocks.Add(new Paragraph(new Run(s)));
            Add($"Booking #{i.BookingId} | {i.Status} | {i.CreatedAt?.ToLocalTime():dd/MM/yyyy}"); Add($"Customer: {i.CustomerName ?? "—"} | Pet: {i.PetName ?? "—"}");
            foreach(var item in i.Items) Add($"{item.ServiceName ?? item.Description ?? $"Line #{item.Id}"} — {BillingRules.Money(item.Amount ?? item.UnitPrice)}");
            Add($"Subtotal: {BillingRules.Money(i.Subtotal)} | Discount: {BillingRules.Money(i.DiscountAmount)} | Total: {BillingRules.Money(i.TotalAmount)}");
            foreach(var p in i.Payments) Add($"{p.Status} | {p.PaymentMethod} | {BillingRules.Money(p.Amount)} | {(p.PaidAt ?? i.PaidAt)?.ToLocalTime():dd/MM/yyyy HH:mm} | {p.TransactionReference}");
            Add($"Amount due: {BillingRules.Money(i.Status=="PAID"?0:i.TotalAmount)}");
            var dialog = new PrintDialog(); if(dialog.ShowDialog()==true) { doc.PageWidth=dialog.PrintableAreaWidth; doc.PageHeight=dialog.PrintableAreaHeight; doc.ColumnWidth=Math.Max(1,dialog.PrintableAreaWidth-72); dialog.PrintDocument(((IDocumentPaginatorSource)doc).DocumentPaginator,$"Invoice {i.Id}"); }
        } catch(Exception ex) { MessageBox.Show(ex.Message,"Print Invoice"); }
    }
}
