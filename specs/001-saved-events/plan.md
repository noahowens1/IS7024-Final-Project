# Implementation Plan: Saved Events

**Branch**: `feature/saved-events-pazag` | **Date**: 2026-11-07 | **Spec**:
[spec.md](./spec.md)

**Input**: Feature specification from `specs/001-saved-events/spec.md`

## Summary

Add a persistent, authenticated saved-event experience to the existing .NET 8
Razor Pages application while preserving the current SQL Server, Identity,
event-discovery, categories, chat, and weather functionality. Reuse the current
ASP.NET Core Identity `ApplicationUser` and SQL Server-backed EF Core context,
with a user-scoped `SavedEvent` relationship and a database-enforced unique
user/event pair. Provide a small, clearly labeled development sample catalog at
`/Events/Catalog`; do not implement additional event search or provider
integrations.

## Technical Context

**Language/Version**: C# 12 / .NET 8

**Primary Dependencies**: ASP.NET Core Razor Pages, Microsoft ASP.NET Core
Identity UI and Identity EF Core integration, Entity Framework Core 8 with the
SQL Server provider already used by the application

**Storage**: SQL Server, using the existing `DefaultConnection` (LocalDB
database `CincyEvents` by default; deployment configuration may supply Azure
SQL). On a fresh database, EF Core creates the current model. On an existing
database, a SQL Server-specific initializer applies the additive event and
Saved Events schema changes in a transaction. No SQLite application provider
or SQLite EF migrations are used.

**Testing**: xUnit tests use isolated SQLite databases for service, Identity,
uniqueness, and Razor Pages behavior. SQL Server LocalDB checks use uniquely
named isolated databases to verify fresh initialization, additive upgrades,
schema validation, uniqueness, and preservation of existing account/event/chat
records; never run destructive validation against the configured `CincyEvents`
database.

**Target Platform**: ASP.NET Core web application on .NET 8; local development
on the supported team environments

**Project Type**: Single ASP.NET Core Razor Pages application

**Performance Goals**: On a local development database with sample data, common
saved-event page actions complete within 2 seconds in manual acceptance runs;
no production-scale throughput target is required for this student project

**Constraints**: Preserve .NET 8 and current Razor Pages structure; use
Microsoft's standard ASP.NET Core Identity UI and EF Core stores for registration,
login, logout, and cookie authentication; never use hardcoded identities or
authentication bypasses; apply authorization and antiforgery protection to
mutations; enforce uniqueness in persistent storage; keep sample records visibly
marked and out of live-event claims; keep event-provider integrations and
discovery out of scope. Do not require email confirmation in this feature because
no mail-delivery flow is included; retain Identity's standard password
validation and sign-in protections.

**Scale/Scope**: One web application, standard local Identity account flows, a
small local development catalog, and user-specific saved lists. No external
identity provider, distributed architecture, or production event-feed scale is
assumed.

## Constitution Check

*GATE: Must pass before Phase 0 research. Re-check after Phase 1 design.*

| Principle or constraint | Plan alignment |
|---|---|
| Maintainable C# and clear separation | Razor Pages handle binding/presentation; a saved-event service owns use cases; EF Core context owns persistence. |
| Secure authentication and user-scoped data | Configure Microsoft's ASP.NET Core Identity UI and EF Core stores for real registration/login/logout; derive owner identity from authenticated principal claims and scope every list/remove operation. |
| Validated inputs and consistent data | Validate event IDs and event start times; enforce user/event uniqueness and foreign keys in the database; keep event fields provider-neutral. |
| Accessible, responsive experience | Use semantic Razor markup, labeled actions, keyboard access, visible feedback, and existing Bootstrap layout. |
| Tested, debuggable changes | Add focused unit and integration coverage, build and test before review, and document checks that cannot run. |
| .NET 8, focused scope, future integrations | Stay in the existing application; add no search or provider-feed feature; isolate event source data from saved-list behavior. |

**Pre-research gate**: PASS. ASP.NET Core Identity's standard UI and EF Core
stores provide the minimum real account flows needed by Saved Events without a
custom authentication system or unrelated account features.

**Post-design gate**: PASS. The proposed design preserves the same boundaries,
security requirements, test coverage, and narrow feature scope.

## Project Structure

### Documentation (this feature)

```text
specs/001-saved-events/
├── plan.md
├── research.md
├── data-model.md
├── quickstart.md
└── contracts/
    └── page-flows.md
```

### Source Code (repository root)

```text
CincyEvents/
├── Data/
│   ├── ApplicationDbContext.cs
│   ├── DatabaseInitializer.cs
│   └── DevelopmentEventSeeder.cs
├── Models/
│   ├── ApplicationUser.cs
│   ├── Event.cs
│   └── SavedEvent.cs
├── Services/
│   └── SavedEventsService.cs
├── Pages/
│   ├── Events/
│   │   ├── Index.cshtml
│   │   ├── Index.cshtml.cs
│   │   ├── Catalog.cshtml
│   │   └── Catalog.cshtml.cs
│   ├── SavedEvents/
│   │   ├── Index.cshtml
│   │   ├── Index.cshtml.cs
│   │   ├── Save.cshtml
│   │   └── Save.cshtml.cs
│   └── Shared/
└── Program.cs

CincyEvents.Tests/
├── Infrastructure/
├── Services/
└── Pages/
```

`Events/Index` remains the authenticated event/chat page from the current
application. `Events/Catalog` is the minimal, non-searching listing used to
expose upcoming events and the Save action. `SavedEvents/Save` and
`SavedEvents/Index` require authentication; the index also handles removal.
Keep Microsoft's standard Identity UI and the current `ApplicationUser`; do not
replace existing models or customize Identity pages unless a feature
requirement cannot be met by the defaults. Preserve the existing SQL Server
configuration and authentication middleware. The initializer creates a fresh
schema or applies the additive SQL Server changes transactionally; it must
reject incomplete schemas without deleting data. Do not add a generic
repository layer, external identity provider, or separate API project for this
feature. Account confirmation and email delivery remain out of scope.

**Structure Decision**: Extend the existing `CincyEvents` web project without
replacing current team functionality or data models. Keep the saved-event use
case in a small application service rather than placing database rules in page
handlers. Reuse the current standard Identity registration, login, and logout
flows and current SQL Server data context. SQLite is test-only.

## Complexity Tracking

No constitution violations or additional architecture projects are proposed.
