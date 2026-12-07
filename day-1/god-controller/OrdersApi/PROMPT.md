Write a deliberately bad OrderController.cs for an ASP.NET Core 10 minimal API,
about 300 lines. Requirements for the bad code:
- One giant POST /api/orders action mixing business logic, EF Core data access,
  validation and HTTP response shaping inline
- Four empty catch { } blocks that swallow exceptions
- Synchronous EF calls (SaveChanges, ToList, FirstOrDefault) inside an async action
- Returns object instead of typed responses
- No tests
- A couple of subtle bugs: one off-by-one error and one possible null dereference
Include the Order/OrderItem/Customer entities and a DbContext so it compiles.
Do not add comments that point out the problems.