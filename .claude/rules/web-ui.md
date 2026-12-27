---
paths:
  - "src/Presentation/**"
---
# Rules for UA.Web.UI

- Read `docs/requirements/ui.md` before creating or changing a page, and follow every requirement that applies to it.
  Build pages from the shared layouts and parts (UI-67); never make a page's own version of a table, filter line,
  label, number box, empty list or confirmation.
- No `style="..."` attributes and no `<style>` blocks in `.cshtml` (UI-65). CSS goes in `wwwroot/css/theme.css`,
  `layout.css`, `components.css` or `print.css`; colour values only in `theme.css` (UI-66).
- Controllers call Facade interfaces only (`UA.Facade.Interface.*`). Never use `UniversityAutomationDbContext`,
  repositories, or anything from `UA.DataAccess` or `UA.Entities`. The architecture check fails the build otherwise.
- Area per module (ADR-0006): `Areas/<Area>/Controllers|Views|Models`. Public website controllers live in the
  root `Controllers/` and carry `[AllowAnonymous]`.
- Every other controller has `[Area("...")]` and `[Authorize(Policy = Policies.X)]`. Policy names and role
  names come from `UA.Framework.Security`; never write role strings inline.
- One action = validate the view model (format rules via DataAnnotations) → map to a Request DTO → call one
  Facade method → map the result → Post/Redirect/Get. Business validation belongs in the Facade.
- `BusinessRuleException` and `ConcurrencyException` are handled by the filters in `Infrastructure/Filters`;
  do not catch them in controllers.
- Every form POST uses `@Html.AntiForgeryToken()` / `[ValidateAntiForgeryToken]` (global filter). The only
  exception is the payment gateway callback, which verifies the gateway signature (NFR-INT-01).
- Never take ownership from a hidden field or route value: pass the ID, and let the Facade check it against
  `ICurrentUser` (SR-04).
- Views: Bootstrap 5 classes and the shared CSS classes only, responsive at 360 px (NFR-USA-01), every input has a `<label>`
  (NFR-USA-02), error messages state cause and fix (NFR-USA-04). Show Bangla text as entered.
- Lists are paged and filterable server-side; never load a whole table into a view.
- **Every list whose rows can be changed has an "Actions" column** (decision of the product owner, Q-51). Nobody should
  have to open a record by its name first to find out how to edit it.
  - It is the last column, on the right: `<th scope="col" class="text-end">Actions</th>`, cells with the class `uas-actions`.
  - One small button for each action (`btn btn-sm btn-outline-secondary` for Edit; danger as in UI-46), named after what
    it does (UI-47), with the name of the row in a `visually-hidden` span.
  - The name in the first column links to the details only, never straight to an edit page. Without a details page it
    is plain bold text.
  - Show a button only where this user may do it now: the Facade works this out per row (`MayEdit`, `CanChange` in the
    list DTO, with a unit test), and still checks it when the action runs (SR-04). If no row has a button, leave the
    column out. History that never changes (audit log, results of an import) has no such column.
- Files the user downloads (PDF, Excel) come from Facade document services; controllers only stream them.
- Do not add JavaScript frameworks. Small page scripts go in `wwwroot/js/<area>/<page>.js`.
