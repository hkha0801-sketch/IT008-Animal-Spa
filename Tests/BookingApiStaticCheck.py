from pathlib import Path
r=Path(__file__).resolve().parents[1]
api=(r/'Services/PetSpaApi.Booking.cs').read_text()
flow=(r/'Views/Receptionist/ReceptionistDashboard.BookingApi.cs').read_text()
assert all(x in api for x in ['api/bookings','api/booking/{id}','HttpMethod.Post','HttpMethod.Patch','HttpMethod.Delete','time.UtcDateTime','serviceOptionIds=ids','NextCursor','line.UnitPrice'])
assert 'BookingWorkflowStore' not in flow
assert 'CreateBookingAsync' in flow and 'GetCustomerAsync(id)' in (r/'Views/Receptionist/ReceptionistDashboard.xaml.cs').read_text() and 'LoadApiService' in flow
assert 'ids.Distinct().Count()!=ids.Length' in flow
assert 'DisableRemotePendingActions' in flow
print('PASS: Booking API routes, UTC payload, cursor, snapshot price and remote event wiring (static only)')
