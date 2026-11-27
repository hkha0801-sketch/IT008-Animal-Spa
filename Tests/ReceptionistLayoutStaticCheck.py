from pathlib import Path
import xml.etree.ElementTree as ET
root=Path(__file__).resolve().parents[1]
x=root/'Views/Receptionist/ReceptionistDashboard.xaml'
s=x.with_suffix('.xaml.cs').read_text()
t=ET.parse(x).getroot(); ns='{http://schemas.microsoft.com/winfx/2006/xaml/presentation}'; name='{http://schemas.microsoft.com/winfx/2006/xaml}Name'
named={e.get(name):e for e in t.iter() if e.get(name)}
assert [e.get('Width') for e in named['DashboardLayout'].find(ns+'Grid.ColumnDefinitions')]==['*','*']
assert named['FixedPanel'].get('Grid.Column')=='0' and named['Workspace'].get('Grid.Column')=='1'
assert named['CustomerList'] in list(named['FixedPanel'].iter())
assert 'CustomerList.Visibility' not in s
assert [e.get('Tag') for e in named['NavigationTiles'].findall(ns+'Button')]==['customers','bookings','resources','services','sessiongroups','bookinglist','billing','home']
assert len(named['HomeSection'])==0
for n in ['CustomerDirectory','CustomerDetail','AddCustomer','AddPet','SelectCustomer','SelectPet','SelectOption','Booking','BookingList','BookingDetail','Availability','SessionGroups']:
    assert named[n] in list(named['Workspace'].iter()),n
assert 'case "home": _bookingMode = false; Navigate("home");' in s
assert 'SelectCustomer.CustomerSelected += OnCustomerSelected' in s and 'SelectPet.ConfirmRequested += OnPetSelected' in s and 'SelectOption.ServiceChosen += AddServiceToBooking' in s
print('PASS: equal columns, fixed list, eight tiles, empty workspace and inline booking selectors (static only).')
