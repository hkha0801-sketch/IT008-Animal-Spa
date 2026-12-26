from pathlib import Path
import xml.etree.ElementTree as ET
r=Path(__file__).resolve().parents[1]
s=(r/'Views/Receptionist/ReceptionistDashboard.xaml.cs').read_text()
assert 'case "services": _bookingMode = false; Service.LoadAllDemoServices();' in s
assert '_catalog?.OpenAll();' in s
assert 'Text="SERVICE LIST"' in (r/'Views/Receptionist/ReceptionistDashboard.xaml').read_text()
assert 'ServiceSearch_Changed' in (r/'Components/SERVICE_LIST.cs').read_text()
assert 'Category.OpenOnCardClick = true;' in s
assert 'Service.OpenOnCardClick = true;' in s
assert 'Category.CategorySelected += ShowServiceCategory;' in s
assert 'Service.ServiceSelected += ShowServiceDetail;' in s
assert 'Service.LoadCategory(category);' in s
assert 'ServiceDetail.ServiceChosen' not in s and 'SelectOption.ServiceChosen' in s
assert 'ServiceDetail.LoadService(name, description, duration);' in s
assert 'SelectOption.LoadService(name,description,duration,pet,ServiceDetail.GetPricing(name)' in s
assert 'Category.BackRequested += BackFromCategory;' in s
assert 'ServiceDetail.CloseRequested += HideServiceDetail;' in s
assert 'Service.BackRequested += () => BackToCategories_Click' in s
for p in r.rglob('*.xaml'): ET.parse(p)
print('PASS: Receptionist direct browse navigation, booking mode isolation, back routing and XML')
