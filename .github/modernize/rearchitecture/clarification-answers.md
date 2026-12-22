---
schema: clarification-answers/v1
status: submitted
generated_at: "2026-12-22T00:27:37.850Z"
scope: [frontend, backend, generic]
questions_file: clarification-questions.json
---

# Rearchitecture Clarification Answers

## 🖥️ Frontend

- **F1** Should the UI enhancement keep the existing ASP.NET Core MVC/Razor frontend, or move to a different frontend framework?
  - answer: ASP.NET Core MVC + Razor (.NET 10)
  - source: user
- **F2** Which component/styling library should the enhanced UI use?
  - answer: Bootstrap 5.3.3
  - source: user
- **F3** Share screenshots, a screen recording, or a Figma/staging URL for the screens you want improved. You can also describe the desired visual direction if you have no references.
  - answer: _none_
  - source: skipped (required, no default — blocking gap)
- **F4** Should the redesign refine the existing CSS tokens, follow a supplied brand/Figma system, or create a new visual system?
  - answer: Refine current CSS tokens
  - source: user
- **F5** What accessibility standard should the refreshed screens meet?
  - answer: WCAG 2.1 AA
  - source: user
- **F6** Which browsers should the refreshed UI support?
  - answer: modern evergreen (Chrome, Firefox, Safari, Edge — latest 2 major versions)
  - source: user
- **F7** What responsive approach should the pages use?
  - answer: mobile-first using existing breakpoints detected from codebase
  - source: user
- **F8** Which languages/locales are in scope?
  - answer: English (en), matching the current application shell
  - source: user
- **F9** Do you want a client-side state-management library, or should the UI keep its current server-rendered form behavior?
  - answer: Keep server-rendered MVC; no client-side state library is currently used
  - source: user
- **F10** Should the existing ASP.NET Core MVC routes and URLs remain unchanged?
  - answer: Preserve existing ASP.NET Core MVC routes
  - source: user

## ⚙️ Backend

- **B1** Should backend code remain on ASP.NET Core MVC/.NET 10, with this work limited to the UI and validation?
  - answer: ASP.NET Core MVC (.NET 10)
  - source: user
- **B2** Should existing routes, request/response behavior, and server-side validation contracts be preserved?
  - answer: must preserve
  - source: user
- **B3** Should this UI enhancement leave the PostgreSQL schema and existing data unchanged?
  - answer: no migration; the requested scope is UI/frontend validation
  - source: user
- **B4** Should the current authentication and authorization behavior remain unchanged?
  - answer: Preserve current authentication and authorization policies
  - source: user
- **B5** Are there response-time or availability targets for the enhanced UI?
  - answer: match current production baseline; no regression
  - source: default applied

## 📋 General

- **G1** What should be true when this UI and validation enhancement is finished?
  - answer: The existing workflows remain functional, screens look polished and organized across devices, and accessible client-side validation gives clear feedback while server-side validation remains in place.
  - source: user
- **G2** Which pages/modules should be included, and are any areas explicitly out of scope?
  - answer: no explicit exclusions; agent will infer from project structure
  - source: default applied
- **G3** How should existing tests be treated while making these changes?
  - answer: must pass
  - source: user
- **G5** Any other requirements, restrictions, dependencies, or compliance rules?
  - answer: None beyond the decisions listed in this specification.
  - source: user
