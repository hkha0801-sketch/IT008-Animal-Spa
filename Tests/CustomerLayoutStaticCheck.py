from pathlib import Path
import xml.etree.ElementTree as ET
root=Path(__file__).resolve().parents[1]
p=root/'Views/Customer/CustomerDashboard.xaml'
s=p.with_suffix('.xaml.cs').read_text(); t=ET.parse(p).getroot()
n='{http://schemas.microsoft.com/winfx/2006/xaml/presentation}'; k='{http://schemas.microsoft.com/winfx/2006/xaml}Name'
a={e.get(k):e for e in t.iter() if e.get(k)}
assert [e.get('Width') for e in a['DashboardLayout'].find(n+'Grid.ColumnDefinitions')]==['*','*']
assert a['CustomerDetail'] in list(a['FixedPanel'].iter()) and 'CustomerDetail.Visibility' not in s
assert len(a['HomeSection'])==0
buttons=a['NavigationTiles'].findall(n+'Button')
assert [b.get('Tag') for b in buttons]==['profile','catalog','home']
for b,asset in zip(buttons,['EDITIPROFILE','CATEGORY','CLEAR']):
    img=b.find('.//'+n+'Image'); assert img.get('Source').endswith('ICON-'+asset+'.BUTTON.jpg')
    assert (root/img.get('Source').split(';component/',1)[1]).is_file()
    assert b.find('.//'+n+'TextBlock').get('Foreground')=='Black'
    assert b.find('.//'+n+'Path') is None
for name in ['FormCustomer','AddPet','Category','Service','ServiceDetail']:
    assert a[name] in list(a['Workspace'].iter())
assert 'CustomerDetail.SetCustomerMode()' in s and 'AddPet.LoadPet(customer.Id, selectedPet, true)' in s
assert 'AddPetRequested +=' not in s and 'ServiceDetail.SetCustomerBrowseMode()' in s
print('PASS: Customer equal columns, fixed profile, three asset buttons, empty workspace and read-only pet routing')
