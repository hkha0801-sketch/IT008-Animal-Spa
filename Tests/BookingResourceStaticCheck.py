from pathlib import Path
import re, xml.etree.ElementTree as ET
root=Path(__file__).resolve().parents[1]
for name in ('BOOKING_RESULT','BOOKING_LIST','ROOM_STAFF','ROOM_DETAIL','STAFF_DETAIL','CHOOSE_ROOM_STAFF'):
 x=root/'Components'/f'{name}.xaml'; c=root/'Components'/f'{name}.cs'; text=x.read_text(); source=c.read_text(); tree=ET.parse(x)
 assert tree.getroot().get('{http://schemas.microsoft.com/winfx/2006/xaml}Class')==f'Animal_Spa.Components.{name}'
 assert re.search(r'class\s+'+name+r'\b',source)
 for h in re.findall(r'\b(?:Click|TextChanged|SelectedDateChanged|SelectionChanged)="(\w+)"',text): assert re.search(r'\b'+h+r'\s*\(',source),h
 for asset in re.findall(r'/Animal-Spa;component/(Asset/[^"<>]+)',text): assert (root/asset).exists(),asset
 assert 'InitializeComponent()' in source
s=(root/'Views/Receptionist/ReceptionistDashboard.xaml.cs').read_text()
for token in ('result.LoadBooking(created)','BookingList.ViewRequested','Availability.DetailRequested','RoomDetail.BackRequested','StaffDetail.BackRequested','RoomStaff.PrepareBooking(bookingId)'): assert token in s
assert 'Shift unknown' in (root/'Components/ROOM_STAFF.cs').read_text()
print('PASS: 5 new components, preserved assignment control, class names, handlers, assets and navigation (static only).')
