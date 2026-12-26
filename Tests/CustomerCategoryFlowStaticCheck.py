from pathlib import Path
import xml.etree.ElementTree as ET
r=Path(__file__).resolve().parents[1]
s=(r/'Views/Customer/CustomerDashboard.xaml.cs').read_text()
c=(r/'Components/CATEGORY.cs').read_text()
l=(r/'Components/SERVICE_LIST.cs').read_text()
d=(r/'Components/SERVICE_DETAIL.cs').read_text()
assert 'Category.OpenOnCardClick = true;' in s and 'Service.OpenOnCardClick = true;' in s
assert 'if (OpenOnCardClick) CategorySelected?.Invoke(category);' in c
assert 'if (OpenOnCardClick) Next_Click(sender, e);' in l
assert 'Category.CategorySelected += ShowServiceCategory;' in s and 'Service.ServiceSelected += ShowServiceDetail;' in s
assert 'Service.LoadCategory(category);' in s and 'ServiceDetail.LoadService(name, description, duration);' in s
assert 'Category.BackRequested += () => Navigate("home");' in s
assert 'Service.BackRequested += () => BackToCategories_Click' in s
assert 'ServiceDetail.CloseRequested += HideServiceDetail;' in s
detail = ET.parse(r/'Components/SERVICE_DETAIL.xaml')
buttons = detail.findall('.//{*}Button')
assert [b.get('Content') for b in buttons] == ['Back']
assert buttons[0].get('Click') == 'Cancel_Click' and 'CloseRequested?.Invoke()' in d
names = {e.get('{http://schemas.microsoft.com/winfx/2006/xaml}Name') for e in detail.iter()}
assert {'ServiceNameText', 'SummaryPrice', 'SummaryDuration', 'DescriptionText'} <= names
assert 'AddCategoryButton.Visibility = Visibility.Collapsed;' in c and 'AddServiceButton.Visibility = Visibility.Collapsed;' in l
assert 'Category.OpenOnCardClick = true;' in (r/'Views/Receptionist/ReceptionistDashboard.xaml.cs').read_text()
assert 'Service.OpenOnCardClick = true;' in (r/'Views/Receptionist/ReceptionistDashboard.xaml.cs').read_text()
for f in r.rglob('*.xaml'): ET.parse(f)
print('PASS: Customer direct card navigation, back routing, browse-only controls and valid XML')
