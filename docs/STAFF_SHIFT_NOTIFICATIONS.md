# MY_SHIFT and NOTIFICATIONS
Two shared UserControls in Components, based on five supplied PDFs (2001 x 2270 design reference). Responsive WPF layout follows MY_TASKS rather than fixed physical pixel sizes.

MY_SHIFT supports SCHEDULED, WORKING, COMPLETED and an additional unavailable state. Supply a trusted StaffShiftSnapshot via LoadStaff. Existing shift dialogs are reused; confirmation is disabled until a real operation provider is implemented. No local actual time is fabricated.

NOTIFICATIONS supports ALL/UNREAD/READ, list and empty states, refresh and authorized session navigation. Supply trusted StaffNotificationSnapshot records via LoadStaff. RefreshRequested is an integration hook, not a network request. No read receipt or polling is implemented. Records are filtered by staff ID; opening a session rechecks active staff and assignment in the existing offline store. Cancelled sessions cannot be authorized because assignment history is absent.

StaffDashboard links both controls, CLEAR and existing task details. Back from a notification-opened session returns to notifications. The legacy dashboard sidebar remains. Current login does not supply verified staff identity; shift/notification providers are absent, so default navigation displays unavailable states. No backend actions are simulated.

Run python Tests/StaffShiftNotificationsStaticCheck.py for static checks; Windows .NET 8 build and runtime visual testing are still required.
