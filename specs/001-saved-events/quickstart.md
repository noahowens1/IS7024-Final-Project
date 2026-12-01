# Saved Events Quickstart

## Prerequisites

- .NET 8 SDK.
- SQL Server LocalDB for the default Windows development configuration, or an
  approved SQL Server/Azure SQL connection supplied through configuration.
- The existing `DefaultConnection` configuration. The default local database
  is named `CincyEvents`.
- For a fresh database, startup creates the current schema. For an existing
  database, startup validates the current application schema and applies the
  additive Saved Events/event changes transactionally.
- Development sample events available and visibly marked as sample data. They
  are seeded only when the application environment is Development.

SQLite is used only by automated test fixtures; it is not an application
database provider. Do not use a hardcoded account, bypass authentication, or
claim that sample events are live. Use the existing standard Identity UI for
real account registration and sign-in.

## Restore, migrate, test, and run

From the repository root:

```powershell
dotnet restore .\CincyEvents\CincyEvents.sln
dotnet build .\CincyEvents\CincyEvents.sln
dotnet test .\CincyEvents\CincyEvents.sln
dotnet run --project .\CincyEvents\CincyEvents.csproj
```

The application targets SQL Server LocalDB by default. To use a different
database, override `ConnectionStrings:DefaultConnection` through your local
configuration or deployment secret store; do not commit credentials. The
application does not use EF migrations for its SQL Server startup path.

Open the application URL shown by `dotnet run`, then use the Register and Log
in links. Logout uses the standard Identity POST action. The existing
`/Events` route remains the authenticated events/chat page. Browse upcoming
sample events at `/Events/Catalog`; sample records are labeled "Sample event -
not live event information."

## Acceptance scenarios

1. Open `/Events/Catalog` while signed out. Confirm upcoming sample entries are
   marked as sample information. Submit Save for an event; confirm redirect to
   login and confirm no row was created.
2. Register a real development account at `/Identity/Account/Register`, confirm
   it can sign in without an email-confirmation step, and save an upcoming
   sample event; confirm "Event Saved." and find the event on `/SavedEvents`.
3. Submit invalid registration details and invalid login credentials; confirm
   Identity rejects them with validation feedback and does not sign in an
   invalid account.
4. Submit the same Save action again. Confirm "This event is already saved."
   and one relationship remains.
5. Save a second event, remove the first, and confirm the second remains.
6. Register/sign in as a second account. Confirm the first account's saved
   events are not visible and cannot be removed by the second account.
7. Sign out. Confirm a subsequent Save attempt redirects to login and does not
   create a saved relationship.
8. Confirm a started/ended event cannot be saved, a missing price is shown as
   unavailable, and an empty saved list has an informative empty state.
9. Verify every state-changing form rejects missing/invalid antiforgery tokens,
   and check keyboard navigation, visible focus, and mobile-width layout.

## Automated coverage expected

- Unit tests: upcoming-event rule, invalid event handling, duplicate outcome,
  and user-scoped service behavior.
- SQLite-backed test fixtures: Identity persistence, user/event foreign keys,
  unique `(UserId, EventId)` enforcement, and concurrent/repeated saves.
- SQL Server LocalDB checks: fresh schema creation; additive upgrade of a
  legacy-shaped schema; unique index and foreign keys; preservation of existing
  accounts, events, and chat messages; and rejection of incomplete schemas.
- Web integration tests: real Identity registration/sign-in/sign-out, anonymous
  login redirect without a save, saved-list isolation, remove ownership, status
  messages, and empty state.
- Build and test both projects before requesting review; record any unavailable
  prerequisites or checks explicitly.

## Verification completed

- `dotnet build .\CincyEvents\CincyEvents.sln`: succeeded with 0 warnings and
  0 errors.
- `dotnet test .\CincyEvents.Tests\CincyEvents.Tests.csproj --no-restore`:
  build succeeded; 22 passed, 0 failed.
- SQL Server LocalDB fresh initialization succeeded against a uniquely named
  isolated catalog; the app returned HTTP 200 for `/Events/Catalog`, and the
  Saved Events unique index was present.
- Additive upgrade succeeded against an isolated legacy-shaped schema. Sentinel
  Identity user/password-hash, event, and chat-message data remained unchanged;
  added event columns, SavedEvents, check constraints, and the exact
  `(UserId, EventId)` unique index were verified.
- A second startup against the upgraded catalog succeeded without additional
  schema changes, and a duplicate `(UserId, EventId)` insert was rejected.
- An incomplete-schema startup failed with a clear missing-schema error; its
  sentinel table and row remained intact.
- The configured `CincyEvents` database was not used for these schema checks.
- This verification environment's `(localdb)\MSSQLLocalDB` alias failed under
  Microsoft.Data.SqlClient with a `SQLUserInstance.dll` load error. SQL Server
  validation used the active LocalDB instance pipe instead; if the same error
  occurs locally, repair the LocalDB runtime rather than changing the
  application's SQL Server provider.
