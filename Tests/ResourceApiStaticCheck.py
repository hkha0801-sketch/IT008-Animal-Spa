from pathlib import Path
root=Path(__file__).resolve().parents[1]
a=(root/'Services/PetSpaApi.Resources.cs').read_text()
for path in ['api/room/available','api/room/unavailable','api/staff/available','api/staff/unavailable']:
    assert path in a
assert 'start.UtcDateTime' in a and 'end.UtcDateTime' in a
assert 'occupied or out of service' in a and 'Conflicting assignment' in a
assert '!unavailableRooms.Any' in a and '!busyStaff.Any' in a
s=(root/'Components/ROOM_STAFF.cs').read_text()
assert s.index('await _api.GetAvailabilityAsync') < s.index('return;}var store=BookingWorkflowStore.Current')
assert 'finally{_querying=false;IsEnabled=true;}' in s
r=(root/'Views/Receptionist/ReceptionistDashboard.xaml.cs').read_text()
assert 'Availability.UseApi(api)' in r and 'else if(page=="resources") { OpenAvailability(); }' in r
assert 'new[]{BillingNavButton}' in r and 'WireRemoteSessions(api)' in r
for n in ['ROOM_DETAIL','STAFF_DETAIL']:
    assert 'Session details are not provided by the availability API.' in (root/'Components'/f'{n}.cs').read_text()
print('PASS: resource API paths, UTC range, conservative status, online isolation, navigation and detail limitation (static).')
