from pathlib import Path
import re, xml.etree.ElementTree as ET
r=Path(__file__).resolve().parents[1]
for name in ('SESSION_GROUP_DETAIL','SESSION_DETAIL'):
 x=(r/'Components'/f'{name}.xaml').read_text(); c=(r/'Components'/f'{name}.cs').read_text()
 assert ET.fromstring(x).get('{http://schemas.microsoft.com/winfx/2006/xaml}Class')=='Animal_Spa.Components.'+name
 for h in re.findall(r'Click="(\w+)"',x): assert re.search(r'\b'+h+r'\s*\(',c)
 for a in re.findall(r'/Animal-Spa;component/(Asset/[^"<>]+)',x): assert (r/a).is_file()
s=(r/'Components/SESSION_DETAIL.cs').read_text()
for t in ('staffMode','staffId','WAITING','IN_PROGRESS','COMPLETED','CANCELLED','Start Session','Complete Session','Send Reminder','Edit Room & Time'): assert t in s
s=(r/'Components/SESSION_GROUP_DETAIL.cs').read_text()
for t in ('GetSessions()','BookingId==id','SessionRequested','Complete Booking','Cancel Booking'): assert t in s
s=(r/'Views/Receptionist/ReceptionistDashboard.xaml.cs').read_text()
for t in ('SessionGroupDetail.LoadGroup(id)','SessionDetail.LoadSession(id)','SessionGroupDetail.SessionRequested += ShowSessionDetail','SessionDetail.BackRequested'): assert t in s
print('PASS: session detail components, mode branches and navigation (static only).')
