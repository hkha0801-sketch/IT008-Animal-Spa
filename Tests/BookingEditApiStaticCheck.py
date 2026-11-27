from pathlib import Path
r=Path(__file__).resolve().parents[1]
a=(r/'Services/PetSpaApi.Booking.cs').read_text()
f=(r/'Views/Receptionist/ReceptionistDashboard.BookingEditApi.cs').read_text()
c=(r/'Components/BOOKING.cs').read_text()
assert 'HttpMethod.Put,$"api/bookings/{id}",changes' in a
assert 'HttpMethod.Put,$"api/bookings/{id}/services",new {serviceOptionIds=ids}' in a
assert 'if(services)' in f and 'else {if(!form.TryGetSchedule' in f
assert 'latest.UpdatedAt!=b.UpdatedAt' in f and '!b.SessionsCreatedAt.HasValue' in f
assert 'CreateBookingAsync' not in f and 'BookingWorkflowStore' not in f
assert 'ids.Distinct().Count()!=ids.Length' in f
assert 'ServiceOptionId=line.ServiceOptionId' in c
assert 'BookingDateInput.IsEnabled=!services' in c
assert 'EndEdit();remoteEditPet=null;_bookingMode=false;RemoteBookingDetail(id)' in f
print('PASS: split PUT routes, edit state, ID preservation, no offline write (static only)')
