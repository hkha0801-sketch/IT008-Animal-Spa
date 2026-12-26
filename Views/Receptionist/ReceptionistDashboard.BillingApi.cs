using System.Net;
using System.Windows;
using Animal_Spa.Components;
using Animal_Spa.Models;
using Animal_Spa.Services;
namespace Animal_Spa.Views.Receptionist;
public partial class ReceptionistDashboard
{
    private BillingFilter _invoiceFilter = new(null,null,null);
    private string? _invoiceCursor;
    private readonly HashSet<string> _invoiceCursors = new();
    private ApiInvoice? _activeInvoice;
    private Func<Task>? _invoiceBack;
    private bool IsBillingManager => _api?.Session.Role == "manager";
    private void WireRemoteBilling()
    {
        InvoiceList.SearchRequested += filter => RunBilling(() => LoadInvoices(filter));
        InvoiceList.MoreRequested += () => RunBilling(() => LoadInvoices(_invoiceFilter,true));
        InvoiceList.ViewRequested += id => RunBilling(async () => { var invoice = await _api!.GetInvoiceAsync(id); _invoiceBack=()=>LoadInvoices(_invoiceFilter); await ShowCheckedInvoice(invoice); });
        InvoiceDetail.BackRequested += () => RunBilling(_invoiceBack ?? (()=>LoadInvoices(_invoiceFilter)));
        InvoiceDetail.PaymentRequested += () => RunBilling(OpenPaymentDialog);
        InvoiceList.QrRequested += summary => RunBilling(() => OpenInvoiceQr(summary));
        InvoiceList.DiscountRequested += id => RunBilling(async () =>
        {
            if (!IsBillingManager) return;
            _invoiceBack = () => LoadInvoices(_invoiceFilter);
            await OpenDiscountForInvoice(id);
        });
        InvoiceDetail.DiscountRequested += () => RunBilling(OpenDiscountDialog);
    }
    private async void RunBilling(Func<Task> action) => await RemoteBookingRun(action);
    private void OpenRemoteBilling() { InvoiceList.ResetFilters(); RunBilling(()=>LoadInvoices(new BillingFilter(null,null,null))); }
    private void ClearBillingDialog() { BillingDialogHost.Content=null; BillingDialogHost.Visibility=Visibility.Collapsed; InvoiceDetail.IsEnabled=true; InvoiceList.IsEnabled=true; }
    private async Task LoadInvoices(BillingFilter filter,bool append=false)
    {
        ClearBillingDialog(); _activeInvoice=null; _invoiceBack=null;
        InvoiceDetail.Visibility=Visibility.Collapsed; InvoiceList.Visibility=Visibility.Visible; Navigate("billing");
        if(!append) { _invoiceFilter=filter; _invoiceCursor=null; _invoiceCursors.Clear(); InvoiceList.ShowLoading(); }
        if(append && _invoiceCursor==null)return;
        try {
            var page=await _api!.GetInvoicesAsync(filter,append?_invoiceCursor:null);
            if(!string.IsNullOrEmpty(page.NextCursor)&&!_invoiceCursors.Add(page.NextCursor))throw new InvalidOperationException("Repeated invoice cursor.");
            _invoiceCursor=page.NextCursor; InvoiceList.SetPage(page,append,IsBillingManager,id => _api!.FindPaymentAttempt(id) != null);
        } catch(Exception ex){InvoiceList.ShowError(ex.Message,append && _invoiceCursor!=null);}
    }
    private async Task ValidateBookingState(ApiInvoice invoice)
    {
        var booking=await _api!.GetBookingAsync(invoice.BookingId);
        if(booking.Id!=invoice.BookingId || booking.Status!=(invoice.Status=="PAID"?"PAID":"COMPLETED"))
            throw new InvalidOperationException("Invoice and booking states do not match. Reconcile with server.");
    }

    private async Task ShowCheckedInvoice(ApiInvoice invoice)
    {
        await ValidateBookingState(invoice);
        ShowInvoice(invoice);
    }

