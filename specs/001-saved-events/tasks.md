# Tasks: Saved Events

**Input**: Design documents from `specs/001-saved-events/`

**Prerequisites**: `plan.md`, `spec.md`, `research.md`, `data-model.md`,
`contracts/page-flows.md`, `quickstart.md`

**Organization**: Tasks are dependency-ordered and grouped by user story after
the shared SQL Server, application context, and standard Identity foundation.
Saved Events reuses the current `ApplicationUser` and Identity UI and preserves
the existing events/chat pages and other team features.

## Phase 1: Setup

**Purpose**: Add only project dependencies and test infrastructure needed for
Saved Events and standard Identity.

- [X] T001 Reuse EF Core 8 SQL Server and ASP.NET Core Identity packages already used by `CincyEvents/CincyEvents.csproj`; keep SQLite provider references test-only.
- [X] T002 [P] Create `CincyEvents.Tests/CincyEvents.Tests.csproj` with xUnit, ASP.NET Core web-host testing, and EF Core SQLite test dependencies; add it to `CincyEvents/CincyEvents.sln`.
- [X] T003 [P] Keep runtime database files and secrets out of new commits; do not remove tracked database artifacts received from `main` without confirming their purpose.

## Phase 2: Foundational

**Purpose**: Reuse persisted Identity and SQL Server, and configure shared
entities and safe schema initialization for all user stories.

- [X] T004 Extend the existing Event model using canonical `Name`, `StartsAt`, and `Source` fields plus optional sample-catalog details; add `SavedEvent` with an Identity user FK, event FK, UTC save timestamp, and the constraints in `data-model.md`.
- [X] T005 Extend the existing `ApplicationDbContext` based on `IdentityDbContext<ApplicationUser>`; preserve current event-participant, chat, and Identity entities while adding SavedEvents.
- [X] T006 Reuse the standard Identity UI and EF Core stores for `ApplicationUser`; preserve the current cookie configuration and account flows without adding a separate authentication system.
- [X] T007 Configure authentication and authorization middleware order in `CincyEvents/Program.cs`, placing `UseAuthentication()` before `UseAuthorization()` and mapping Razor Pages with the standard Identity UI routes enabled.
- [X] T008 Preserve the existing SQL Server `DefaultConnection` in `appsettings.json` (LocalDB `CincyEvents` by default); do not add SQLite application configuration or expose credentials.
- [X] T009 Configure event and saved-event relationships, required foreign keys, delete behavior, and a unique index on `(UserId, EventId)` in `CincyEvents/Data/ApplicationDbContext.cs`.
- [X] T010 Replace incompatible SQLite migration startup with `DatabaseInitializer`: create fresh SQL Server schemas and transactionally apply additive event/SavedEvents schema changes without deleting data.
- [X] T011 Add deterministic sample-event seeding in `CincyEvents/Data/DevelopmentEventSeeder.cs`; run it only in Development and label every sample "Sample event - not live event information"; test that production startup does not seed samples in `CincyEvents.Tests/Data/DevelopmentEventSeederTests.cs`.
- [X] T012 Keep SQLite in isolated test fixtures using `EnsureCreatedAsync`; application schema initialization remains SQL Server-specific.

**Checkpoint**: The current Identity and SQL Server foundation remains intact,
Saved Events schema is additive and safe, and development sample events are
clearly labeled.

## Phase 3: User Story 1 - Save an Upcoming Event (Priority: P1)

**Goal**: A signed-in user saves a valid upcoming event and receives the
specified confirmation.

**Independent Test**: Register a real test account through Identity, sign in,
save one available upcoming event, and verify "Event Saved." and exactly one
persistent saved relationship for that account.

### Tests for User Story 1

- [X] T013 [P] [US1] Add service tests for upcoming, started, ended, missing, and invalid event IDs in `CincyEvents.Tests/Services/SavedEventsServiceTests.cs`.
- [X] T014 [US1] Add an Identity-backed web integration test that registers/signs in a real test account, saves an upcoming event, displays "Event Saved.", and persists the current user's relationship in `CincyEvents.Tests/Pages/SaveEventPageTests.cs`.

