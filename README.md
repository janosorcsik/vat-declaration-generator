# Hungarian VAT Declaration Generator

A web application for uploading invoice CSV files, calculating VAT totals grouped by Hungarian VAT categories, and exporting the results as a PDF report.

## Architecture

```
┌─────────────────────┐        REST API        ┌──────────────────────────┐
│   React Frontend    │ ─────────────────────► │  .NET 9 Minimal Web API  │
│   (Vite + TS)       │ ◄─────────────────────  │  (stateless, no DB)      │
│   Port 3000         │                         │  Port 8080               │
└─────────────────────┘                         └──────────────────────────┘
```

- **Backend** — .NET 9 Minimal API: validates and parses the CSV, calculates VAT amounts, returns a grouped report
- **Frontend** — React 18 + Vite + TypeScript: file upload UI, report table, client-side PDF export via jsPDF
- **No persistence** — files are processed in-memory only; nothing is stored on disk or in a database

## Prerequisites

| Tool | Minimum version |
|---|---|
| Docker | 24+ |
| Docker Compose | v2 (bundled with Docker Desktop) |

For local development without Docker:

| Tool | Version |
|---|---|
| .NET SDK | 9.0 |
| Node.js | 22+ |

---

## Running with Docker Compose

This is the recommended way to run the full application.

```bash
docker compose up --build
```

| Service | URL |
|---|---|
| Frontend | http://localhost:3000 |
| Backend API | http://localhost:8080 |
| Health check | http://localhost:8080/health |

To stop the application:

```bash
docker compose down
```

---

## Running locally (development)

### Backend

```bash
cd backend/VatDeclaration.Api
dotnet run
```

The API starts on `http://localhost:8080`.

### Frontend

```bash
cd frontend
npm install
npm run dev
```

The app starts on `http://localhost:5173`. The Vite dev server proxies `/api` requests to `http://localhost:8080` automatically, so no extra configuration is needed.

---

## CSV File Format

The application accepts `.csv` files with the following structure:

```
InvoiceNumber,NetAmount,VATRate
INV-2024-001,100000,27
INV-2024-002,50000,5
INV-2024-003,20000,0
```

| Column | Type | Rules |
|---|---|---|
| `InvoiceNumber` | string | Required, must be unique within the file |
| `NetAmount` | decimal | Must be greater than zero |
| `VATRate` | integer | Must be one of: `0`, `5`, `18`, `27` |

**Constraints:**
- File must have a `.csv` extension
- MIME type must be `text/csv`
- Maximum file size: **5 MB**

---

## API Reference

### `POST /api/upload`

Upload a CSV file for processing.

**Request:** `multipart/form-data` with a single field named `file`.

**Responses:**

| Status | Meaning |
|---|---|
| `200 OK` | File is valid; returns the VAT report |
| `400 Bad Request` | Invalid file (wrong type, too large, wrong headers, unparseable) |
| `422 Unprocessable Entity` | File parsed successfully but contains business rule violations |
| `500 Internal Server Error` | Unexpected server error |

**200 Response body:**

```json
{
  "groups": [
    { "vatRate": 0,  "totalNet": 20000,  "totalVat": 0,     "totalGross": 20000  },
    { "vatRate": 5,  "totalNet": 50000,  "totalVat": 2500,  "totalGross": 52500  },
    { "vatRate": 27, "totalNet": 100000, "totalVat": 27000, "totalGross": 127000 }
  ],
  "totals": {
    "totalNet": 170000,
    "totalVat": 29500,
    "totalGross": 199500
  }
}
```

**422 Response body (ProblemDetails):**

```json
{
  "title": "Validation failed",
  "status": 422,
  "detail": "One or more rows failed business validation.",
  "errors": [
    { "row": 3, "field": "InvoiceNumber", "message": "Duplicate invoice number 'INV-001'." },
    { "row": 5, "field": "VATRate",       "message": "VATRate '13' is not a valid Hungarian VAT rate." }
  ]
}
```

---

## Testing with sample files

The `test_files/` directory contains ready-made CSV files for manual testing:

### Valid files — expect `200 OK`

| File | Description |
|---|---|
| `valid_mixed_vat_rates.csv` | All four VAT rates (0%, 5%, 18%, 27%) in one file |
| `valid_single_vat_rate.csv` | Only 27% invoices — single group in output |
| `valid_exempt_only.csv` | Only 0% exempt invoices |
| `valid_decimal_amounts.csv` | Decimal `NetAmount` values |

### Invalid files — expect `400` or `422`

| File | Expected error |
|---|---|
| `invalid_duplicate_invoice_numbers.csv` | `422` — duplicate `InvoiceNumber` values |
| `invalid_wrong_vat_rates.csv` | `422` — VAT rates 13% and 25% are not valid |
| `invalid_negative_and_zero_amounts.csv` | `422` — negative and zero `NetAmount` |
| `invalid_missing_fields.csv` | `422` — empty required fields |
| `invalid_wrong_headers.csv` | `400` — column names do not match expected headers |
| `invalid_mixed_errors.csv` | `422` — multiple error types combined |

### Using curl

```bash
# Valid upload
curl -X POST http://localhost:8080/api/upload \
  -F "file=@test_files/valid_mixed_vat_rates.csv;type=text/csv"

# Invalid upload — expect 422
curl -X POST http://localhost:8080/api/upload \
  -F "file=@test_files/invalid_mixed_errors.csv;type=text/csv"
```

### Using the UI

1. Open http://localhost:3000
2. Drag and drop or click to browse to one of the files in `test_files/`
3. On success: the VAT report table is displayed and a **Download PDF** button appears
4. On error: per-row validation errors are shown so you can fix the specific rows

---

## Project structure

```
vat-declaration-generator/
├── docker-compose.yml
├── test_files/               # Sample CSV files for testing
├── backend/
│   ├── Dockerfile
│   └── VatDeclaration.Api/
│       ├── Endpoints/        # HTTP endpoint definitions
│       ├── Models/           # Request/response models
│       ├── Services/         # CSV parser, VAT calculator
│       └── Validation/       # Validation rules and error types
└── frontend/
    ├── Dockerfile
    ├── nginx.conf
    └── src/
        ├── components/       # FileUpload, ReportTable, DownloadPdfButton
        ├── services/         # API client
        ├── types/            # TypeScript interfaces
        └── utils/            # PDF export helper
```