    private async Task OpenInvoiceQr(ApiInvoiceSummary summary)
    {
        var invoice = await _api!.GetInvoiceAsync(summary.Id);
        if (invoice.BookingId != summary.BookingId || invoice.Status != "UNPAID" ||
            invoice.TotalAmount != summary.TotalAmount || invoice.TotalAmount <= 0 ||
            _api.FindPaymentAttempt(invoice.Id) != null ||
            !PaymentQr.TryRead(invoice.PaymentQrBase64, out var png))
        {
            await LoadInvoices(_invoiceFilter);
            InvoiceList.ShowError("Payment QR unavailable or invoice changed. Check invoice details.", _invoiceCursor != null);
            return;
        }
        await ValidateBookingState(invoice);
        var dialog = new INVOICE_QR_DIALOG();
        dialog.LoadInvoice(invoice, png);
        dialog.BackRequested += ClearBillingDialog;
        InvoiceList.IsEnabled = false;
        BillingDialogHost.Content = dialog;
        BillingDialogHost.Height = 460;
        BillingDialogHost.Visibility = Visibility.Visible;
    }

    private void ShowInvoice(ApiInvoice invoice)
    {
        ClearBillingDialog(); _activeInvoice=invoice;
        InvoiceList.Visibility=Visibility.Collapsed; InvoiceDetail.Visibility=Visibility.Visible;
        if(invoice.Status=="PAID") { try { _api!.ClearPaymentAttempt(invoice.Id); } catch(Exception ex) { MessageBox.Show("Payment verified, but local retry record could not be removed: "+ex.Message,"Billing API"); } }
        InvoiceDetail.LoadInvoice(invoice,IsBillingManager,invoice.Status=="UNPAID" && _api!.FindPaymentAttempt(invoice.Id)!=null); Navigate("billing");
    }
    private async Task OpenInvoiceForBooking(long bookingId)
    {
        var booking=await _api!.GetBookingAsync(bookingId);
        if(booking.Id!=bookingId || booking.Status is not ("COMPLETED" or "PAID"))throw new InvalidOperationException("Only completed or paid bookings can open invoices.");
        ApiInvoice invoice;
        if(booking.Status=="COMPLETED") invoice=await _api.CreateInvoiceAsync(bookingId);
        else {
            var page=await _api.GetInvoicesAsync(new BillingFilter(bookingId,"PAID",null));
            if(page.Items.Length!=1 || !string.IsNullOrEmpty(page.NextCursor)) throw new InvalidOperationException("Expected exactly one paid invoice. Reconcile booking and billing records.");
            invoice=await _api.GetInvoiceAsync(page.Items[0].Id);
            if(invoice.BookingId!=bookingId || invoice.Status!="PAID")throw new InvalidOperationException("Booking and invoice states do not match.");
        }
        _invoiceBack = BookingList.IsVisible ? LoadRemoteBookingList : () => LoadRemoteBookingDetail(bookingId);
        await ShowCheckedInvoice(invoice);
    }
    private async Task OpenPaymentDialog()
    {
        if(_activeInvoice is not { } selected)return;
        var invoice=await _api!.GetInvoiceAsync(selected.Id); await ShowCheckedInvoice(invoice);
        if(invoice.Status!="UNPAID")return;
        var pending=_api.FindPaymentAttempt(invoice.Id);
        if(pending!=null && pending.Amount!=invoice.TotalAmount)throw new InvalidOperationException("Invoice amount changed while a payment is unresolved. Reconcile with manager before retrying.");
        var dialog=new PAYMENT_DIALOG(); dialog.LoadInvoice(invoice,pending);
        dialog.CancelRequested+=ClearBillingDialog;
        dialog.ConfirmRequested+=(amount,method,reference)=>RunBilling(()=>CommitPayment(invoice.Id,amount,method,reference));
        BillingDialogHost.Content=dialog; BillingDialogHost.Height=365; BillingDialogHost.Visibility=Visibility.Visible; InvoiceDetail.IsEnabled=false;
    }
    private async Task CommitPayment(long invoiceId,decimal amount,string method,string? reference)
    {
        // Read before recording; never charge or claim success based on client state.
        var latest=await _api!.GetInvoiceAsync(invoiceId);
        if(latest.Status=="PAID") { await ShowCheckedInvoice(latest); return; }
        if(latest.TotalAmount!=amount) { await ShowCheckedInvoice(latest); throw new InvalidOperationException("Invoice total changed. Review before recording payment."); }
        var bookingBefore=await _api.GetBookingAsync(latest.BookingId);
        if(bookingBefore.Id!=latest.BookingId||bookingBefore.Status!="COMPLETED")throw new InvalidOperationException("Booking is not completed. Reconcile before recording payment.");
        var attempt=_api.FindPaymentAttempt(invoiceId);
        bool isNewAttempt=attempt==null;
        if(attempt!=null && (attempt.Amount!=amount||attempt.PaymentMethod!=method||attempt.TransactionReference!=reference))throw new InvalidOperationException("An unresolved attempt must retain its original amount, method, reference and key.");
        attempt ??= new PaymentAttempt(amount,method,reference,Guid.NewGuid().ToString("N"));
        _api.SavePaymentAttempt(invoiceId,attempt); // persist before HTTP POST, including across application restart
        bool postReturned=false;
        try {
            await _api.ReceivePaymentAsync(invoiceId,attempt); postReturned=true;
            var invoice=await _api.GetInvoiceAsync(invoiceId);
            if(invoice.Status!="PAID")throw new InvalidOperationException("Payment response received but invoice is not PAID. Reconcile before retrying.");
            var booking=await _api.GetBookingAsync(invoice.BookingId);
            if(booking.Id!=invoice.BookingId||booking.Status!="PAID")throw new InvalidOperationException("Booking is not PAID. Reconcile with server.");
            ShowInvoice(invoice);
        } catch(Exception ex) {
            ClearBillingDialog();
            try {
                var check=await _api.GetInvoiceAsync(invoiceId);
                if(check.Status=="PAID") { var booking=await _api.GetBookingAsync(check.BookingId); if(booking.Id==check.BookingId&&booking.Status=="PAID") { ShowInvoice(check); return; } throw new InvalidOperationException("Booking is not PAID."); }
                // A first, definitively rejected write may be corrected. An earlier ambiguous attempt retains its key.
                if(isNewAttempt && !postReturned && ex is ApiFailure failure && (failure.Status is HttpStatusCode.UnprocessableEntity or HttpStatusCode.Forbidden))
                    _api.ClearPaymentAttempt(invoiceId);
                await ShowCheckedInvoice(check);
            } catch { InvoiceDetail.LoadInvoice(latest,IsBillingManager,true); }
            MessageBox.Show("Payment not confirmed. Do not collect money again. Reopen the invoice and reconcile before recording or retrying payment.\n"+ex.Message,"Billing API");
        }
    }
    private async Task OpenDiscountDialog()
    {
        if (_activeInvoice is { } selected) await OpenDiscountForInvoice(selected.Id);
    }
    private async Task OpenDiscountForInvoice(long id)
    {
        if (!IsBillingManager) return;
        var invoice=await _api!.GetInvoiceAsync(id); await ShowCheckedInvoice(invoice);
        if(invoice.Status!="UNPAID"||_api.FindPaymentAttempt(invoice.Id)!=null)return;
        var dialog=new APPLY_DISCOUNT_DIALOG(); dialog.LoadInvoice(invoice); dialog.CancelRequested+=ClearBillingDialog;
        dialog.ConfirmRequested+=amount=>RunBilling(async()=>{ if(_api.FindPaymentAttempt(invoice.Id)!=null)throw new InvalidOperationException("Resolve payment before changing discount."); var updated=await _api.ApplyDiscountAsync(invoice.Id,amount); await ShowCheckedInvoice(updated); });
        BillingDialogHost.Content=dialog; BillingDialogHost.Height=325; BillingDialogHost.Visibility=Visibility.Visible; InvoiceDetail.IsEnabled=false;
    }
}
