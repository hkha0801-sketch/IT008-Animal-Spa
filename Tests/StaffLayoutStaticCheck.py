from pathlib import Path
import xml.etree.ElementTree as ET
root=Path(__file__).resolve().parents[1]
p=root/'Views/Staff/StaffDashboard.xaml'
x=ET.parse(p).getroot(); ns={'w':'http://schemas.microsoft.com/winfx/2006/xaml/presentation'}; key='{http://schemas.microsoft.com/winfx/2006/xaml}Name'
named={n.get(key):n for n in x.iter() if n.get(key)}
assert [n.get('Width') for n in named['DashboardLayout'].find('w:Grid.ColumnDefinitions',ns)]==['*','*']
for n in ('StaffCard','ShiftHours','ShiftStatus','AssignedTaskCards','NavigationTiles','Workspace'): assert n in named
assert named['Workspace'].get('Grid.Column')=='1'
for i,(name,asset) in enumerate(zip(('SessionsNavButton','ScheduleNavButton','StaffProfileNavButton','HomeNavButton'),('MYTASK','MYSHIFT','NOTIFICATIONS','CLEAR'))):
 b=named[name]; assert b.get('Grid.Row')==str(i//2) and b.get('Grid.Column')==str(i%2)
 img=b.find('.//w:Image',ns); filename=f'ICON-{asset}.BUTTON.jpg'; assert img.get('Source').endswith('/'+filename) and (root/'Asset'/filename).exists()
 assert b.find('.//w:TextBlock',ns).get('Foreground')=='Black'
assert not x.findall('.//w:Path',ns)
assert all(named[n].get('Visibility')=='Collapsed' for n in ('SessionsSection','ScheduleSection','StaffProfileSection'))
s=p.with_suffix('.xaml.cs').read_text()
for token in ('StaffCard.LoadProfile','LoadShiftSnapshot','x.StaffId == staff.Id','State(x) is "WAITING" or "IN_PROGRESS"','session.StaffId != _verifiedStaffId.Value','Navigate("sessions"); ShowTask(session.Id)','RefreshSummary();','_fromNotification','Brushes.Black'): assert token in s,token
print('PASS: Staff equal columns, fixed profile and summaries, four asset buttons, guarded task access and blank default workspace (static only).')
