from pathlib import Path
import xml.etree.ElementTree as ET
r=Path(__file__).resolve().parents[1]
s=(r/'Views/Receptionist/ReceptionistDashboard.xaml.cs').read_text()
assert 'case "services": _bookingMode = false; BackToCategories_Click(sender,e); break;' in s
assert 'Category.OpenOnCardClick = true;' in s
assert 'Service.OpenOnCardClick = true;' in s
assert 'Category.CategorySelected += ShowServiceCategory;' in s
assert 'Service.ServiceSelected += ShowServiceDetail;' in s
assert 'Service.LoadCategory(category);' in s
assert 'ServiceDetail.SetCustomerBrowseMode();' in s
assert 'ServiceDetail.LoadService(name, description, duration);' in s
assert 'SelectOption.LoadService(name, description, duration, _selectedPet!' in s
assert 'Category.BackRequested += BackFromCategory;' in s
assert 'ServiceDetail.CloseRequested += HideServiceDetail;' in s
assert 'Service.BackRequested += () => BackToCategories_Click' in s
for p in r.rglob('*.xaml'): ET.parse(p)
print('PASS: Receptionist direct browse navigation, booking mode isolation, back routing and XML')
