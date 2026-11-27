from pathlib import Path
import xml.etree.ElementTree as ET
r=Path(__file__).resolve().parents[1]
for name in ['CARD_CUSTOMER','SELECT_CUSTOMER','SELECT_SERVICE_OPTION']:
 x=ET.parse(r/'Components'/f'{name}.xaml'); s=(r/'Components'/f'{name}.cs').read_text(); assert x.getroot().get('{http://schemas.microsoft.com/winfx/2006/xaml}Class')=='Animal_Spa.Components.'+name
 for e in x.iter():
  for k,v in e.attrib.items():
   if k in ['Click','TextChanged'] or k.endswith('.DetailRequested'): assert v+'(' in s,(name,v)
   if v.startswith('/Animal-Spa;component/'): assert (r/v.split(';component/')[1]).exists()
assert '<local:CARD_CUSTOMER' in (r/'Components/CUSTOMER_LIST.xaml').read_text()
assert '<local:CARD_CUSTOMER' in (r/'Components/SELECT_CUSTOMER.xaml').read_text()
d=(r/'Views/Receptionist/ReceptionistDashboard.xaml.cs').read_text()
assert 'SelectCustomer.LoadCustomers(CustomerList.Customers)' in d and 'Booking.SetCustomer(customer.Id, customer.Name)' in d and 'ServiceDetail.GetPricing(name)' in d
assert 'ProfileStatusDemo.IsCustomerInactive' in (r/'Components/SELECT_CUSTOMER.cs').read_text()
print('PASS: new component structure, assets, event names and routing (static only)')
