---
schema: clarification/v1
generated_at: "2026-12-22T00:30:20Z"
scope:
  - frontend
  - backend
  - generic
clarity_score: 0.88
rounds: 1
gaps:
  - id: visual.screenshots
    resolution: blocking
    note: "No screenshots or screen recording were supplied; the user requested a modern design."
  - id: nfr.sla
    resolution: default
    default_used: "match current production baseline; no regression"
  - id: out_of_scope
    resolution: default
    default_used: "no explicit exclusions; agent will infer from project structure"
blocking_gaps:
  - id: visual.screenshots
    note: "No visual references were supplied. Proceed using the current UI and the user's modern-design direction."
---

# Scenario Clarification

## Frontend

- **Target framework**: ASP.NET Core MVC with Razor Views (.NET 10); preserve the existing stack.
- **Component library**: Bootstrap 5.3.3; refine the existing implementation.
- **Screenshots**: None supplied. Use the existing application screens as the baseline and apply the user's modern-design direction.
- **Design system**: Refine the current CSS custom properties in `Views/Shared/_Layout.cshtml`.
- **Accessibility**: WCAG 2.1 AA.
- **Browser targets**: Modern evergreen browsers (Chrome, Firefox, Safari, and Edge — latest 2 major versions).
- **Responsive strategy**: Mobile-first, using existing breakpoints.
- **i18n locales**: English (en), matching the current application shell.
- **State management**: Preserve server-rendered MVC behavior; no client-side state library.
- **Routing**: Preserve existing ASP.NET Core MVC routes.

## Backend

- **Target framework**: ASP.NET Core MVC (.NET 10).
- **API contract preservation**: Must preserve existing behavior and contracts.
- **Data migration strategy**: No database migration; leave PostgreSQL schema and existing data unchanged.
- **Authentication**: Preserve current authentication and authorization policies.
- **SLA targets**: Match current production baseline; no regression (default).

## Generic

- **Success definition**: Existing workflows remain functional; screens look polished and organized across devices; accessible client-side validation gives clear feedback while server-side validation remains in place.
- **Out of scope**: No explicit exclusions; infer from project structure (default).
- **Existing test posture**: Existing tests must pass.
- **Additional constraints**: None beyond the decisions listed above.

## Gaps & Defaults Applied

- `visual.screenshots`: blocking; no screenshot or screen recording was supplied.
- `nfr.sla`: defaulted to matching the current production baseline with no regression.
- `out_of_scope`: defaulted to no explicit exclusions.

## Downstream Usage Notes

- Preserve the current MVC routes, authentication behavior, and PostgreSQL schema.
- Apply the modern visual direction to the existing server-rendered UI, retain Bootstrap 5.3.3, and keep server-side validation while adding client-side feedback.
- Use the existing UI as the visual baseline because no screenshots were supplied.
