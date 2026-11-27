from pathlib import Path
r=Path(__file__).resolve().parents[1]
c=(r/'Components/NOTIFICATIONS.cs').read_text()
s=(r/'Views/Staff/StaffDashboard.xaml.cs').read_text()
assert 'EmptyTitle.Text=!valid||!_providerAvailable||_items.Length==0?"No notifications yet"' in c
assert 'New assignments and reminders will appear here.' in c
assert 'x.StaffId==verifiedStaffId.Value' in c and 'CanOpen(n.SessionId)' in c
assert 'Notifications.LoadStaff(_verifiedStaffId)' in s
assert 'Notifications.BackRequested += () => Navigate("home")' in s
print('PASS: notification empty state and existing identity guard (static only)')
