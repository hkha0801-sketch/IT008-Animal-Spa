from pathlib import Path
import xml.etree.ElementTree as ET
root=Path(__file__).resolve().parents[1]
x=ET.parse(root/'Components/SELECT_PET.xaml')
s=(root/'Components/SELECT_PET.cs').read_text()
d=(root/'Views/Receptionist/ReceptionistDashboard.xaml.cs').read_text()
assert x.getroot().get('{http://schemas.microsoft.com/winfx/2006/xaml}Class')=='Animal_Spa.Components.SELECT_PET'
for e in x.iter():
    for key in ('Click','SelectionChanged'):
        if key in e.attrib: assert e.attrib[key]+'(' in s
    src=e.get('Source','')
    if src.startswith('/Animal-Spa;component/'): assert (root/src.split(';component/')[1]).is_file()
assert 'SelectionMode="Single"' in (root/'Components/SELECT_PET.xaml').read_text()
assert 'ProfileStatusDemo.IsPetInactive' in s and 'ProfileStatusDemo.IsCustomerInactive' in s
assert 'Booking.SetPet(chosen)' in d and 'Booking.AddServiceRequested += SelectPetBeforeServices' in d
assert 'if (!HasValidPet())' in d
assert 'SELECT_PET' not in (root/'Views/Customer/CustomerDashboard.xaml.cs').read_text()
print('PASS: SELECT_PET class, handlers, assets, selection and role routing (static only).')
