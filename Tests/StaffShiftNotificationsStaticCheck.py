from pathlib import Path
import re, xml.etree.ElementTree as ET
r=Path(__file__).resolve().parents[1]
for name in ('MY_SHIFT','NOTIFICATIONS'):
 x=(r/'Components'/f'{name}.xaml').read_text(); c=(r/'Components'/f'{name}.cs').read_text()
 assert ET.fromstring(x).get('{http://schemas.microsoft.com/winfx/2006/xaml}Class')=='Animal_Spa.Components.'+name
 for h in re.findall(r'Click="(\w+)"',x): assert h+'(' in c
 for a in re.findall(r'/Animal-Spa;component/(Asset/[^"<>]+)',x): assert (r/a).is_file()
 if name=='MY_SHIFT':
  for token in ('SCHEDULED','WORKING','COMPLETED','START_SHIFT_DIALOG','END_SHIFT_DIALOG','shift?.StaffId==verifiedStaffId.Value','UNAVAILABLE'): assert token in c
 else:
  for token in ('ALL','READ','UNREAD'): assert f'Tag="{token}"' in x
  for token in ('x.StaffId==verifiedStaffId.Value','CanOpen(n.SessionId)','Notifications unavailable','No notifications yet'): assert token in c
s=(r/'Views/Staff/StaffDashboard.xaml.cs').read_text()
for token in ('MyShift.LoadStaff(_verifiedStaffId)','Notifications.LoadStaff(_verifiedStaffId)','Notifications.SessionRequested','_fromNotification','MyShift.BackRequested','Notifications.BackRequested'): assert token in s
print('PASS: MY_SHIFT and NOTIFICATIONS structure, identity checks, dialog and navigation references (static only).')
