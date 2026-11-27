from pathlib import Path
import xml.etree.ElementTree as ET
root=Path(__file__).resolve().parents[1]
s=(root/'Views/Customer/CustomerDashboard.xaml.cs').read_text()
p=(root/'Components/CUSTOMER_DETAIL.cs').read_text()
f=(root/'Components/FORM_CUSTOMER.cs').read_text()
assert 'CurrentCustomer => _customer' in p
assert 'CustomerDetail.CurrentCustomer is { } customer' in s
assert 'BuildMockCustomer(' not in s
assert 'FormCustomer.LoadCustomer(customer, true)' in s
assert 'CustomerDetail.EditCustomerRequested += ShowCustomerForm;' in s
assert 'FormCustomer.CancelRequested += HideAddPet;' in s
assert 'CancelButton.Content = view ? "BACK"' in f
assert 'SaveButton.Visibility = view ? Visibility.Collapsed' in f
assert 'UploadPhotoArea.IsHitTestVisible = !view' in f
assert 'CancelRequested?.Invoke();' in f
assert 'Navigate("home");' in s.split('private void HideAddPet()')[1].split('private void')[0]
assert 'CustomerDetail.Visibility' not in s
n='{http://schemas.microsoft.com/winfx/2006/xaml}Name'
t=ET.parse(root/'Views/Customer/CustomerDashboard.xaml').getroot()
a={e.get(n):e for e in t.iter() if e.get(n)}
assert a['ProfileSection'] in list(a['Workspace'])
assert a['FormCustomer'] in list(a['ProfileSection'])
print('PASS: current profile data, view mode, BACK clears workspace, fixed profile retained')
