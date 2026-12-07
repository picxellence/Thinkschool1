# TEST_EVIDENCE.md: OrderController refactor (Day 1, Task 4)

The task asks for tests that fail on the original and pass after the refactor.

**How this was shown.** The unit tests target `OrderService`, which does not exist in the original code, so they cannot be compiled against it. For the original I therefore use two kinds of evidence: real `curl` responses captured from the running original (commit `5e1913c`), and the exact lines of code that cause each behaviour. The refactor is verified by the real `dotnet test` run below. I did not run the test project against the original checkout.

## Summary

| # | Test | Original behaviour | Refactored behaviour | Evidence on the original |
|---|---|---|---|---|
| 1 | Integration: `POST /api/orders` with unknown customer returns 404 | **500** `NullReferenceException` at `OrderController.cs:line 125` | **404** `application/problem+json` | curl output (A below) |
| 2 | Unit: rejects quantity above available stock | **201 Created**, order saved with quantity 6 vs 5 available | **400** validation error on `items[0].quantity` | curl output (B below) |
| 3 | Unit: rejects an eleventh item | 11 items accepted (the limit was `Count > 10 + 1`) | Rejected (`Count > MaxItems`, 10) | code reading, not run |
| 4 | Unit: missing customer returns a not-found result instead of throwing | Throws `NullReferenceException` (`customer!.Email`) | Returns `OrderError.CustomerNotFound` | same crash as test 1 |

Tests 1, 2 and 4 are backed by real responses from the original. Test 3 is based on reading the code (`request.Items.Count > 10 + 1`), and I did not send an 11-item request to the original.

## A. Original: unknown customer (500)

```
curl -i -X POST http://localhost:5092/api/orders -H "Content-Type: application/json" -d '{"customerId":999,"items":[{"sku":"a1","name":"Pen","quantity":2,"availableQuantity":5,"unitPrice":3.5}],"shippingAddress":{"line1":"1 Main","city":"Pune","postalCode":"411001"}}'
```

```
HTTP/1.1 500 Internal Server Error
Content-Type: text/plain; charset=utf-8

System.NullReferenceException: Object reference not set to an instance of an object.
   at OrderController.<>c.<<MapOrderEndpoints>b__0_0>d.MoveNext() in .../OrdersApi/OrderController.cs:line 125
```

The stack trace and request headers were also returned to the caller. The compiler had warned about the same line: `CS8602` at `(125,35)`.

## B. Original: quantity above stock (201, should be 400)

```
curl -i -X POST http://localhost:5092/api/orders -H "Content-Type: application/json" -d '{"customerId":1,"items":[{"sku":"a1","name":"Pen","quantity":6,"availableQuantity":5,"unitPrice":3.5}],"shippingAddress":{"line1":"1 Main","city":"Pune","postalCode":"411001"}}'
```

```
HTTP/1.1 201 Created
Location: /api/orders/2

{"success":true,"message":"The order was created.","orderId":2,...,"itemSummaries":[{"sku":"A1","name":"Pen","quantity":6,...}],...}
```

Cause: `item.Quantity > item.AvailableQuantity + 1` in the validation block.

## C. Refactored: same three requests

| Request | Result |
|---|---|
| Customer 1, quantity 2, available 5 | `201 Created`, typed `OrderResponse` |
| Customer 999 | `404 Not Found`, `application/problem+json` |
| Customer 1, quantity 6, available 5 | `400 Bad Request`, `"errors":{"items[0].quantity":["Exceeds available stock."]}` |

## D. Refactored: `dotnet test`

```
Test summary: total: 4, failed: 0, succeeded: 4, skipped: 0, duration: 2.6s
Build succeeded in 6.0s
```

The integration test (`WebApplicationFactory`) uses a temporary SQLite database. Its log shows the service rejecting the request with `Order rejected: customer 999 not found`.

## Why each fix works

- **Test 1 and 4:** the service checks for a missing customer and returns `CustomerNotFound`, and the endpoint maps it to `TypedResults.NotFound()`.
- **Test 2:** the validator compares `Quantity > AvailableQuantity` with no `+ 1`.
- **Test 3:** the item limit is the named constant `OrderRules.MaxItems = 10`, and the check is `Count > MaxItems`.
