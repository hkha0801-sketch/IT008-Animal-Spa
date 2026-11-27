from pathlib import Path
import re, xml.etree.ElementTree as ET
r=Path(__file__).resolve().parents[1]
for n in ('CANCEL_SESSION_DIALOG','REMOVE_ASSIGNMENT_DIALOG','SEND_REMINDER_DIALOG','COMPLETE_BOOKING_DIALOG'):
 x=(r/'Components'/f'{n}.xaml').read_text(); c=(r/'Components'/f'{n}.cs').read_text()
 assert ET.fromstring(x).get('{http://schemas.microsoft.com/winfx/2006/xaml}Class')=='Animal_Spa.Components.'+n
 assert 'IsEnabled="False"' in x and 'bool canConfirm = false' in c
 for h in re.findall(r'Click="(\w+)"',x): assert h+'(' in c
 for a in re.findall(r'/Animal-Spa;component/(Asset/[^"<>]+)',x): assert (r/a).is_file()
 assert n in (r/'Components'/('SESSION_GROUP_DETAIL.cs' if n.startswith('COMPLETE') else 'SESSION_DETAIL.cs')).read_text()
print('PASS: four dialog definitions, event handlers and preview links (static only).')
