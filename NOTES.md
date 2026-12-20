# Notes

## Running it

```
dotnet run --project 1.InvoiceConnector.WindowsService
```

To reset `data/accounting.db` to only the sample data:

```
dotnet run db/reset-database.cs
```

## Tests

```
dotnet test 5.InvoiceConnector.KeyTests
```

`KeyTests` covers only the most important scenarios, the ones where a mistake would cost the most. It is not a complete test suite: in a real project there would be more tests, including unit tests for each part.

## .NET target

I chose .NET 10 because it is the current LTS release. It also has everything needed for a Windows Service built in: the generic host, `BackgroundService`, `AddWindowsService`, dependency injection, configuration and logging.

## Windows Service

- The program uses the .NET generic host with `AddWindowsService`. When Windows starts it as a service, Windows can stop it cleanly and it logs to the Event Log. Started any other way (`dotnet run`, a debugger), it is a normal console program, which is how it runs and is debugged locally.
- `QueueWorker` listens to the queue on its own thread for as long as the service runs. If listening fails, it tries again after 10 seconds. When the service stops, it waits for the message being processed to finish.
- `Connector:DatabasePath` is only set in `appsettings.Development.json`. In production it must be configured: the service refuses to start if it is missing or the file doesn't exist, instead of letting SQLite silently create an empty database.

## Legacy SDK

- Every `CreateInvoice` call runs on one dedicated STA thread, one at a time, as the SDK requires.
- Only error `0x80040201` is retried: 4 attempts, with 200/400/800 ms in between. The mock throws it with the message "Simulated transient failure in legacy accounting engine." I'm assuming a transient failure means nothing was saved, so trying again is safe. Any other error might mean the invoice was saved, so it is not retried.

## Delivery rules

| Situation                                     | Response                               | Message                    |
| --------------------------------------------- | -------------------------------------- | -------------------------- |
| Wrong request (e.g. an invoice with no lines) | `success: false` with an error         | Finished                   |
| Invalid JSON or no `correlationId`            | None (nobody to answer)                | Finished                   |
| Read failed, or SDK still failing temporarily | None yet                               | Deliver again              |
| Write failed in an unknown way                | "may or may not have been carried out" | Finished, **not repeated** |
| Publishing the response failed                | None yet                               | Deliver again              |

An unknown write failure is never repeated: a missing invoice can be recreated, but a duplicate invoice is worse. A message delivered twice creates one invoice, because `IdempotencyGuard` remembers the invoice id per `correlationId`.

## Assumptions

- `data/accounting.db` is created from `db/schema.sql`, plus the sample data in `db/seed.sql` (a customer and two invoices written directly to test the reads, as `schema.sql` suggests).
- An unknown status (e.g. `POSTD`) returns an error instead of an empty list.
- `customer` is `null` when the customer doesn't exist (SQLite doesn't enforce foreign keys).
- Validation only catches obvious mistakes. Negative quantities and prices are allowed (discounts, corrections); the SDK decides the rest.

## Known limits

- **Idempotency is in memory**: lost on restart, not shared between instances. In production it would be stored durably.
- **Reusing a `correlationId`** for a different invoice returns the first invoice's id.
- **`GetInvoices` has no paging**, so a large response could exceed the queue's message size and be redelivered forever.
- **No dead-letter queue**: the real queue should limit deliveries.
- **One message at a time.** With SQS, reads could run in parallel.
