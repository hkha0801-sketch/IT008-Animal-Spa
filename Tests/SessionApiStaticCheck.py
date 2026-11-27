from pathlib import Path
r=Path(__file__).resolve().parents[1]
a=(r/'Services/PetSpaApi.Sessions.cs').read_text()
f=(r/'Views/Receptionist/ReceptionistDashboard.SessionApi.cs').read_text()
b=(r/'Views/Receptionist/ReceptionistDashboard.BookingApi.cs').read_text()
for t in ('api/service-sessions/current?pageSize=50','afterBookingId','NextAfterBookingId','BookingDetailId','api/service-sessions/{id}/assignments','assignments/{old.Id}','assignments/{row.Id}','assignmentId=row.Id','status="completed"','expectedStartAt=start.UtcDateTime','HttpMethod.Delete'):
    assert t in a,t
for t in ('WireRemoteSessions','UseApi(api)','BeginRemoteHandoff','GetAvailabilityAsync','detail.Id','x.Status=="ASSIGNED"','CreateSessionGroupAsync','AssignStaffAsync','CanCompleteBooking','CanCancelBooking','UpdateSessionAsync','IsRangeQuery','KnownAssignment','RevokeAssignmentAsync','ReassignStaffAsync','SendReminderAsync','CancelSessionAsync'):
    assert t in f,t
assert 'BookingWorkflowStore' not in f
assert 'if(action=="assign"){await BeginRemoteHandoff(id)' in b
assert 'if(action=="group"){await LoadRemoteGroup(id,true)' in b
assert 'if(latest.Status!="CONFIRMED"||latest.SessionsCreatedAt.HasValue||latest.UpdatedAt!=b.UpdatedAt)' in f
assert f.index('CreateSessionGroupAsync') < f.rindex('AssignStaffAsync')
assert 'Some assignments failed' in f
assert 'row!=null' in (r/'Components/SESSION_DETAIL.cs').read_text()
assert 'Idempotency-Key' in (r/'Services/PetSpaApi.cs').read_text()
assert 'if(_remoteMode){ConfirmRemoteChoice();return;}' in (r/'Components/CHOOSE_ROOM_STAFF.cs').read_text()
assert 'if(_api!=null){await RefreshRemote();return;}' in (r/'Components/SESSION_GROUP_LIST.cs').read_text()
assert 'BookingDetailId=line.Id' in (r/'Services/PetSpaApi.Booking.cs').read_text()
print('PASS: V6 routes, remote event wiring, per-line handoff, backend closure flags, guarded assignment IDs, UTC schedule and reminder key (static only).')
