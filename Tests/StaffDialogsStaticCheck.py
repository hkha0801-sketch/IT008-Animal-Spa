from pathlib import Path
import re, xml.etree.ElementTree as ET
r=Path(__file__).resolve().parents[1]
for n in ('STAFF_PROFILE_CARD','START_SHIFT_DIALOG','END_SHIFT_DIALOG','START_SESSION_DIALOG','COMPLETE_SESSION_DIALOG'):
 x=(r/'Components'/f'{n}.xaml').read_text(); c=(r/'Components'/f'{n}.cs').read_text()
 assert ET.fromstring(x).get('{http://schemas.microsoft.com/winfx/2006/xaml}Class')=='Animal_Spa.Components.'+n
 for h in re.findall(r'Click="(\w+)"',x): assert h+'(' in c
 for a in re.findall(r'/Animal-Spa;component/(Asset/[^"<>]+)',x): assert (r/a).is_file()
 if n.endswith('DIALOG'): assert 'IsEnabled="False"' in x and 'bool canConfirm = false' in c
for n in ('START_SESSION_DIALOG','COMPLETE_SESSION_DIALOG'): assert n in (r/'Components/SESSION_DETAIL.cs').read_text()
assert 'StaffCard.LoadProfile' in (r/'Views/Staff/StaffDashboard.xaml.cs').read_text()
print('PASS: Staff profile and four dialogs (static only).')
