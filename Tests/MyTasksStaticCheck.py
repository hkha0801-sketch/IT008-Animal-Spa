from pathlib import Path
import re, xml.etree.ElementTree as ET
r=Path(__file__).resolve().parents[1]
x=(r/'Components/MY_TASKS.xaml').read_text(); c=(r/'Components/MY_TASKS.cs').read_text()
assert ET.fromstring(x).get('{http://schemas.microsoft.com/winfx/2006/xaml}Class')=='Animal_Spa.Components.MY_TASKS'
for h in re.findall(r'(?:Click|TextChanged)="(\w+)"',x): assert re.search(r'\b'+h+r'\s*\(',c)
for asset in re.findall(r'/Animal-Spa;component/(Asset/[^"<>]+)',x): assert (r/asset).is_file()
for token in ('ALL','WAITING','IN_PROGRESS','COMPLETED','CANCELLED'): assert f'Tag="{token}"' in x
for token in ('_staffId.HasValue','x.StaffId==_staffId.Value','State(x)!="CANCELLED"','s.StaffId==_staffId.Value','SessionRequested?.Invoke(id)','GetSessions()'): assert token in c
s=(r/'Views/Staff/StaffDashboard.xaml.cs').read_text()
for token in ('this(null)','MyTasks.LoadStaff(_verifiedStaffId)','TaskDetail.LoadSession(id, _verifiedStaffId.Value)','TaskDetail.BackRequested += ShowTasks'): assert token in s
print('PASS: MY_TASKS static structure, identity guard and navigation references (not runtime).')
