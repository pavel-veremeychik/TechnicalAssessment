# Order Processor - Refactoring

This is a refactor of the legacy `OrderProcessor.DoProcess` into something I'd
be comfortable maintaining: a small, layered service on .NET 10 (Minimal API +
Dapper). The original method did everything in one place DB access, payment
calls, e-mailing, string-built SQL so most of the work here was pulling those
responsibilities apart and closing the security holes.

## running it

```bash
cd TechnicalAssessment
dotnet run
```

It listens on `http://localhost:5099` and, in Development, opens the Scalar API
reference at `/scalar/v1` - the quickest way to poke at the endpoints from the
browser, no curl or Postman needed. I picked 5099 on purpose: on macOS the
default 5000 is taken by the AirPlay Receiver, which silently returns 403 and
makes the app look broken.

Endpoints:

| Method | Path | Purpose |
|--------|------|---------|
| `POST` | `/orders` | Process an order |
| `GET`  | `/customers/{customerId}/orders` | Order history for a customer |
| `POST` | `/mock/payments/credit-card/charge` | Mock payment provider |
| `POST` | `/mock/payments/paypal/charge` | Mock payment provider (amounts > 10000 → declined) |
| `GET`  | `/scalar/v1` | API reference UI (Development only) |
| `GET`  | `/openapi/v1.json` | OpenAPI document (Development only) |

A heads-up on the database: I didn't ship a SQL Server instance or a schema, so
the two DB-backed endpoints (`POST /orders` and the order history) will fail to
connect and surface an error - in Development you'll see the framework's
exception page, in Production a `ProblemDetails` 500. That's expected without a
database; the brief asks for transactions, parameterised queries and no
hard-coded credentials, not for a running server. The mock payment endpoints and
request validation work fully on their own.


## What was wrong, and what I did about it

| Problem | Fix |
|------------------------|-----|
| **SQL injection** - string concatenation (`"... WHERE Name = '" + item + "'"`) | Parameterised queries via Dapper (`@Names`, `@CustomerId`) |
| **Hard-coded secrets** - connection string, SMTP password, payment credentials in code | Moved to `appsettings` + `IOptions<>`; the SMTP password is left empty and meant to come from user-secrets / env in a real deployment |
| **God class** - one method handled the entire flow | Split into repositories, payment strategies, a notifier, and an `OrderService` orchestrator |
| **No DI / tight coupling** - `new SqlConnection`, `new WebClient`, `new SmtpClient` | Everything goes through interfaces and the DI container |
| **Resource leaks** - connections not disposed on exceptions | `using` everywhere; `IHttpClientFactory` instead of `new WebClient()` |
| **`double` for money** | `decimal` |
| **Synchronous, blocking calls** | `async/await` + `CancellationToken` threaded through every layer |
| **Status parsed from a string** (`pAyMeNtReSuLt.Contains("success")`) | A typed `PaymentOutcome` |
| **Magic strings** - `"CreditCard"`, status literals | `enum PaymentMethod` / `OrderStatus` |
| **Poor naming** - `i`, `disc`, `c_email`, `rEdAdEr` | Meaningful names |
| **Swallowed exceptions** - `catch` with `Console.WriteLine` | Structured logging + a transaction that rolls back |
| **Unhandled exceptions leak to the client** | A global `IExceptionHandler` logs the error and returns an RFC 7807 `ProblemDetails` 500 (in Development the framework's exception page still shows the full stack, which is what you want while debugging) |
| **N+1** - a price query per item inside a loop | A single batched query (`WHERE Name IN @Names`) |
| **No transactions** | Order persistence wrapped in an `IDbTransaction` (commit/rollback) |

## How this maps to the brief

- **Strategy Pattern** (bonus) - `IPaymentStrategy` with three implementations and a resolver
- **Dependency Injection** - the whole graph is wired in `Program.cs`
- **Validation** - FluentValidation (`ProcessOrderRequestValidator`)
- **Logging (wide)** - `OrderService` emits a single canonical line per operation
  with the full context (CustomerId, PaymentMethod, Outcome, PaymentStatus,
  EmailSent, DurationMs), on top of a `BeginScope`
- **Error handling** - `Result<T>` for expected outcomes (validation, unknown
  products, declined payments) mapped to the right HTTP status codes, with
  exceptions reserved for genuinely exceptional cases and caught by a global
  `IExceptionHandler` that returns `ProblemDetails`
- **DB Transactions** - `OrderRepository.CreateAsync` runs inside a transaction
- **No hard-coded secrets / magic strings / magic numbers** - config + enums
- **Interface segregation** - small, focused interfaces (`IProductRepository`,
  `IOrderRepository`, `IOrderNotifier`, `IPaymentStrategy`)
- **Developer experience** - built-in OpenAPI (`AddOpenApi`/`MapOpenApi`) with a
  Scalar UI on top, so the API is discoverable and testable from the browser;
  both are gated to Development

## Project layout

```
Domain/         Entities and enums
Contracts/      Request/response DTOs
Common/         Result<T>
Options/        Strongly-typed configuration
Data/           Dapper repositories + connection factory
Payments/       Strategy Pattern for payment methods
Notifications/  E-mail sending (kept out of the orchestration)
Services/       OrderService - the orchestrator
Endpoints/      Minimal API: real + mock
Validation/     FluentValidation
```

## What I'd do next

- **Idempotency / payment compensation.** Right now, if the charge succeeds but
  the order insert fails, the money is effectively stranded. The honest answer
  is that a production system needs an outbox/saga or an idempotency key here;
  I left the transaction + rollback in place but didn't build the compensation.
- **DB schema/migrations.** The DDL for `Orders`/`Products` is out of scope, so
  there are no migrations in the repo.
- **Tests.** `Program` is marked `partial` so it can be hosted with
  `WebApplicationFactory` for integration tests, and `OrderService` is trivial to
  unit test thanks to the DI seams - I just didn't include a test project here.
- **Resilience.** Retries (e.g. Polly) on the payment HTTP calls would be the
  natural next step.
