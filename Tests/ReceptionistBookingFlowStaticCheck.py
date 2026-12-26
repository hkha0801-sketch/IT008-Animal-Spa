from pathlib import Path
import xml.etree.ElementTree as ET
r=Path(__file__).resolve().parents[1]
p=r/'Views/Receptionist/ReceptionistDashboard.xaml'
s=p.with_suffix('.xaml.cs').read_text()
ns='{http://schemas.microsoft.com/winfx/2006/xaml}Name'
named={e.get(ns):e for e in ET.parse(p).iter() if e.get(ns)}
assert 'SelectCustomer' not in named and named['SelectPet'] in list(named['PickerLayout'].iter())
assert named['BookingsNavButton'].get('IsEnabled') == 'False'
assert 'BookingsNavButton.IsEnabled = CustomerList.SelectedCustomerId.HasValue' in s
assert 'CustomerList.SelectedCustomerId is not int id' in s
assert 'Booking.SelectedCustomerId != customer.Id' in s
remote=(p.parent/'ReceptionistDashboard.BookingApi.cs').read_text()
add=remote.split('private async Task AddRemoteBookingService')[1].split('private async Task LoadBookingServices')[0]
assert 'SelectOption' not in add and 'BookingPricing.Resolve' in add
assert 'ServiceOptionId = option.Id' in add and 'item.ServiceId == service.Id' in add
assert add.index('Booking.AddService(') < add.index('OpenBookingDraft()')
assert 'BookingResult.LoadBooking(result)' in remote and 'CreateBookingAsync' in remote
assert named['BookingServices'] in list(named['PickerLayout'].iter())
assert 'BookingServices.ServiceSelected += AddDemoBookingService' in s
assert 'SelectPet.LoadCustomer(customer);' in s
assert 'Booking.InitializeSchedule(customer.Phone)' in s
assert 'Booking.AddService(item)' in s and 'Booking.AddServiceRequested += SelectPetBeforeServices' in s
assert 'SelectOption.LoadService' in s and 'SelectOption.ServiceChosen += AddServiceToBooking' in s
assert s.index('BookingWorkflowStore.Current.AddBooking(')<s.index('result.LoadBooking(created)')
assert 'BookingList.Refresh();' in s and 'BookingResult.ViewRequested += ShowBookingDetail;' in s
assert 'resultWindow' not in s
assert 'DateTime.Now' in (r/'Components/BOOKING.Workflow.cs').read_text()
assert 'Persist();' in (r/'Services/BookingWorkflowStore.cs').read_text()
dialog = ET.parse(r/'Components/DISCARD_BOOKING_DIALOG.xaml')
assert [e.get('Content') for e in dialog.iter() if e.tag.endswith('}Button')] == ['Cancel', 'Discard']
assert all(dialog.find(f".//*[@{{http://schemas.microsoft.com/winfx/2006/xaml}}Name='{name}']") is not None
           for name in ['CustomerText', 'PetText', 'WarningText'])
assert 'return window.ShowDialog() == true;' in s
leave = s.split('private bool LeaveBookingDraft')[1].split('private void CancelDraft')[0]
assert leave.index('if (!ConfirmDiscardDraft(question)) return false;') < leave.index('Booking.ClearBooking();')
assert 'LeaveBookingDraft("Discard the draft and leave Booking?")' in s
assert 'LeaveBookingDraft("Discard this booking draft?")' in s
assert 'OpenCustomerFromList(id)' in s
for source in (s, remote):
    assert '!ConfirmDiscardDraft("Discard the draft and change pet?")' in source
print('PASS: selected customer, automatic pricing, draft, schedule defaults, persisted result and list routing (static only)')
