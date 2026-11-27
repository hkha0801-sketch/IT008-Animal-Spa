from pathlib import Path
r=Path(__file__).resolve().parents[1]
a=(r/'Services/PetSpaApi.Staff.cs').read_text()
for path in ('api/me/service-sessions','api/me/staff-Shifts','api/me/notifications','api/me/notifications/{id}/read','api/service-sessions/{id}/','api/staff-shifts/{id}/'):
    assert path in a,path
s=(r/'Views/Staff/StaffDashboard.Remote.cs').read_text()
assert 'BookingWorkflowStore' not in s and 'NewDemoShift' not in s
for t in ('AssignedStaffIds.Contains','AdvanceMySessionAsync','AdvanceMyShiftAsync','MarkNotificationReadAsync','x.StaffId!=_verifiedStaffId','_remoteBusy','RefreshRemoteTasks','RefreshRemoteShift','RefreshRemoteNotifications'):
    assert t in s,t
assert 'RemoteRun(() => RemoteNavigate(page))' in (r/'Views/Staff/StaffDashboard.xaml.cs').read_text()
assert 'LoadRemoteStaffSession' in (r/'Components/SESSION_DETAIL.cs').read_text()
print('PASS: staff remote endpoint and lifecycle wiring references (static only)')
