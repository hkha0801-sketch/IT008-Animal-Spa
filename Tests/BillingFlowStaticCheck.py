from pathlib import Path
r=Path(__file__).resolve().parents[1]
read=lambda p:(r/p).read_text()
x=read('Views/Receptionist/ReceptionistDashboard.xaml'); d=read('Views/Receptionist/ReceptionistDashboard.xaml.cs'); b=read('Views/Receptionist/ReceptionistDashboard.BookingApi.cs'); s=read('Views/Receptionist/ReceptionistDashboard.SessionApi.cs'); f=read('Views/Receptionist/ReceptionistDashboard.BillingApi.cs')
for token in ('x:Name="InvoiceList"','x:Name="InvoiceDetail"','x:Name="BillingDialogHost"'): assert token in x
assert 'WireRemoteBilling();' in d and 'OpenRemoteBilling();' in d
assert 'if(action=="invoice"){await OpenInvoiceForBooking(id);return;}' in b
assert s.index('await _api.CompleteBookingAsync(id)') < s.index('await OpenInvoiceForBooking(id)')
assert 'Use Create / View Invoice on Booking Detail to retry safely' in s
assert 'group.CanCreateInvoice' in read('Components/SESSION_GROUP_DETAIL.cs')
assert 'booking.Status=="COMPLETED"' in f and 'CreateInvoiceAsync(bookingId)' in f
assert 'new BillingFilter(bookingId,"PAID",null)' in f
assert 'ShowCheckedInvoice' in f and '_invoiceBack = BookingList.IsVisible ? LoadRemoteBookingList : () => LoadRemoteBookingDetail(bookingId)' in f
assert '"receptionist" or "manager"' in read('MainWindow.xaml.cs')
assert 'manager && !paid && !pendingPayment' in read('Components/INVOICE_DETAIL.cs')
assert 'BookingWorkflowStore' not in f
print('PASS: three Billing entry points, completion-before-invoice, retry, navigation, role-aware discount, online isolation (static only).')
