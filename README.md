# Chift Connector Exercise

See `EXERCISE.md` for the actual assignment.

## What's in this package

- `Shared/` — the SDK boundary (`ILegacyAccountingConnector`, models, `IQueueListener`,
  `IResponsePublisher`) as a buildable .NET Standard 2.0 project. Do not modify.
- `lib/Chift.Exercise.Mocks.dll` — provided mock implementations
  (`MockLegacyAccountingConnector`, `FakeQueueListener`), shipped as a compiled
  binary. Treat it as a black box.
- `db/schema.sql` — table definitions only, no seed data.

There is intentionally no starter solution, `.csproj`, or `Program.cs` here — setting
those up yourself, with the production hosting model in mind, is part of the exercise.
See `EXERCISE.md` for an illustrative (not literal) wiring snippet.

## Submitting

Send back your project (zipped, or a git repo) plus a `NOTES.md` explaining any
non-obvious decisions or assumptions.
