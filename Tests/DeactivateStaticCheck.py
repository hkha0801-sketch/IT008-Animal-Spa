from pathlib import Path
import xml.etree.ElementTree as ET
root=Path(__file__).resolve().parents[1]
for kind in ('CUSTOMER','PET'):
    name='DEACTIVATE_'+kind
    xml=ET.parse(root/'Components'/f'{name}.xaml')
    assert xml.getroot().get('{http://schemas.microsoft.com/winfx/2006/xaml}Class')=='Animal_Spa.Components.'+name
    cs=(root/'Components'/f'{name}.cs').read_text()
    assert 'ConfirmRequested?.Invoke()' in cs and 'CancelRequested?.Invoke()' in cs
    assert (root/'Asset/animal/ELEPHANT.png').is_file()
r=(root/'Views/Receptionist/ReceptionistDashboard.xaml.cs').read_text()
assert r.count('ShowInlineDeactivate(dialog,') == 2
assert 'DeactivateHost.Content = dialog' in r and 'confirm(); CloseDeactivate(); Navigate("home");' in r
assert 'ProfileStatusDemo.DeactivateCustomer(customer.Id)' in r and 'ProfileStatusDemo.DeactivatePet(pet.Id)' in r
c=(root/'Components/CUSTOMER_DETAIL.cs').read_text()
assert 'DeactivateCustomerButton.Visibility = Visibility.Collapsed' in c and 'if (!_customerMode && _customer != null)' in c
p=(root/'Components/FORM_PET.cs').read_text()
assert 'enabled && Mode == "EDIT"' in p
assert 'EnableDeactivation(' not in (root/'Views/Customer/CustomerDashboard.xaml.cs').read_text()
print('PASS: dialog classes, event wiring, confirmation guards, customer-mode visibility, existing mascot asset (static only).')
