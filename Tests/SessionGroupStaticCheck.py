from pathlib import Path
import re, xml.etree.ElementTree as ET
r=Path(__file__).resolve().parents[1]
for name in ('SESSION_GROUP_LIST','CHECK_IN_DIALOG','CANCEL_BOOKING_DIALOG'):
    x=(r/'Components'/f'{name}.xaml').read_text(); c=(r/'Components'/f'{name}.cs').read_text()
    assert ET.fromstring(x).get('{http://schemas.microsoft.com/winfx/2006/xaml}Class')=='Animal_Spa.Components.'+name
    for handler in re.findall(r'\b(?:Click|TextChanged)="(\w+)"',x): assert re.search(r'\b'+handler+r'\s*\(',c)
    for a in re.findall(r'/Animal-Spa;component/(Asset/[^"<>]+)',x): assert (r/a).is_file()
    if name!='SESSION_GROUP_LIST':
        assert 'BookingLabel' in x and 'CustomerPet' in x and 'ReceptionistBooking booking' in c
s=(r/'Components/SESSION_GROUP_LIST.cs').read_text()
for token in ('GetSessions().GroupBy','GetBookings()','FromSeconds(15)','_timer.Stop()','Take(_limit)','ViewRequested?.Invoke','"ASSIGNED"','"CANCELLED"'): assert token in s
s=(r/'Views/Receptionist/ReceptionistDashboard.xaml.cs').read_text()
for token in ('SessionGroups.ViewRequested += ShowSessionGroupPreview','case "sessiongroups"','dialog.LoadBooking(b)','if(action=="group")','SessionGroupsSection.Visibility = Visibility.Collapsed'): assert token in s
print('PASS: session group list, dialog data binding, navigation and refresh wiring (static only).')
