from pathlib import Path
import xml.etree.ElementTree as ET
r=Path(__file__).resolve().parents[1]
p=r/'Views/Receptionist/ReceptionistDashboard.xaml'
ns='{http://schemas.microsoft.com/winfx/2006/xaml}Name'
named={e.get(ns):e for e in ET.parse(p).getroot().iter() if e.get(ns)}
assert named['CustomerDetail'].get('Grid.Row')=='0'
assert all(named[n].get('Grid.Row')=='1' for n in ['AddCustomer','AddPet'])
assert named['DeactivateHost'].get('Grid.RowSpan')=='2'
assert named['DeactivateHost'].get('VerticalAlignment')=='Center'
s=p.with_suffix('.xaml.cs').read_text()
for t in ['AddCustomer.SaveRequested += ConfirmCustomerSave','AddPet.SaveRequested += ConfirmPetSave','AddCustomer.DeactivateRequested += ShowDeactivateCustomer','CustomerDetail.Visibility = profile; AddCustomer.Visibility = customer; AddPet.Visibility = pet','confirm(); CloseDeactivate(); Navigate("home");','SaveProfile(c); RefreshCustomerList(c); ShowCustomerDetail(c.Id)']:
    assert t in s,t
for name in ['FORM_CUSTOMER','FORM_PET']:
    assert 'UseCompactLayout' in (r/'Components'/f'{name}.cs').read_text()
print('PASS: split customer workspace, save wiring and inline deactivation restoration (static only)')

assert "LeavePetEdit(next)" in s
assert "AskPetSave(false)" in s
assert "AddPet.RequestSave()" in s
ET.parse(r/"Components/SAVE_PET.xaml")
print("PASS: pet confirmation wiring (static only)")
