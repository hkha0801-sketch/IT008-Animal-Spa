from pathlib import Path
import xml.etree.ElementTree as ET
r=Path(__file__).resolve().parents[1]
a=(r/'Services/PetSpaApi.cs').read_text()
for route in ['api/categories','api/services?categoryId=','api/services/{id}','api/services/{id}/options?activeOnly=true']: assert route in a
c=(r/'Components/Catalog.Api.cs').read_text()
for marker in ['ServiceOptionId=o.Id','ServiceId=service.Id','weight>=o.MinWeight.Value','weight<=o.MaxWeight.Value','o.UnitPrice','o.DurationMinutes']: assert marker in c
for path in ['Views/Customer/CustomerDashboard.xaml.cs','Views/Receptionist/ReceptionistDashboard.xaml.cs']: assert 'new CatalogFlow' in (r/path).read_text()
for path in r.rglob('*.xaml'): ET.parse(path)
print('PASS: catalog wiring, DTO IDs, weight bounds and XML (static only)')
