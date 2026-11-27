from pathlib import Path
import re,xml.etree.ElementTree as ET
r=Path(__file__).resolve().parents[1]
for name in ('BOOKING_DETAIL','CHECK_IN_DIALOG','CANCEL_BOOKING_DIALOG'):
 x=(r/'Components'/f'{name}.xaml').read_text(); c=(r/'Components'/f'{name}.cs').read_text()
 assert ET.fromstring(x).get('{http://schemas.microsoft.com/winfx/2006/xaml}Class')=='Animal_Spa.Components.'+name
 assert re.search(r'class\s+'+name+r'\b',c)
 for h in re.findall(r'\bClick="(\w+)"',x): assert re.search(r'\b'+h+r'\s*\(',c)
 for a in re.findall(r'/Animal-Spa;component/(Asset/[^"<>]+)',x): assert (r/a).is_file()
d=(r/'Components/BOOKING_DETAIL.cs').read_text()
for s in ('PENDING','CONFIRMED','COMPLETED','PAID','CANCELLED','handedOver','enabled:false'): assert s in d
s=(r/'Views/Receptionist/ReceptionistDashboard.xaml.cs').read_text()
for token in ('BookingList.ViewRequested += ShowBookingDetail','BookingDetail.ActionRequested += HandleBookingAction','store.Confirm(id)','store.Cancel(id)','UpdatePending','PickServiceForEdit','ShowBookingDetail(bookingId)'): assert token in s
assert 'BookingStatuses.Pending' in (r/'Services/BookingWorkflowStore.cs').read_text()
print('PASS: booking detail states, dialogs, assets, event wiring, update routes (static only).')