### Implementation for User Story 1

- [X] T015 [US1] Implement upcoming-event validation, current-user association from the authenticated principal, and UTC save timestamp in `CincyEvents/Services/SavedEventsService.cs`; never accept owner ID from form input.
- [X] T016 [US1] Add the minimal non-searching catalog at `/Events/Catalog`, preserving `/Events` for the existing authenticated events/chat page.
- [X] T017 [US1] Add the authenticated POST save handler with antiforgery validation and same-application return-path validation in `CincyEvents/Pages/SavedEvents/Save.cshtml.cs`; show "Event Saved." only after persistence succeeds.
- [X] T018 [US1] Add accessible Save Event forms and status feedback to `CincyEvents/Pages/Events/Catalog.cshtml`; keep `/Events` chat behavior unchanged.

**Checkpoint**: A real Identity user can save one available upcoming event.

## Phase 4: User Story 2 - Register, Sign In, and Require Sign-In to Save (Priority: P1)

**Goal**: Anonymous save attempts are redirected to the standard Identity login
flow without creating a relationship or silently replaying the save after
sign-in.

**Independent Test**: Register a real account through the standard UI, sign
in, sign out, and verify each resulting state. While signed out, submit Save;
verify redirect to `/Identity/Account/Login` and no database row. Sign in
afterward and verify the user must explicitly retry the save.

- [X] T019 [P] [US2] Test successful registration followed by sign-in without email confirmation, invalid registration feedback, successful login, invalid login, and logout through standard Identity UI routes with a real test database in `CincyEvents.Tests/Pages/IdentityAccountFlowTests.cs`.
- [X] T020 [P] [US2] Test anonymous save redirect, no persisted save, explicit retry after sign-in, and rejection of an external return URL in `CincyEvents.Tests/Pages/AnonymousSavePageTests.cs`.
- [X] T021 [US2] Verify anonymous requests to `CincyEvents/Pages/SavedEvents/Save.cshtml.cs` challenge to the configured Identity login route without a custom identity shortcut.
- [X] T022 [US2] Configure the shared navigation for standard Register/Login/Logout actions based on authentication state in `CincyEvents/Pages/Shared/_Layout.cshtml`; use the built-in Identity UI endpoints.

**Checkpoint**: Registration, login, logout, and anonymous save redirection use
Microsoft Identity functionality; an anonymous save is not performed before or
automatically after sign-in.

## Phase 5: User Story 3 - View Saved Events (Priority: P2)

**Goal**: A signed-in user can find only their own saved events with the event
details needed to plan.

**Independent Test**: With two real Identity accounts and saved records for
each, verify account isolation, event details, missing-price display, empty
state, and navigation within two actions.

- [X] T023 [P] [US3] Add tests for user-scoped saved-event listing, event details, missing price, and empty state in `CincyEvents.Tests/Services/SavedEventsListTests.cs`.
- [X] T024 [US3] Extend `CincyEvents/Services/SavedEventsService.cs` to list only the authenticated user's events with title, local date/time, venue, and optional price.
- [X] T025 [US3] Create the authenticated Saved Events page model and query in `CincyEvents/Pages/SavedEvents/Index.cshtml.cs`; scope the query using the server-side principal.
- [X] T026 [US3] Render event details, unavailable-price text, sample labels, and an informative empty state in `CincyEvents/Pages/SavedEvents/Index.cshtml`.
- [X] T027 [US3] Add a Saved Events navigation link in `CincyEvents/Pages/Shared/_Layout.cshtml` and verify it is reachable within two actions.
- [X] T028 [US3] Add two-user ownership-isolation and real-login page tests in `CincyEvents.Tests/Pages/SavedEventsListPageTests.cs`.

