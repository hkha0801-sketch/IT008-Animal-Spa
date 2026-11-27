from pathlib import Path
import xml.etree.ElementTree as ET
root=Path(__file__).resolve().parents[1]
p=root/'Views/Receptionist/ReceptionistDashboard.xaml'
t=ET.parse(p).getroot(); ns='{http://schemas.microsoft.com/winfx/2006/xaml/presentation}'; name='{http://schemas.microsoft.com/winfx/2006/xaml}Name'
named={e.get(name):e for e in t.iter() if e.get(name)}
section=named['ResourcesSection']
assert section.tag==ns+'Grid' and 'Workspace' in section.get('MinHeight','')
assert [e.get(name) for e in section]==['Availability','RoomDetail','StaffDetail']
assert all(named[n].get('Visibility')=='Collapsed' for n in ['RoomDetail','StaffDetail'])
s=p.with_suffix('.xaml.cs').read_text()
for token in ['case "resources": OpenAvailability();','Availability.DetailRequested += ShowResourceDetail','RoomDetail.BackRequested += BackToAvailability','StaffDetail.BackRequested += BackToAvailability','if (item.IsStaff) StaffDetail.LoadResource(item)','else RoomDetail.LoadResource(item)','RoomDetail.Visibility = item.IsStaff ? Visibility.Collapsed : Visibility.Visible','StaffDetail.Visibility = item.IsStaff ? Visibility.Visible : Visibility.Collapsed','RoomStaff.PrepareBooking(bookingId)']:
 assert token in s,token
back=s.split('private void BackToAvailability()')[1].split('private void ShowRoomStaff')[0]
assert 'Refresh(' not in back and 'Navigate("resources")' in back
assert 'CustomerList.Visibility' not in s
print('PASS: room/staff workspace, mutually exclusive details, preserved filters on Back, independent assignment (static).')
