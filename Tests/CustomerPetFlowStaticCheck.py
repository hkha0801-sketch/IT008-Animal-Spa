from pathlib import Path
import xml.etree.ElementTree as ET
r=Path(__file__).resolve().parents[1]
s=(r/'Views/Customer/CustomerDashboard.xaml.cs').read_text()
f=(r/'Components/FORM_PET.cs').read_text()
p=(r/'Components/CUSTOMER_DETAIL.cs').read_text()
x=ET.parse(r/'Components/CUSTOMER_DETAIL.xaml').getroot()
assert any(e.get('MouseLeftButtonUp')=='PetCard_Click' for e in x.iter())
assert 'DataContext: PetDetailItem pet' in p and 'PetRequested?.Invoke(pet)' in p
assert 'CustomerDetail.PetRequested += ShowPet;' in s
body=s.split('private void ShowPet(')[1].split('private void')[0]
for token in ['CustomerDetail.CurrentCustomer','customer.Pets.Find(item => item.Id == pet.Id)','if (selectedPet == null) return;','AddPet.LoadPet(customer.Id, selectedPet, true)','FormCustomer.Visibility = Visibility.Collapsed','AddPet.Visibility = Visibility.Visible','Navigate("profile")']:
    assert token in body,token
for field in ['Name','Type','DateOfBirth','SpecialNote','Weight','Height','Gender']:
    assert 'pet.'+field in f
for field in ['PetName','Species','Special','BirthDay','Weight','Height']:
    assert field+'TextBox.IsReadOnly = view' in f
for token in ['UploadPhotoArea.IsHitTestVisible = !view','SaveButton.Visibility = view ? Visibility.Collapsed','CancelButton.Content = view ? "BACK"','Canvas.SetLeft(CancelButton, FormSurface.Width == 704 ? 554 : FormSurface.Height == 710 ? 960 : view ? 985 : 780)','CancelRequested?.Invoke();']:
    assert token in f
assert 'AddPet.CancelRequested += HideAddPet;' in s
assert 'Navigate("home");' in s.split('private void HideAddPet()')[1].split('private void')[0]
assert 'CustomerDetail.Visibility' not in s
print('PASS: selected pet ID, owner validation, view-only fields, BACK clears workspace')