**Checkpoint**: A signed-in user can view an empty or populated personal list
without cross-account disclosure.

## Phase 6: User Story 4 - Prevent Duplicates and Remove a Saved Event (Priority: P2)

**Goal**: Repeated saves create no duplicate, and users can remove only their
own saved relationships.

**Independent Test**: Save the same event twice for one signed-in user, confirm
one row and the duplicate message, then remove it and confirm other events and
other users' relationships remain unchanged.

- [X] T029 [P] [US4] Add tests for repeated saves, remove-own, remove-missing, and remove-foreign outcomes in `CincyEvents.Tests/Services/SavedEventsDuplicateAndRemoveTests.cs`.
- [X] T030 [US4] Handle an existing `(UserId, EventId)` pair in `CincyEvents/Services/SavedEventsService.cs` and translate only the expected unique-constraint conflict into the duplicate outcome.
- [X] T031 [US4] Implement removal scoped to both the saved-entry ID and authenticated user ID in `CincyEvents/Services/SavedEventsService.cs`; leave Event and other users' rows intact.
- [X] T032 [US4] Add an authenticated antiforgery-protected Remove POST handler in `CincyEvents/Pages/SavedEvents/Index.cshtml.cs`; return a safe outcome for missing or foreign entries.
- [X] T033 [US4] Add keyboard-operable Remove forms and status feedback in `CincyEvents/Pages/SavedEvents/Index.cshtml`.
- [X] T034 [US4] Add real-Identity integration tests for duplicate feedback, concurrent uniqueness, and cross-user removal isolation in `CincyEvents.Tests/Pages/SavedEventsOwnershipPageTests.cs`.

**Checkpoint**: Repeated/concurrent saves remain unique and removal affects
only the current user's selected saved relationship.

## Phase 7: Polish & Cross-Cutting Concerns

**Purpose**: Validate the complete feature, account flows, security boundaries,
documentation, and responsive/accessibility behavior before review.

- [X] T035 [P] Verify validation messages, keyboard access, visible focus, and mobile-width layouts in `CincyEvents/Pages/Events/Catalog.cshtml`, `CincyEvents/Pages/SavedEvents/Save.cshtml`, `CincyEvents/Pages/SavedEvents/Index.cshtml`, and the default Identity UI enabled in `CincyEvents/Program.cs`.
- [X] T036 Run Identity, Saved Events, SQLite-backed, and Razor Pages tests; run SQL Server LocalDB schema checks against uniquely named isolated catalogs when available.
- [X] T037 Build the application and run all available tests; record exact commands and unavailable checks in `specs/001-saved-events/quickstart.md`.
- [X] T038 Document SQL Server LocalDB setup, schema initialization, Identity flows, and test-only SQLite fixtures in `specs/001-saved-events/quickstart.md`.

## Phase 8: Merge Compatibility and SQL Server Verification

**Purpose**: Reconcile the original feature implementation with the current
SQL Server application without losing existing data or functionality.

- [X] T039 Preserve the current `ApplicationUser`, event/chat models, Identity setup, and SQL Server provider; remove the Saved Events SQLite application provider and migration sources.
- [X] T040 Keep `/Events` as the existing authenticated chat page and move the Saved Events sample catalog and Save action to `/Events/Catalog`.
- [X] T041 Add transactional, idempotent SQL Server initialization with schema validation, additive event/SavedEvents changes, and exact `(UserId, EventId)` unique-index verification.
- [X] T042 Adapt Saved Events tests to current event fields and routes; retain SQLite only as an isolated test provider.
- [X] T043 Verify fresh SQL Server schema creation, the unique SavedEvents index, and the catalog route using a uniquely named LocalDB catalog.
- [X] T044 Verify an additive, repeatable upgrade using an isolated legacy-shaped schema; confirm account/password hash, event, and chat-message sentinels remain unchanged and duplicate saves are rejected.
- [X] T045 Verify an incomplete-schema startup is rejected explicitly and all pre-existing rows remain intact.
- [X] T046 Review the merge changes, documentation, and conflict paths; stage the appropriate content. Feature-scoped `git diff --check` is clean; inherited whitespace in `CincyEvents/ChatLog1.md` and `CincyEvents/spec.md` is retained as unrelated main content.

