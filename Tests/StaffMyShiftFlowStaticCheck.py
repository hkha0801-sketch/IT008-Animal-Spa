from pathlib import Path
import xml.etree.ElementTree as ET
r=Path(__file__).resolve().parents[1]
s=(r/'Views/Staff/StaffDashboard.xaml.cs').read_text()
for t in ['_shift.State == "COMPLETED"','NewDemoShift();','++_demoShiftNumber','DateTime.Now','State = "WORKING", ActualStart = now','State = "COMPLETED", ActualEnd = now','d.CancelRequested += Back; d.ConfirmRequested += Confirm','ReferenceEquals(_shift, expected)','if (!_localShift','Back(); RefreshSummary();','MyShift.Visibility = Visibility.Collapsed','ShiftDialogHost.Content = null']:
 assert t in s,t
assert 'session.StaffId != _verifiedStaffId.Value' in s
for p in r.rglob('*.xaml'): ET.parse(p)
print('PASS: offline shift transitions, renewal, dialog navigation and identity guard (static only)')
