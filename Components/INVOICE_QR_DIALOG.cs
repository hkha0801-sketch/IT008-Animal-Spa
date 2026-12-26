using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media.Imaging;
using Animal_Spa.Models;

namespace Animal_Spa.Components;

public partial class INVOICE_QR_DIALOG : UserControl
{
    public event Action? BackRequested;
    public INVOICE_QR_DIALOG() => InitializeComponent();

    public void LoadInvoice(ApiInvoice invoice, byte[] png)
    {
        using var stream = new MemoryStream(png, writable: false);
        var decoder = new PngBitmapDecoder(stream, BitmapCreateOptions.PreservePixelFormat, BitmapCacheOption.OnLoad);
        Code.Source = decoder.Frames[0];
        Reference.Text = $"Invoice #INV{invoice.Id:000}   •   Booking #{invoice.BookingId}";
        Amount.Text = BillingRules.Money(invoice.TotalAmount);
    }

    private void Back_Click(object sender, RoutedEventArgs e) => BackRequested?.Invoke();
}
