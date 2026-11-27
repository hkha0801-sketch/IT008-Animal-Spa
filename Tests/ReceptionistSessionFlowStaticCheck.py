from pathlib import Path
import xml.etree.ElementTree as ET
r=Path(__file__).resolve().parents[1]
x=(r/'Views/Receptionist/ReceptionistDashboard.xaml').read_text(); c=(r/'Views/Receptionist/ReceptionistDashboard.xaml.cs').read_text()
assert 'Grid x:Name="SessionGroupsSection"' in x and 'SessionDialogHost' in x
for token in ('SessionDetail.DialogRequested += ShowSessionDialog','SessionGroupDetail.DialogRequested += ShowSessionDialog','ReferenceEquals(SessionDialogHost.Content, dialog)','ClearSessionDialog()','if (fromDetail) SessionDetail.Visibility = Visibility.Visible'):
    assert token in c,token
s=(r/'Components/SESSION_GROUP_LIST.cs').read_text()
for token in ('AllCancelled=g.Cancelled==g.Total','Ready=g.Done>0','"ALL CANCELLED"','CancelledFilter'):
    assert token in s,token
s=(r/'Components/SESSION_GROUP_DETAIL.cs').read_text()
assert 'd.SetGroupPreview()' in s and 'new COMPLETE_BOOKING_DIALOG()' in s
for p in r.rglob('*.xaml'): ET.parse(p)
print('PASS: session group filters, inline dialog navigation and XAML XML checks (static only).')
