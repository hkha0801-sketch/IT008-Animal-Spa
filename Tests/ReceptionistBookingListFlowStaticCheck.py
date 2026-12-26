from pathlib import Path
import xml.etree.ElementTree as ET
r=Path(__file__).resolve().parents[1]
s=(r/'Views/Receptionist/ReceptionistDashboard.xaml.cs').read_text()
for token in ('BookingEditHost.Content=_editForm','_editForm.LoadForEdit(b)','_editForm.EditOptionRequested+=','UpdatePending(b.Id,time','ShowBookingDialog(dialog,id,()=>store.Confirm(id)','ShowBookingDialog(dialog,id,()=>store.Cancel(id)','SelectOption.LoadService(line.ServiceName','_editForm.BookingItems[index]=item','RoomStaff.PrepareBooking(bookingId)','BookingList.Refresh()'):
    assert token in s,token
store=(r/'Services/BookingWorkflowStore.cs').read_text()
seed=store.split('private static WorkflowData MakeDemoData()')[1]
assert 'Bookings = new()' in seed and 'Sessions = new()' in seed and 'Sample(' not in seed
assert 'File.Copy(_path' in store
assert 'No bookings yet.' in (r/'Components/BOOKING_LIST.cs').read_text()
assert 'existing.PriceText' in (r/'Components/SELECT_SERVICE_OPTION.cs').read_text()
for p in r.rglob('*.xaml'): ET.parse(p)
print('PASS: empty store, edit form, option replacement, inline confirmation and assignment wiring (static only)')

buttons={b.get('Tag'): b for b in ET.parse(r/'Components/BOOKING_LIST.xaml').findall('.//{*}Button') if b.get('Tag')}
assert set(buttons)=={'assign','invoice','detail','cancel'}
for action, rule in [('assign','CanAssign'),('invoice','CanBill'),('cancel','CanCancel')]:
    assert buttons[action].get('IsEnabled')=='{Binding '+rule+'}'
assert buttons['detail'].get('IsEnabled') is None
assert all(b.get('Click')=='Action_Click' for b in buttons.values())
remote=(r/'Views/Receptionist/ReceptionistDashboard.BookingApi.cs').read_text()
assert 'BookingList.ActionRequested += RemoteBookingAction' in remote
assert 'b.SessionsCreatedAt.HasValue' in remote and 'BookingList.LoadRemote(rows, handedOver)' in remote
assert 'BookingList.ActionRequested += HandleBookingAction' in s
