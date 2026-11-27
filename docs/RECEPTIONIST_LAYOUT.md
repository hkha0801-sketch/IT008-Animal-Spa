# Receptionist dashboard layout

Equal-width columns; left CUSTOMER_LIST is always visible, eight navigation tiles below it. Right workspace is blank on initial entry and CLEAR. CLEAR does not remove bookings or reset draft services. CUSTOMERS opens a directory including inactive records; the booking customer picker still excludes inactive records. New booking selection runs inside the right workspace; existing confirmation dialogs and edit-booking modal forms remain modal. Billing is a placeholder only. Existing mock profile and offline store are unchanged.

Run `python Tests/ReceptionistLayoutStaticCheck.py` and the existing static checks. Windows .NET 8 build and UI verification are still required.
