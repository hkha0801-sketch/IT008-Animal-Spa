# PDF UI update — Category, Service List, Service Detail, Booking

Design references: CATEGORY.pdf, SERVICE LIST.pdf, SERVICE DETAIL.pdf, BOOKING.pdf (one page each).

- CATEGORY: portrait 704×800 logical units, three-column catalog, Select then View Services; Back goes to home. Existing role-specific categories are retained. Add Category is disabled because catalog editing is not implemented and hidden for Customer.
- ServiceView renamed to SERVICE_LIST (XAML, code-behind, class, both dashboard references). Three-column layout with Select then View Detail. Existing data and durations are retained; repeated PDF mock cards are not duplicated. Add Service is disabled and hidden for Customer.
- SERVICE_DETAIL: portrait 704×938 logical units matching the different PDF aspect ratio, two columns, existing interactive price matrix, selected animal/weight/price/duration and description. Back is retained for navigation, Choose remains available for Receptionist only; Customer browse mode hides it. Existing asset images used.
- BOOKING: portrait 704×800 create tab; retains the old management tab and workflow. Additional Pet name field is kept because current data model requires it. Contact phone is now optional and persisted in local JSON; existing JSON remains compatible. Add Service returns to catalog without clearing draft. Save Booking saves PENDING and shows it in management instead of immediately opening Room & Staff. Confirmation and assignment are separate steps.
- This change does not introduce real authentication, multi-pet booking lines, session groups, API integration, or new catalog CRUD. Existing demo price data is retained, not overwritten by sample PDF values.

Validation: DashboardStaticCheck and PdfComponentStaticCheck are static only. Build and actual layout rendering require Windows WPF and .NET 8. No Windows runtime was available during editing.
