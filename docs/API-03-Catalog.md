# API-03 Catalog integration V2

Based on Animal-Spa_API_Integration_V1(1).zip and pet-spa-management-dev(1).zip.
Authenticated Customer and Receptionist catalog browsing uses GET /api/categories, /api/services?categoryId=...&activeOnly=true, /api/services/{id}, /api/services/{id}/options?activeOnly=true. IDs remain long. Inactive records excluded. Card durations are derived from active options. Dynamic option rows show species, actual weight range, price and duration. The Select Service Option API loader is prepared for API-04, not yet reachable in authenticated booking flow. Inclusive boundaries match backend repository. No new input fields. Generic existing animal icons used where appropriate; layout and palette retained, dynamic pricing rows replace fixed matrix cells.

Booking/operation buttons remain disabled in authenticated mode. V1 HTTPS restriction preserved; use HTTPS for remote API with trusted certificate. No backend changes. Build and live WPF/HTTP verification pending; static checks only.
