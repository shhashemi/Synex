# Synex — Progress

## Step status

- `A1` — done
- `A2` — done (this commit)
- `B1` — next

## Decisions / assumptions

- .NET 8 (LTS) chosen as "latest LTS .NET" per spec.
- CI (`.github/workflows/ci.yml`): `build-and-test-linux` (ubuntu-latest)
  builds Core/Shared/Server/Probe and runs `dotnet test` on Tests;
  `build-windows-client` (windows-latest) builds Client (the only
  net8.0-windows/WPF project). Probe was added to the Linux job even
  though the plan only names Core/Shared/Server/Tests, because it is a
  plain console app with no Windows-specific code — cheap extra coverage.
- Local verification in this sandbox was limited: the `dotnet` SDK
  installs fine, but outbound access to `nuget.org` is blocked by this
  session's network policy (403 from the egress proxy), so `dotnet
  restore`/`build`/`test` could not actually be run here. Did instead:
  XML-well-formedness check on every `.csproj`/`.xaml` file and
  `Directory.Build.props`, and a YAML-syntax check on `ci.yml`. The
  **first real build/test verification is the CI run itself.**

## VERIFY

- VERIFY: open the Actions tab for this push/PR and confirm both CI jobs
  (`build-and-test-linux`, `build-windows-client`) are green. If either
  fails, paste the log and it'll be fixed in the next run (up to 2 attempts
  before asking you).

## Files created by A2

- `.github/workflows/ci.yml`
- `tests/Synex.Tests/SmokeTests.cs`
