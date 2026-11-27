# Animal Spa

WPF desktop client (.NET 8, Windows). Current baseline: offline UI development, without backend integration.

## Run on Windows

Open `Animal-Spa.sln` in Visual Studio, or run:

```powershell
dotnet build Animal-Spa.csproj
dotnet run --project Animal-Spa.csproj
```

Login is a local UI demo, not authentication. Do not use real credentials or deploy this baseline as a production system. Booking data is stored locally through `BookingWorkflowStore`; existing demo data and role-based dashboards are retained.

The old HTTP client, automatic server probe, retry control and old API specification have been removed from this baseline. The original ZIP retains them. See [API reset notes](docs/API_RESET.md).

## UI and tests

- 38 shared components and three two-column dashboards.
- Receptionist: customer, service, booking, room/staff and session views; billing is not implemented.
- Customer: own-profile demo and service browsing.
- Staff: task, shift and notification views; authenticated staff identity and live data remain unconnected.
- Run static checks: `python Tests/DashboardStaticCheck.py` and the other `*StaticCheck.py` scripts.
