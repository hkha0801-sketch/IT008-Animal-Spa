# Staff dashboard layout
- Equal-width WPF Grid columns. The left panel contains the existing STAFF_PROFILE_CARD, today's shift summary, scrollable active assigned tasks, and four fixed navigation buttons. Right workspace is blank on entry/CLEAR.
- Original Asset images ICON-MYTASK.BUTTON.jpg, ICON-MYSHIFT.BUTTON.jpg, ICON-NOTIFICATIONS.BUTTON.jpg and ICON-CLEAR.BUTTON.jpg; black labels, no vector paths.
- Assigned tasks are drawn from the existing offline store only for an active verified staff ID. WAITING/IN_PROGRESS are shown; selecting a card opens SESSION_DETAIL after checking ownership again. MY_TASKS remains the complete permitted list.
- LoadShiftSnapshot accepts a future authenticated shift provider's snapshot and updates both summary and MY_SHIFT. No shift hours or identity are fabricated. Existing demo login does not provide a verified staff ID, so the dashboard shows unavailable data.
- Logout delegated to STAFF_PROFILE_CARD. No changes to Receptionist or Customer dashboards, or business model.
- Run python Tests/StaffLayoutStaticCheck.py and dotnet build Animal-Spa.csproj on Windows. Static checks do not verify runtime layout or authentication.
