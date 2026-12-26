from pathlib import Path
import re
import xml.etree.ElementTree as ET
r=Path(__file__).resolve().parents[1]
read=lambda path:(r/path).read_text()
for name in ('INVOICE_LIST','INVOICE_QR_DIALOG','INVOICE_DETAIL','PAYMENT_DIALOG','APPLY_DISCOUNT_DIALOG'):
    x=read(f'Components/{name}.xaml'); c=read(f'Components/{name}.cs')
    assert ET.fromstring(x).get('{http://schemas.microsoft.com/winfx/2006/xaml}Class')=='Animal_Spa.Components.'+name
    assert f'partial class {name}' in c
    for handler in re.findall(r'\b(?:Click|TextChanged)="(\w+)"',x): assert re.search(r'\b'+handler+r'\s*\(',c),handler
    for asset in re.findall(r'/Animal-Spa;component/(Asset/[^"<>]+)',x): assert (r/asset).is_file(),asset
api=read('Services/PetSpaApi.Billing.cs'); flow=read('Views/Receptionist/ReceptionistDashboard.BillingApi.cs'); journal=read('Services/PetSpaApi.PaymentJournal.cs'); model=read('Models/BillingModels.cs')
for token in ('api/invoices?', 'api/invoices/{id}', 'HttpMethod.Post, "api/invoices", new { bookingId }', 'api/invoices/{id}/discount', 'api/invoices/{id}/payments', 'attempt.Key', 'RequireBillingRole(true)'): assert token in api, token
assert 'Idempotency-Key' in read('Services/PetSpaApi.cs')
assert 'status="paid"' not in api+flow and 'HttpMethod.Patch' not in api+flow
assert flow.index('_api.SavePaymentAttempt(invoiceId,attempt)') < flow.index('await _api.ReceivePaymentAsync(invoiceId,attempt)')
assert 'attempt.Amount!=amount||attempt.PaymentMethod!=method||attempt.TransactionReference!=reference' in flow
assert 'latest.TotalAmount!=amount' in flow and 'booking.Status!="PAID"' in flow
assert 'invoice.TotalAmount != invoice.Subtotal - invoice.DiscountAmount' in model
assert 'invoice.Payments.Where(p => p.Status == "SUCCESS").Sum(p => p.Amount) != invoice.TotalAmount' in model
assert 'LocalApplicationData' in journal and 'File.Move(temp,path,false)' in journal
assert 'BillingRules.TryAmount' in read('Components/PAYMENT_DIALOG.cs') and 'amount!=_due' in read('Components/PAYMENT_DIALOG.cs')
assert 'amount<=_subtotal' in read('Components/APPLY_DISCOUNT_DIALOG.cs')
assert 'PrintDocument' in read('Components/INVOICE_DETAIL.cs')
print('PASS: Billing XAML, API routes, validation, exact amount, role gate, durable idempotency journal, no client PAID patch, print (static only).')

rows=read('Components/INVOICE_LIST.cs')
assert 'Manager && Invoice.Status == "UNPAID" && !Pending' in rows
assert 'row.CanViewQr' in rows and 'row.CanDiscount' in rows
qr=flow.split('private async Task OpenInvoiceQr')[1].split('private void ShowInvoice')[0]
for check in ('GetInvoiceAsync(summary.Id)', 'invoice.BookingId != summary.BookingId', 'invoice.TotalAmount != summary.TotalAmount', 'FindPaymentAttempt(invoice.Id)', 'ValidateBookingState(invoice)', 'PaymentQr.TryRead'):
    assert qr.index(check) < qr.index('dialog.LoadInvoice')
assert 'ReceivePaymentAsync' not in qr
