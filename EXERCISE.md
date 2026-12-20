# Technical Exercise

## Context

At Chift, we connect to on-premise systems that predate REST APIs. Reads
typically go straight against the local database; writes go through a vendor-supplied
COM/ActiveX SDK because the database isn't safe to write to directly. All of this runs inside a
Windows Service that picks up work from a message queue (SQS in production).

This exercise simulates that shape. You're given:

- `Shared/` — a .NET Standard 2.0 project containing `ILegacyAccountingConnector`,
  `IQueueListener`, `IResponsePublisher`, and the associated models. This is the SDK
  boundary you work against. Don't modify it.
- `lib/Chift.Exercise.Mocks.dll` — a compiled mock implementation of the above
  (`MockLegacyAccountingConnector`, `FakeQueueListener`). Treat it as a black box;
  you don't need its source to complete the exercise.
- `db/schema.sql` — table definitions only, no data.

There's no starter solution or `.csproj` — setting up the project (target framework,
references, entry point) is part of the exercise. See "Getting started" below for what's
expected to wire together, and pick whatever .NET target makes sense to you (more on
that under "What to build").

**Format:** Submit your solution as a zipped project (or git repo), plus a short
`NOTES.md` explaining any decisions or assumptions you made.

---

## The schema

```sql
CREATE TABLE CUSTOMERS (
    CUSTOMER_ID     INT PRIMARY KEY,
    CUSTOMER_CODE   NVARCHAR(20) NOT NULL,
    CUSTOMER_NAME   NVARCHAR(200) NOT NULL
);

CREATE TABLE INVOICES (
    INVOICE_ID      INT PRIMARY KEY,
    INVOICE_NUMBER  NVARCHAR(30) NOT NULL,
    CUSTOMER_ID     INT NULL,
    INVOICE_DATE    DATETIME NOT NULL,
    STATUS          NVARCHAR(20) NOT NULL, -- 'DRAFT', 'POSTED', 'CANCELLED'
    TOTAL_EXCL_TAX  DECIMAL(18,2) NOT NULL,
    TOTAL_INCL_TAX  DECIMAL(18,2) NOT NULL
);

CREATE TABLE INVOICE_LINES (
    LINE_ID         INT PRIMARY KEY,
    INVOICE_ID      INT NOT NULL,
    DESCRIPTION     NVARCHAR(200) NOT NULL,
    QUANTITY        DECIMAL(18,4) NOT NULL,
    UNIT_PRICE      DECIMAL(18,2) NOT NULL,
    VAT_RATE        DECIMAL(5,2) NOT NULL
);
```

The database is created from this schema with no seed data — empty tables until you
populate them yourself (e.g. via the `CreateInvoice` path).

---

## Getting started

`Chift.Exercise.Mocks.dll` exposes a `MockLegacyAccountingConnector` and a
`FakeQueueListener`, both implementing the interfaces in `Shared`. Roughly, the pieces fit
together something like this — treat this as illustrative of the wiring, not as code to
copy verbatim or as the intended final structure of your solution:

```csharp
// illustrative only
var connector = new MockLegacyAccountingConnector(pathToSqliteDb);
var queue = new FakeQueueListener(); // implements both IQueueListener and IResponsePublisher

queue.Listen(message =>
{
    // your dispatch/handling logic goes here — decide what gets built around this
    return true; // or false, depending on how you want this message redelivered
});
```

`IResponsePublisher` is how a read's result actually gets returned — see the message
shapes below for the `correlationId` each message carries for that purpose.

Each message type's expected request and response JSON is below. You're free to handle
these however you like internally (DTOs, dictionaries, dynamic, whatever) — this is the
wire contract, not an implementation requirement.

**GetInvoices**
```json
// request
{ "type": "GetInvoices", "correlationId": "r1", "from": "2026-01-01", "to": "2026-06-30", "status": "POSTED" }

// response (published via IResponsePublisher)
{
  "correlationId": "r1",
  "invoices": [
    {
      "id": 42,
      "number": "INV-1A2B3C4D",
      "customer": { "id": 7, "code": "C-007", "name": "Acme Corp" },
      "date": "2026-03-15",
      "status": "POSTED",
      "totalExclTax": 300.00,
      "totalInclTax": 363.00,
      "lines": [
        { "description": "Consulting", "quantity": 2, "unitPrice": 150.00, "vatRate": 21 }
      ]
    }
  ]
}
```

**GetInvoiceById**
```json
// request
{ "type": "GetInvoiceById", "correlationId": "r2", "invoiceId": 42 }

// response - found
{ "correlationId": "r2", "found": true, "invoice": { "id": 42, "number": "INV-1A2B3C4D", "customer": null, "date": "2026-03-15", "status": "POSTED", "totalExclTax": 300.00, "totalInclTax": 363.00, "lines": [ { "description": "Consulting", "quantity": 2, "unitPrice": 150.00, "vatRate": 21 } ] } }

// response - not found
{ "correlationId": "r2", "found": false, "invoice": null }
```

**CreateInvoice**
```json
// request
{
  "type": "CreateInvoice",
  "correlationId": "w1",
  "customerId": 7,
  "invoiceDate": "2026-06-01",
  "lines": [
    { "description": "Consulting", "quantity": 2, "unitPrice": 150.00, "vatRate": 21 },
    { "description": "Travel expenses", "quantity": 1, "unitPrice": 45.50, "vatRate": 21 }
  ]
}

// response - success
{ "correlationId": "w1", "success": true, "invoiceId": 101 }

// response - rejected
{ "correlationId": "w1", "success": false, "error": "Invoice must have at least one line." }
```

`customerId` is nullable on `CreateInvoice` (cash/walk-in sales — see the schema). A
request can have one or more `lines`; each line carries its own `description`,
`quantity`, `unitPrice`, and `vatRate` — there's no invoice-level VAT rate, it's
per-line.

---

## What to build

Implement three operations, wired up to the queue listener:

1. **Get invoices** — list invoices matching an optional date range and optional status, each
   with its customer and its lines.
2. **Get invoice by id** — a single invoice with its customer and lines.
3. **Create invoice** — accept a request from the queue, create the invoice via the legacy
   connector, and return its assigned ID.
4. **Host it as a Windows Service.** This needs to run unattended in production,
   continuously consuming from a live queue for long stretches of time without a human
   watching it — not as a console app that runs once and exits. Part of the exercise is
   setting up the project itself (solution, `.csproj`, target framework) with that end
   state in mind, not just writing the three operations above in isolation. You don't
   need to write an installer or actually install it on a machine; we just need to be
   able to build it and see that it's structured as a real service, and run/debug it
   locally somehow (your choice how).

Constraints:

- All reads must go through `connector.OpenConnection()`. All writes must go through
  `connector.CreateInvoice(...)`. Don't bypass the interface.
- The mock connector enforces some real-world constraints from the legacy SDKs it's modeled on.
  If you violate them, calls will fail — that's intentional, not a bug in the mock.
- The queue listener should keep running even if an individual message fails or is malformed.

That's intentionally most of the spec. Use your judgment on data shapes, query structure,
threading, and error handling — we want to see how you'd actually approach this, not how well
you can follow a checklist. Document your reasoning for any non-obvious decision in `NOTES.md`,
including how you approached the Windows Service piece and why you chose the .NET target you
did for it.

---