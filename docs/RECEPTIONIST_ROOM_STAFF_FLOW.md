# Receptionist — Room & Staff
Base: Animal-Spa-Fixed (1).zip. Existing customer and staff dashboard changes retained.
ROOM & STAFF opens the read-only availability view. Clicking a room/staff card loads its matching detail in the same workspace. Back restores the existing query without refreshing; Check/Refresh rerun the query and Reset restores defaults. CLEAR closes the workspace. CHOOSE_ROOM_STAFF remains independent for booking assignment.
The resource workspace uses a Grid with minimum height bound to the right workspace; the outer scroll viewer supports smaller windows. No API changes. Staff shift data is still unavailable; unknown shifts are not presented as available. Static checks do not replace WPF runtime tests.
