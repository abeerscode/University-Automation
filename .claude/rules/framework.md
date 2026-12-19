---
paths:
  - "src/Library/UA.Framework/**"
---
# Rules for UA.Framework

- UA.Framework references no other UA project and no ASP.NET Core or EF Core package. Keep it that way.
- Only cross-cutting types belong here: `Time/IClock` and `DhakaClock`, `Exceptions/`,
  `Security/ICurrentUser`, `Roles`, `Permissions`, `Constants/ModuleCodes`, `Options/`, `Common/`
  (paged results, small helpers).
- `DhakaClock` is the only code allowed to read the system clock (ADR-0008).
- No module-specific business types here; those belong in UA.Facade.