## Dependencies & Execution Order

### Phase Dependencies

- **Setup (Phase 1)**: No dependencies; package, test-project, and ignore-file
  setup can be split across contributors.
- **Foundational (Phase 2)**: Depends on Setup. Reuse the current Identity EF
  store and SQL Server context, then verify the additive initializer before
  user stories.
- **User Stories (Phases 3-6)**: Depend on the complete foundational phase.
  Stories are ordered by specification priority; they share the saved-event
  service and database.
- **Polish (Phase 7)**: Depends on all desired stories being integrated.

### User Story Dependencies

- **US1 (P1)**: Depends on the current Identity sign-in flow, SQL Server
  persistence, and
  sample event catalog from Phase 2.
- **US2 (P1)**: Depends on standard Identity UI and middleware from Phase 2 and
  the save action from US1.
- **US3 (P2)**: Depends on saved records from US1 and authenticated user
  identity from Phase 2.
- **US4 (P2)**: Depends on the unique index from Phase 2 and saved records from
  US1.

### Parallel Opportunities

- In Setup, T002 and T003 can run independently; coordinate T001 with other
  edits to the project file.
- In the foundational phase, model creation (T004), test-project setup (T002),
  and git-ignore changes (T003) touch separate files. Configure the Identity
  user/context before saved-event schema initialization.
- Once the foundation is complete, service tests and page tests can be authored
  independently in separate files. T011's production-seeding test is in a
  separate test file and can be authored alongside the seeder.
- Within US3, view rendering (T026) and navigation (T027) touch different
  files.
- Do not parallelize concurrent edits to `SavedEventsService.cs` (T015, T024,
  T030, T031); integrate those increments sequentially.

## Parallel Example: User Story 3

```text
After foundational tasks and T025 are complete:
Task: Add saved-event detail and empty-state rendering in CincyEvents/Pages/SavedEvents/Index.cshtml
Task: Add the Saved Events navigation link in CincyEvents/Pages/Shared/_Layout.cshtml
Task: Add service-level listing cases in CincyEvents.Tests/Services/SavedEventsListTests.cs
```

## Implementation Strategy

### MVP First

The smallest demonstrable MVP is **US1 (save)** together with **US2
(registration, login/logout, and login protection)**. Reuse the existing
Identity and SQL Server foundation, then save an event using a real account registered
through Microsoft's standard Identity UI. Never represent a bypassed or
hardcoded identity as a working authentication flow.

### Incremental Delivery

1. Complete SQL Server schema initialization and preserve existing application
   functionality.
2. Deliver US1 and US2 together so registration and save behavior are
   demonstrable and secure.
3. Add US3 to view personal saved-event details.
4. Add US4 duplicate feedback and owner-scoped removal.
5. Run the full quickstart, accessibility checks, build, and tests before PR.

### Debugging and Review Gate

- Reproduce feature failures using isolated SQLite test databases and generated
  real Identity accounts; use uniquely named LocalDB catalogs for
  SQL Server-specific initialization checks. Never debug by adding a fixed user
  ID or bypass.
- Check Identity cookie configuration, schema validation, unique-constraint
  exceptions, event start-time UTC conversion, and authenticated principal
  ownership when relevant.
- Run focused tests after each story, then run
  `dotnet test .\CincyEvents\CincyEvents.sln` and the quickstart flows before
  requesting review.

## Notes

- `[P]` means the task can proceed independently on different files after its
  stated prerequisites are met.
- `[US1]` through `[US4]` map to the stories in `spec.md`.
- Every task names the source or test file it changes. No task adds general
  event search, recommendations, or external provider integrations.
