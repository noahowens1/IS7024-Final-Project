# Research: Saved Events

## Decisions

### Application persistence: SQL Server

- **Decision**: Reuse the application's existing EF Core SQL Server provider
  and `ApplicationDbContext`. Local development uses SQL Server LocalDB with
  database `CincyEvents`; deployed configuration may use Azure SQL. SQLite is
  retained only for isolated automated tests.
- **Rationale**: The current application already depends on SQL Server for
  Identity, events, chat, categories, and discovery. Replacing the provider or
  context with the earlier SQLite implementation would break current team
  functionality and deployment compatibility. Saved Events therefore adds
  `SavedEvents` and the required optional event fields to the existing schema.
- **Schema strategy**: Use EF Core `EnsureCreated` only to create a fresh
  database. For an existing SQL Server database, validate required schema and
  apply idempotent additive changes inside a transaction. Reject incomplete
  schemas with an explicit error and never delete data. No SQLite application
  configuration or SQLite EF migrations are retained.
- **Alternatives considered**: In-memory app storage cannot preserve saved
  entries or enforce concurrent uniqueness. Switching production/local
  application storage to SQLite conflicts with the team's current SQL Server
  architecture.

### Real sign-in: ASP.NET Core Identity

- **Decision**: Configure ASP.NET Core Identity with persisted EF Core user
  stores and Microsoft's standard Identity UI for registration, login, and
  logout. Use its cookie authentication and login challenge for protected
  saved-event operations.
- **Rationale**: The current application already uses Identity. Reusing the
  standard account and principal handling avoids a second authentication path;
  no demo identity, hardcoded user
  key, or authentication bypass is acceptable. The standard UI and EF store
  provide the minimum account flows this feature needs without building custom
  authentication. Tests provision generated users in an isolated real Identity
  store and exercise the real sign-in pipeline. Password recovery, external
  providers, email delivery/confirmation, and profile management remain out of
  scope; newly registered accounts can sign in without an email-confirmation
  dependency.
- **Alternatives considered**: A custom cookie or ad-hoc session identity
  duplicates security-sensitive framework behavior. External sign-in requires
  provider configuration and credentials not present in the project.

### Save ownership and duplicate handling

- **Decision**: Obtain the owner ID from the authenticated Identity principal,
  scope list and removal operations to that ID, and define a unique constraint
  over `(UserId, EventId)` in persistent storage. Check for an existing pair
  before insert for clear feedback, while treating the unique constraint as
  the final concurrency guard.
- **Rationale**: An application check alone can race when two saves arrive
  together. A database uniqueness constraint guarantees the required invariant.
  Returning a duplicate result for the constraint conflict preserves the
  specified user message without exposing other users' entries.
- **Alternatives considered**: A client-provided user ID is untrusted. A
  page-only duplicate check cannot prevent concurrent duplicate inserts.

### Minimal event source for local acceptance

- **Decision**: Add a small, deterministic development-only catalog of sample
  events, with an explicit "Sample event - not live event information" label.
  Do not seed sample catalog entries in production. Reuse the current Event
  model and keep the sample catalog at `/Events/Catalog`; preserve existing
  discovery and provider behavior.
- **Rationale**: Saved Events needs stable event records to demonstrate and
  test save/list flows. The current application already has event discovery and
  event models, so the feature does not need another event source or discovery
  implementation. Visible labeling prevents sample data from being mistaken
  for verified live information.
- **Alternatives considered**: A live provider integration is explicitly out
  of scope and needs credentials, provider mapping, and maintenance. Fabricated
  success responses or unmarked sample events would mislead users.

### Testing approach

- **Decision**: Test save eligibility, ownership, and duplicate outcomes; use
  isolated SQLite databases for service and Razor Pages behavior; use uniquely
  named SQL Server LocalDB catalogs for fresh initialization and additive
  upgrades when LocalDB is available. Exercise registration, login, and logout
  with generated real Identity accounts.
- **Rationale**: The main risks cross service, database, and authentication
  boundaries. SQLite tests cover feature behavior, while SQL Server checks
  verify provider-specific startup DDL and transaction behavior. Real account
  creation and sign-in exercise the configured pipeline without a fake path.
- **Alternatives considered**: Mock-only persistence tests cannot validate
  provider constraints or schema initialization. A test authentication bypass would not
  verify the required login redirect or real identity ownership.

## Integration Dependencies

- Microsoft's standard ASP.NET Core Identity UI and EF Core stores provide
  registration, login, logout, persistent accounts, and cookie authentication
  within this feature. No external authentication foundation is required.
- The existing EF Core SQL Server provider and a configured SQL Server
  connection are required for application runtime. SQLite is test-only; there
  are no SQLite application migrations.
- A persistent event catalog is required for saved records to resolve event
  details. Saved Events reuses the current catalog and may use development-only
  samples for acceptance testing.
- The test project and web-host tests are already part of this feature branch.
- Saved Events adds no event-feed or weather-provider dependency and does not
  change existing API configuration.

## Open Decisions

No blocking requirements clarification remains. The local default is SQL
Server LocalDB database `CincyEvents`, configured through `DefaultConnection`;
secrets and deployment connection strings must be supplied through the team's
approved configuration mechanism. This feature reuses the current standard
Identity account flows; email confirmation, external providers, and broader
account management are not included.
