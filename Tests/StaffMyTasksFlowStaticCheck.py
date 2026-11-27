from pathlib import Path
import xml.etree.ElementTree as ET
r=Path(__file__).resolve().parents[1]
s=(r/'Views/Staff/StaffDashboard.xaml.cs').read_text()
for t in ('new SESSION_DETAIL()', 'detail.StaffSessionChanged +=', 'RefreshSummary(); ShowTask(changedId)', 'TaskDialogHost.Content = dialog', 'session.StaffId != _verifiedStaffId.Value'):
 assert t in s,t
s=(r/'Components/SESSION_DETAIL.cs').read_text()
for t in ('START_SESSION_DIALOG','COMPLETE_SESSION_DIALOG','store.AdvanceStaffSession','d.ConfirmRequested+=Advance','Actual(s.ActualStart)','Actual(s.ActualEnd)'):
 assert t in s,t
s=(r/'Services/BookingWorkflowStore.cs').read_text()
for t in ('session.StaffId != staffId','state != expectedState','session.Status = "IN_PROGRESS"','session.Status = "COMPLETED"','session.ActualStart = now','session.ActualEnd = now','_state = before'):
 assert t in s,t
for p in r.rglob('*.xaml'): ET.parse(p)
print('PASS: staff session lifecycle wiring and guard references (static only)')
