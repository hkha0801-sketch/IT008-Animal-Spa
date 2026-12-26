using System.Text.Json.Serialization;
using System.Globalization;
namespace Animal_Spa.Models;

// Proposed BILL-01–04 wire DTOs; keep these isolated until server contract is confirmed.
public sealed record ApiInvoiceSummary(long Id, long BookingId, [property: JsonRequired] decimal TotalAmount, string Status, DateTimeOffset? CreatedAt, string? PaymentQrBase64 = null)
{
    public bool CanViewPaymentQr(bool pending) => Status == "UNPAID" && !pending && TotalAmount > 0
        && PaymentQr.TryRead(PaymentQrBase64, out _);
}

public static class PaymentQr
{
    public static bool TryRead(string? data, out byte[] png)
    {
        png = Array.Empty<byte>();
        if (string.IsNullOrWhiteSpace(data) || data.Length > 2_000_000) return false;
        const string prefix = "data:image/png;base64,";
        if (data.StartsWith(prefix, StringComparison.OrdinalIgnoreCase)) data = data[prefix.Length..];
        try { png = Convert.FromBase64String(data); }
        catch (FormatException) { return false; }
        if (png.Length < 45 || !png.AsSpan(0,8).SequenceEqual(new byte[]{137,80,78,71,13,10,26,10})
            || !png.AsSpan(12,4).SequenceEqual("IHDR"u8) || !png.AsSpan(png.Length-8,4).SequenceEqual("IEND"u8)) return false;
        var width = System.Buffers.Binary.BinaryPrimitives.ReadUInt32BigEndian(png.AsSpan(16));
        var height = System.Buffers.Binary.BinaryPrimitives.ReadUInt32BigEndian(png.AsSpan(20));
        return width is > 0 and <= 2048 && height is > 0 and <= 2048;
    }
}
public sealed record ApiInvoiceCreated(long Id, long? BookingId);
public sealed record ApiInvoicePage(ApiInvoiceSummary[] Items, string? NextCursor);
public sealed record ApiInvoiceItem(long Id, long? BookingDetailId, string? ServiceName, string? Description, [property: JsonRequired] decimal UnitPrice, decimal? Amount);
public sealed record ApiPayment(long Id, [property: JsonRequired] decimal Amount, string PaymentMethod, string Status, string? TransactionReference, DateTimeOffset? PaidAt);
public sealed record ApiInvoice(long Id, long BookingId, string Status, [property: JsonRequired] decimal Subtotal, [property: JsonRequired] decimal DiscountAmount, [property: JsonRequired] decimal TotalAmount, DateTimeOffset? CreatedAt, DateTimeOffset? PaidAt, string? CustomerName, string? PetName, [property: JsonRequired] ApiInvoiceItem[] Items, [property: JsonRequired] ApiPayment[] Payments, string? PaymentQrBase64 = null);
public sealed record BillingFilter(long? BookingId, string? Status, DateOnly? Date);
public sealed record PaymentAttempt(decimal Amount, string PaymentMethod, string? TransactionReference, string Key);
public static class BillingRules
{
    public static string Money(decimal value) => value.ToString("N0", CultureInfo.GetCultureInfo("vi-VN")) + "đ";
    public static bool TryAmount(string value, out decimal amount) => decimal.TryParse(value.Trim(), NumberStyles.None, CultureInfo.InvariantCulture, out amount) && amount >= 0;
    public static void ValidateInvoice(ApiInvoice invoice)
    {
        if (invoice.Id <= 0 || invoice.BookingId <= 0 || invoice.Status is not ("UNPAID" or "PAID") || invoice.Items == null || invoice.Items.Length == 0 || invoice.Payments == null || invoice.Subtotal < 0 || invoice.DiscountAmount < 0 || invoice.DiscountAmount > invoice.Subtotal || invoice.TotalAmount != invoice.Subtotal - invoice.DiscountAmount || invoice.Items.Any(x => x.UnitPrice < 0 || (x.Amount ?? x.UnitPrice) < 0) || invoice.Items.Sum(x => x.Amount ?? x.UnitPrice) != invoice.Subtotal)
            throw new InvalidOperationException("Unexpected invoice response. Check Billing API contract before taking payment.");
        if (invoice.Status == "PAID" && (!invoice.Payments.Any(p => p.Status == "SUCCESS") || invoice.Payments.Where(p => p.Status == "SUCCESS").Sum(p => p.Amount) != invoice.TotalAmount))
            throw new InvalidOperationException("Paid invoice does not contain matching payment evidence. Reconcile with server.");
        if (invoice.Status == "UNPAID" && invoice.Payments.Any(p => p.Status == "SUCCESS"))
            throw new InvalidOperationException("Unpaid invoice contains a successful payment. Reconcile before charging.");
    }
}
