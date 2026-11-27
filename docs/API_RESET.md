# API reset baseline

Removed `Services/ApiClient.cs`, the previous `openapi.yaml`, login startup health probe, connection status and retry button. No new network client or API endpoints were introduced. The old contract remains in the original source archive, outside this baseline.

Preserved all components, dashboards, assets, local workflow models and JSON store. Local demo role selection is not authentication or server-side authorization; Staff data remains unavailable without a verified identity. Never use this baseline in production.

When the new contract is agreed: implement authentication and identity context first, then a configurable HTTP transport and DTO mapping; integrate each feature and replace local demo data deliberately. Do not reuse assumptions about old endpoints or status values without checking the new contract.
