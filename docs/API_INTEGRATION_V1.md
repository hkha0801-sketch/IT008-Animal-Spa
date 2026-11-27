# API integration V1 — partial implementation
Base: Animal-Spa(7).zip; backend contract: pet-spa-management-dev.zip. No backend changes.
Set PETSPA_API_BASE_URL (default http://localhost:5052; remote requires HTTPS). Run WPF on Windows .NET 8.
Implemented: login/logout, role validation, customer/pet read, receptionist customer/pet create/update/deactivate. Address blank/read-only, upload disabled, breed placeholder. Staff shift shows unavailable, no demo shift in authenticated mode.
Customer create does not accept note; save without note then edit. Existing customer dashboard stays read-only. Pet measurements use numeric invariant format; dates dd/MM/yyyy or yyyy-MM-dd. IDs checked to int; full int64 migration pending.
Not connected: catalog, booking, room/staff, session group, staff tasks, notifications, billing. Those navigation actions are disabled in authenticated mode. Offline code retained for legacy constructors, not used by real login. Staff shift list currently restricted to manager/admin; needs authorized self endpoint. No fake success.
No live API or Windows WPF build run. Static test results: 31/31
