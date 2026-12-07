# AI_REFLECTION.md: Day 1, Task 5
 
Status: Round 2 (Copilot) is done. Round 1 (Claude Code) and the Claude half of this reflection are pending, because my Claude Code access has not been provisioned yet. I will complete them on this branch once I can run `claude`.
 
## Copilot (Round 2)
 
**What it saved me.** For `// Test: validation rejects orders with negative quantity` it wrote a working test in a couple of seconds. It reused my existing helpers (`Service`, `Ada`, `Request`, `Line`) and called `CreateAsync` correctly, so I only had to read it, not rewrite it.
 
**Where it was subtly wrong.**
 
- **Negative quantity:** correct, but the assertion only checked that the key `items[0].quantity` existed. That key is also used for the "exceeds available stock" error, so the test could pass for the wrong reason. I tightened it to check the message "greater than zero".
- **SAVE coupon:** the suggestion built a request and never called the service or asserted anything, so it tested nothing. It also passed 12 arguments to a record with 11 parameters, and put `"SAVE"` in the currency slot instead of the coupon slot, so it would not have compiled. With quantity 1 the subtotal (3.50) is below the 5 discount, so my `Math.Max(0, ...)` clamp would have hidden the rule anyway. I used quantity 2 and asserted a total of 2.00.
- **FREESHIP coupon:** this one compiled and asserted shipping is 0, but the request already had shipping 0. The test would pass even if the rule did nothing. I changed the shipping amount to 4 and also asserted the total of 7.00.
 
**Lesson.** A green test proves nothing until I have seen it fail. [Add one line here only if you actually commented out a rule and watched a test fail, for example which line you commented and what the test reported.]
 
## Claude Code (Round 1)
 
Pending: access not provisioned yet. To be written after I run it. This section will cover:
 
- What Claude got right in the strategy-pattern refactor of the coupon logic in `OrderService.Build()`.
- Where I would have caught a bug in its diff, and what I pushed back on if it over-engineered.
- Whether all 7 tests still passed after the refactor.
 
## 2 AM IST in production, which tool first?
 
Pending until I have used both tools on real work. I will answer with a reason tied to what I saw in the diffs and tests above, not a general preference.
 
