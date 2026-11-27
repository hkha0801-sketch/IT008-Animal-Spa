from pathlib import Path
import xml.etree.ElementTree as ET
r=Path(__file__).resolve().parents[1]
p=r/'Views/Receptionist/ReceptionistDashboard.xaml'
s=p.with_suffix('.xaml.cs').read_text()
ns='{http://schemas.microsoft.com/winfx/2006/xaml}Name'
named={e.get(ns):e for e in ET.parse(p).iter() if e.get(ns)}
assert named['SelectCustomer'] in list(named['PickerLayout'].iter()) and named['SelectPet'] in list(named['PickerLayout'].iter())
assert 'PickerLayout.Visibility = SelectCustomer.Visibility = SelectPet.Visibility = Visibility.Visible;' in s
assert 'SelectPet.ClearCustomer();' in s
assert 'Booking.InitializeSchedule(customer.Phone)' in s
assert 'Booking.AddService(item)' in s and 'Booking.AddServiceRequested += SelectPetBeforeServices' in s
assert 'SelectOption.LoadService' in s and 'SelectOption.ServiceChosen += AddServiceToBooking' in s
assert s.index('BookingWorkflowStore.Current.AddBooking(')<s.index('result.LoadBooking(created)')
assert 'BookingList.Refresh();' in s and 'BookingResult.ViewRequested += ShowBookingDetail;' in s
assert 'resultWindow' not in s
assert 'DateTime.Now' in (r/'Components/BOOKING.Workflow.cs').read_text()
assert 'Persist();' in (r/'Services/BookingWorkflowStore.cs').read_text()
print('PASS: split pickers, pricing route, draft, schedule defaults, persisted result and list routing (static only)')
