# REFACTOR_NOTES.md: OrderController (Day 1, Task 4)

Target: `OrdersApi/OrderController.cs`, a single `POST /api/orders` lambda of roughly 300 lines, plus the entities, DbContext and request classes in the same file. The original is committed unchanged before any refactor.

## Evidence from running the original

| Request | Result | What it proves |
|---|---|---|
| `customerId: 1`, quantity 2, available 5 | `201 Created`, anonymous JSON body | Happy path works, but the response shape is an untyped `object` |
| `customerId: 999` | `500`, `NullReferenceException` at `OrderController.cs:line 125`, stack trace and request headers returned as plain text | Null dereference on a missing customer, and internals leak to the client |
| quantity 6, availableQuantity 5 | `201 Created`, order 2 saved with quantity 6 | Off-by-one in the stock check |

The compiler also warned about it: `CS8602` at line 125, column 35.

## Smells

| # | Smell | Where | Consequence | Intended fix |
|---|---|---|---|---|
| 1 | Null dereference: `customer!.Email.Trim()` with no null check | Right after the customer lookup (line 125) | Unknown customer returns a 500 and a stack trace instead of a 404. `Email` is also nullable, so a customer with no email crashes too. | Check for null and return `NotFound`. Make `Email` non-nullable or guard it. |
| 2 | Four empty `catch { }` blocks | Customer lookup, existing orders query, `SaveChanges`, saved-item count | Real database errors vanish. The code carries on with null or empty data and fails later, far from the cause. | Remove the `try` where there is nothing to handle. Where needed, catch a specific exception such as `DbUpdateException`, log it and rethrow. |
| 3 | A failed `SaveChanges` is swallowed but the response still says success | Save block and the final response | Client gets `201` with "The order request was accepted" and an `orderId` of 0 for an order that was never stored. Silent data loss. | Let the failure propagate to the exception middleware (a 500 ProblemDetails), or return 409 for a known conflict. Never return 201 unless the save succeeded. |
| 4 | Synchronous EF calls in an `async` lambda: `FirstOrDefault`, `ToList`, `SaveChanges` | Throughout | Blocks a thread-pool thread for every request. Hurts throughput under load, and the `async` keyword is misleading. | `FirstOrDefaultAsync`, `ToListAsync`, `SaveChangesAsync`, async end to end. |
| 5 | No `CancellationToken` anywhere | Whole action | If the client disconnects, the queries and the save keep running and waste work. | Accept a `CancellationToken` in the endpoint and pass it through service and repository to every EF call. |
| 6 | Returns `Task<object>` with anonymous types, and sets the status code by mutating `HttpContext.Response` | Every return | No compile-time contract, impossible to document or test cleanly, and the status code and body can disagree. | Typed results, e.g. `Results<Created<OrderResponse>, ValidationProblem, NotFound, Conflict>`, with response records. |
| 7 | Off-by-one on item count: `Count > 10 + 1` | Validation | The message says "no more than ten" but 11 items are accepted. | Name the limit as a constant `MaxItemsPerOrder = 10` and use `> MaxItemsPerOrder`. |
| 8 | Off-by-one on stock: `Quantity > AvailableQuantity + 1` | Per-item validation | Ordering 6 when 5 are available is accepted (proved with curl). Overselling by one unit on every line. | `Quantity > AvailableQuantity`. |
| 9 | The client supplies `UnitPrice` and `AvailableQuantity` and the server trusts them | `OrderLineRequest` and the item loop | A caller can set any price, even 0, and any stock level, so both checks can be bypassed. | Look up price and stock server-side from a product or inventory source. At minimum, document it as a known gap in this exercise. |
| 10 | Loads every order of the customer just to count the pending ones | Existing orders query | Grows with order history: more memory, more data over the wire, slower every request. | One query: `CountAsync(o => o.CustomerId == id && o.Status == Pending, ct)`. |
| 11 | Check-then-act on the pending-order limit, with no transaction | Pending count (limit 5) and save | Two concurrent requests can both pass the check and exceed the limit. | Do the check and the insert in one transaction, or enforce the rule in the database. |
| 12 | Validation is a long chain of `if`s that returns a custom anonymous error object | First half of the lambda | Repeats the same message once per bad item with no field names. Not the standard `ValidationProblemDetails`, so clients can't handle it generically. | A separate validator that returns a field-to-messages dictionary, and `Results.ValidationProblem(...)`. |
| 13 | Magic numbers and strings | `10`, `50`, `100000`, `250`, `5`, `100m`, `"USD"`, `-5`, `"SAVE"`, `"FREESHIP"` | Rules are hidden in the code, impossible to change safely, and easy to get wrong (see #7). | Named constants, or an options class bound from configuration. |
| 14 | Fragile coupon logic | Coupon block | `StartsWith("SAVE")` is culture-sensitive and matches junk like `SAVEXYZ`. `FREESHIP` subtracts `request.ShippingAmount` (the raw, unclamped value) after shipping was already zeroed, so a negative shipping amount would raise the total. | Move coupons into a small pricing component with explicit rules, using ordinal comparison and the clamped shipping value. |
| 15 | Inconsistent rounding | Item prices use `ToEven`, discount, tax and total use `AwayFromZero`, and `LineTotal` isn't rounded | Totals can differ by a cent from what a customer expects. Hard to reason about. | One rounding policy in one place (a pricing method or helper). |
| 16 | Inputs silently "fixed" instead of rejected | Tax rate clamped to 0 to 1, negative shipping set to 0, negative total set to 0 | A bad request succeeds with different numbers than the caller sent, hiding client bugs. | Validate and return 400. |
| 17 | Business rules, EF access, validation and HTTP shaping all in one place (a god method) | The whole lambda | Can't unit test any rule without a database and an HTTP request. One change risks everything. | Split into endpoint, `IOrderService`, `IOrderRepository`, each registered with DI. |
| 18 | `await Task.Yield()` and a second query for `savedItemCount` | Just before the response | The `Task.Yield()` does nothing useful and only makes the method look asynchronous. The extra query repeats data already in memory and adds a database round trip. | Delete both. Use `order.Items.Count`. |
| 19 | HTTP details stored on the order: IP address, user agent, request path | Order mapping | Request concerns leak into the domain, and the IP is personal data being stored without a reason. | Drop these fields, or move them to an audit or logging concern. |
| 20 | Entities, DbContext, request classes and endpoint in one file, mutable setters everywhere, and no tests | Whole file | Hard to navigate, anything can modify anything, and nothing proves it works. | Separate folders (Domain, Contracts, Services, Repositories), request and response records, and tests (see below). |

Also noted: no logging at all (no `ILogger`), and no exception middleware, so unhandled errors leak stack traces.

## Refactor plan

```
OrdersApi/
  Program.cs
  Endpoints/OrderEndpoints.cs      thin: map request, call service, return typed result
  Services/IOrderService.cs, OrderService.cs        business rules, pricing, validation
  Repositories/IOrderRepository.cs, OrderRepository.cs   EF Core only, async with ct
  Contracts/                       CreateOrderRequest, OrderResponse (records)
  Domain/                          Order, OrderItem, Customer, OrderStatus
  Data/OrderDbContext.cs
```

- All three layers registered as scoped.
- `ILogger<T>` in the service and repository, plus exception middleware returning `ProblemDetails`.
- Specific catches only (`DbUpdateException`): log and rethrow.

## Tests (must fail on the original, pass after)

Unit tests (service, with a fake repository):
1. Rejects stock above available (quantity 6 vs 5). The original accepts it.
2. Rejects an 11th item. The original accepts it.
3. Missing customer produces a not-found result, not an exception. The original throws `NullReferenceException`.

Integration test (`WebApplicationFactory`):
4. `POST /api/orders` with `customerId: 999` returns `404`. The original returns `500`.