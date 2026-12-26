"""Static dashboard checks that run without the Windows-only WPF SDK.
Run: python Tests/DashboardStaticCheck.py
Does not replace `dotnet build` / actual UI tests on Windows.
"""
from pathlib import Path
import re
import xml.etree.ElementTree as ET

ROOT = Path(__file__).resolve().parents[1]
XAML_NS = '{http://schemas.microsoft.com/winfx/2006/xaml}'

def check_view(role, expected_sections, expected_buttons):
    xaml = ROOT / 'Views' / role / f'{role}Dashboard.xaml'
    cs = xaml.with_suffix('.xaml.cs')
    tree = ET.parse(xaml)
    source = cs.read_text(encoding='utf-8')
    elements = list(tree.iter())
    named = {node.attrib[XAML_NS + 'Name']: node for node in elements if XAML_NS + 'Name' in node.attrib}
    assert all(section in named for section in expected_sections), f'{role}: missing sections'
    assert all(button in named for button in expected_buttons), f'{role}: missing nav buttons'
    assert sum(named[section].get('Visibility', 'Visible') == 'Visible' for section in expected_sections) == 1
    handlers = set(re.findall(r'\b(?:Click|Loaded|SelectionChanged)="([A-Za-z_]\w*)"', xaml.read_text(encoding='utf-8')))
    assert all(re.search(r'\b' + h + r'\s*\(', source) for h in handlers), f'{role}: missing click handler'
    assert 'Logout_Click' in handlers or (role == 'Staff' and 'StaffCard.LogoutRequested += ' in source and 'Logout_Click(' in source)
    return xaml.read_text(encoding='utf-8')

r = check_view('Receptionist',
               ['HomeSection', 'CustomersSection','ServicesSection','BookingsSection','ResourcesSection','SessionGroupsSection','BillingSection'],
               ['ClearNavButton','CustomersNavButton','ServicesNavButton','BookingsNavButton','ResourcesNavButton','SessionGroupsNavButton','BookingListNavButton','BillingNavButton'])
c = check_view('Customer',
               ['HomeSection','ProfileSection','CatalogSection'],
               ['HomeNavButton','ProfileNavButton','CatalogNavButton'])
s = check_view('Staff',
               ['HomeSection','SessionsSection','ScheduleSection','StaffProfileSection'],
               ['HomeNavButton','SessionsNavButton','ScheduleNavButton','StaffProfileNavButton'])

assert '<components:BOOKING' in r and '<components:ROOM_STAFF' in r
assert '<components:BOOKING' not in c and '<components:ROOM_STAFF' not in c
assert '<components:BOOKING' not in s and '<components:ROOM_STAFF' not in s
assert '<components:CUSTOMER_DETAIL' in c and '<components:CATEGORY' in c
assert '<components:MY_TASKS' in s and 'TaskDetailHost' in s and 'new SESSION_DETAIL()' in (ROOT/'Views/Staff/StaffDashboard.xaml.cs').read_text()
assert 'ChooseButton' not in (ROOT/'Components/SERVICE_DETAIL.xaml').read_text(encoding='utf-8')
assert 'result.LoadBooking(created)' in (ROOT/'Views/Receptionist/ReceptionistDashboard.xaml.cs').read_text(encoding='utf-8')
assert 'Booking.SaveRequested += CreateBookingFromCart;' in (ROOT/'Views/Receptionist/ReceptionistDashboard.xaml.cs').read_text(encoding='utf-8')
assert 'RoomStaff.Confirmed += FinishSession;' in (ROOT/'Views/Receptionist/ReceptionistDashboard.xaml.cs').read_text(encoding='utf-8')

admin=ET.parse(ROOT/'Views/Admin/AdminDashboard.xaml')
admin_code=(ROOT/'Views/Admin/AdminDashboard.xaml.cs').read_text()
login=(ROOT/'Views/LoginViews.xaml.cs').read_text()
main=(ROOT/'MainWindow.xaml.cs').read_text()
assert [e.get('Tag') for e in admin.iter() if e.get('Tag')] == ['OVERVIEW','ACCOUNTS','CUSTOMERS','ROLES']
assert 'main.SignOut()' in admin_code and 'PetSpaApi' not in admin_code
assert 'if (_api != null) await _api.LogoutAsync()' in main
demo=login.split('if (username.Equals("admin", StringComparison.OrdinalIgnoreCase))')[1].split('api = new PetSpaApi();')[0]
assert '_selectedRole != "Receptionist" || password != "123456"' in demo
assert demo.index('return;') < demo.index('new Views.Admin.AdminDashboard()') < demo.index('demo.Show();') < demo.rindex('return;')
assert 'api.LoginAsync' not in demo
files=list(ROOT.rglob('*.xaml'))
for path in files:
    ET.parse(path)
print(f'PASS: 4 dashboards, role boundaries, existing booking flow, {len(files)} XAML files well-formed.')
print('NOTE: compile and runtime UI must be tested on Windows with .NET 8.')
