using System.Globalization;
using System.Net.Http;
using Animal_Spa.Models;
namespace Animal_Spa.Services;
public sealed partial class PetSpaApi
{
    private void RequireBillingRole(bool managerOnly = false)
    {
        if (managerOnly ? Session.Role != "manager" : Session.Role is not ("receptionist" or "manager"))
            throw new InvalidOperationException("Permission denied.");
    }
    public async Task<ApiInvoicePage> GetInvoicesAsync(BillingFilter filter, string? cursor = null)
    {
        RequireBillingRole();
        var query = new List<string> { "pageSize=20" };
        if (filter.BookingId is long id) query.Add($"bookingId={id}");
        if (!string.IsNullOrEmpty(filter.Status)) query.Add("status=" + Uri.EscapeDataString(filter.Status));
        if (filter.Date is DateOnly date) query.Add("date=" + date.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture));
        if (!string.IsNullOrEmpty(cursor)) query.Add("cursor=" + Uri.EscapeDataString(cursor));
        var page = await GetAsync<ApiInvoicePage>("api/invoices?" + string.Join("&", query));
        if (page.Items == null || page.Items.Any(i => i.Id <= 0 || i.BookingId <= 0 || i.TotalAmount < 0 || i.Status is not ("UNPAID" or "PAID") || (filter.BookingId.HasValue && i.BookingId != filter.BookingId.Value) || (filter.Status != null && i.Status != filter.Status)))
            throw new InvalidOperationException("Unexpected invoice list response.");
        return page;
    }
    public async Task<ApiInvoice> GetInvoiceAsync(long id)
    {
        RequireBillingRole();
        var invoice = await GetAsync<ApiInvoice>($"api/invoices/{id}");
        BillingRules.ValidateInvoice(invoice);
        if (invoice.Id != id) throw new InvalidOperationException("Unexpected invoice ID.");
        return invoice;
    }
    public async Task<ApiInvoice> CreateInvoiceAsync(long bookingId)
    {
        RequireBillingRole();
        var created = await WriteAsync<ApiInvoiceCreated>(HttpMethod.Post, "api/invoices", new { bookingId });
        if (created.Id <= 0 || (created.BookingId.HasValue && created.BookingId.Value != bookingId)) throw new InvalidOperationException("Unexpected invoice creation response.");
        var invoice = await GetInvoiceAsync(created.Id);
        if (invoice.BookingId != bookingId) throw new InvalidOperationException("Unexpected invoice booking ID.");
        return invoice;
    }
    public async Task<ApiInvoice> ApplyDiscountAsync(long id, decimal discountAmount)
    {
        RequireBillingRole(true);
        var current = await GetInvoiceAsync(id);
        if (current.Status != "UNPAID" || discountAmount < 0 || discountAmount > current.Subtotal) throw new InvalidOperationException("Invalid discount or invoice no longer unpaid.");
        // BILL-02 may return only totals. Reload full detail after the write.
        using var response = await SendAsync(HttpMethod.Put, $"api/invoices/{id}/discount", new { discountAmount });
        await Ensure(response);
        return await GetInvoiceAsync(id);
    }
    public async Task ReceivePaymentAsync(long id, PaymentAttempt attempt)
    {
        RequireBillingRole();
        if (attempt.Amount < 0 || attempt.PaymentMethod is not ("CASH" or "BANK_TRANSFER") || string.IsNullOrWhiteSpace(attempt.Key)) throw new InvalidOperationException("Invalid payment request.");
        // Retry must use the identical payload and Idempotency-Key. Server owns the Booking PAID transition.
        using var response = await SendAsync(HttpMethod.Post, $"api/invoices/{id}/payments", new { amount = attempt.Amount, paymentMethod = attempt.PaymentMethod, transactionReference = attempt.TransactionReference }, attempt.Key);
        await Ensure(response);
    }
}
