# Billing — WPF implementation

Basis: Diagram(6).pdf, pages 40–45 (OPS-22, BILL-01–04, E2E-01) and existing SPA Figma Billing. This change implements the client, not server/database. All new routes and wire DTOs must be verified against the actual server before production use.

## Architecture and entry points

- `INVOICE_LIST`, `INVOICE_DETAIL`, `PAYMENT_DIALOG`, `APPLY_DISCOUNT_DIALOG` are XAML UserControls with code-behind events; PAID and UNPAID share `INVOICE_DETAIL`.
- `ReceptionistDashboard.BillingApi.cs` owns API calls, navigation and error recovery. Existing `RemoteBookingRun` prevents concurrent UI writes.
- `PetSpaApi.Billing.cs` uses the existing authenticated HttpClient and error handling. No new login endpoint, no separate HTTP client.
- `PetSpaApi.PaymentJournal.cs` keeps unresolved attempts under `%LOCALAPPDATA%\Animal-Spa\Billing\<server hash>\<invoiceId>.json`. It stores amount, payment method, optional transaction reference and idempotency key (not credentials or card data). Same Windows account and server can retry after restart. Restrict local access and reconcile before deleting files; cross-device uniqueness and payment transaction atomicity are the server's responsibility.
- `BILLING` menu → list → detail → payment; Search supports numeric booking ID, date, status and cursor pagination. Clear resets filters.
- `BOOKING LIST` → COMPLETED → Create / View Invoice → POST invoice (server must return existing invoice if present); PAID → lookup paid invoice without creating another invoice.
- `SESSION GROUP` → Complete Booking → PATCH completed → create invoice → UNPAID; if creation fails, leave booking COMPLETED and retry from Booking Detail. Also supports a completed group with `CanCreateInvoice`.
- Manager login uses the existing Receptionist selector and only accepts manager privileges when the server returns `manager`. Manager may edit the discount on UNPAID before payment; receptionist cannot. Existing manager-only features outside Billing are not implemented here.
- Printing uses loaded invoice snapshots, not live catalog prices; Windows PrintDialog can print or select a PDF printer. No tax invoice issuance integration is claimed.
- Legacy offline constructor disables live Billing (no fake payment or fake successful receipts).

## Proposed wire contract (verify with backend)

Existing API base `PETSPA_API_BASE_URL` (default localhost:5052). Existing auth endpoint and Bearer token unchanged.

| HTTP | Request / response assumption |
|---|---|
| GET /api/invoices | optional `bookingId`, `status` (UNPAID/PAID), `date` (yyyy-MM-dd), `pageSize`, `cursor`; `{items:[{id,bookingId,totalAmount,status,createdAt}],nextCursor}` |
| POST /api/invoices | `{bookingId}`; 200/201 with `id` and optional `bookingId`; client then GETs detail |
| GET /api/invoices/{id} | `{id,bookingId,status,subtotal,discountAmount,totalAmount,createdAt,paidAt,customerName,petName,items,payments}` |
| PUT /api/invoices/{id}/discount | `{discountAmount}`; client reloads invoice after successful response |
| POST /api/invoices/{id}/payments | `{amount,paymentMethod,transactionReference}` and Idempotency-Key header; 200/201 then GET invoice and booking to confirm PAID |

`items`: `{id,bookingDetailId,serviceName,description,unitPrice,amount}`; amount optional, falls back to unitPrice (one service line). `payments`: `{id,amount,paymentMethod,status,transactionReference,paidAt}`. Names, exact envelope, date filters and enum wire values (`CASH`, `BANK_TRANSFER`, `SUCCESS`) are assumptions because backend source/OpenAPI was not provided. DTOs are isolated in `Models/BillingModels.cs`. Invoice date uses `createdAt` and optional display snapshots fall back to “—”.

Server must select only COMPLETED lines, copy snapshot prices, enforce at most one effective invoice, authorize role, validate discount/amount, deduplicate by Idempotency-Key and atomically persist payment + invoice PAID + booking PAID. No client PATCH paid. Client validates invoice arithmetic and matching payment evidence; receipt only appears after server confirms both states. No payment gateway is invoked; staff record money received outside this app. Discount 0..subtotal and whole VND entry; zero total allowed by client (confirm server semantics).

If payment response is lost, re-fetch invoice and booking. If still UNPAID, retry same key and identical payload; do not collect again. A fresh explicitly rejected 422/403 may be corrected after reconciliation. A previous ambiguous attempt remains locked even if a later retry fails. If amount changes while unresolved, stop and reconcile. After restart, local journal preserves retry key on same machine. If client and server disagree, stop, inspect server records, and do not collect again. Client alone cannot guarantee no double receipt at different tills.

## Run and check on Windows

1. Extract the source ZIP to a separate folder (or merge changes into a clean branch).
2. Install .NET 8 SDK / Visual Studio desktop development workload. Start the actual PetSpa backend with Billing endpoints enabled.
3. PowerShell in the project root:

```powershell
$env:PETSPA_API_BASE_URL = 'http://localhost:5052'
dotnet restore .\Animal-Spa.sln
dotnet build .\Animal-Spa.sln
dotnet run --project .\Animal-Spa.csproj
```

```powershell
Get-ChildItem .\Tests\*StaticCheck.py | ForEach-Object { python $_.FullName; if ($LASTEXITCODE -ne 0) { throw $_.Name } }
dotnet run --project .\Tests\BillingRulesSmoke\BillingRulesSmoke.csproj
```

## Acceptance cases (not executed against a live backend)

1. Complete a group with two completed services and one cancelled: only completed lines billed.
2. Create / View Invoice twice: same invoice ID and total, no duplicate.
3. Pending/confirmed/all-cancelled booking cannot create invoice.
4. Filter list by status, booking ID and date; empty result and Load More.
5. Receptionist cannot apply discount; manager can set 20,000 on 250,000; total is 230,000; cannot exceed subtotal.
6. Cash/transfer full amount; reject under/overpayment and confirm exact total.
7. Simulate timeout after server commit: reopen shows PAID, no second receipt; if no commit, retry same key/payload including after restart.
8. Simulate 409/503 and booking PAID write failure: no fake PAID UI; reconcile/retry.
9. Print invoice snapshot; reopen booking and invoice lists to verify PAID.
10. Check WPF dialog sizing, fonts and keyboard interaction on Windows.

## Verification performed here

39 Python static checks executed successfully (including 2 new Billing checks). Two older checks updated to reflect the newly enabled Billing and new component dimensions; other assertions retained. .NET SDK not installed in the review environment; C# smoke test, WPF build/render, actual API compatibility, and end-to-end server tests have not been executed. See `BILLING_STATIC_TEST_RESULTS.txt`.

## Invoice List và QR thanh toán

WPF hỗ trợ trường tùy chọn `paymentQrBase64` trong từng dòng của `GET /api/invoices` và trong `GET /api/invoices/{id}`. Đây là quy ước tích hợp đề xuất, chưa được xác nhận trên BE. Giá trị là ảnh PNG Base64 hoặc data URI PNG, tối đa 2 triệu ký tự, mỗi chiều tối đa 2048 px. BE chịu trách nhiệm tạo mã cho đúng hóa đơn và số tiền sau giảm giá.

View QR chỉ bật khi hóa đơn UNPAID có số tiền dương, có ảnh và không có giao dịch chờ đối soát. Khi mở, WPF tải lại chi tiết, kiểm tra booking, số tiền và dùng ảnh mới nhất. Xem QR không ghi nhận thanh toán. Apply Discount chỉ dành cho manager.
