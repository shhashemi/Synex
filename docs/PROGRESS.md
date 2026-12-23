# Synex — Progress

## Step status

- `A1` — done (this commit)
- `A2` — next

## Decisions / assumptions

- .NET 8 (LTS) chosen as "latest LTS .NET" per spec.
- No `dotnet` SDK was available in the environment used to write this
  skeleton; project files were hand-written and reviewed carefully rather
  than generated and built. CI (step A2) is the first real build
  verification — review its result once it exists.
- `Synex.Client` ships a minimal placeholder `App.xaml` / `MainWindow.xaml`
  (not a truly empty project) because a WPF `WinExe` needs a valid
  application entry point to build at all. Real shell/theme/navigation
  replace this starting at D1–D4.
- `Synex.Server` ships a minimal `Program.cs` (`WebApplication.CreateBuilder`
  + `Build` + `Run`, no routes) for the same reason — `Microsoft.NET.Sdk.Web`
  requires an entry point. Real config/DB/auth/endpoints start at F1.
- `Synex.Probe` ships a one-line placeholder `Program.cs`; real scan logic
  is step C1.
- `Synex.Core`, `Synex.Shared`, `Synex.Tests` have no source files yet —
  truly empty per the plan; `Synex.Tests` will get its first trivial test
  in A2.

## VERIFY

- VERIFY: once CI exists (A2), confirm the Linux job actually builds
  Core/Shared/Server/Tests and the windows-latest job builds Client, since
  this step's project files were not locally built against a real SDK.

## Files created by A1

- `.gitignore`, `.editorconfig`, `Directory.Build.props`, `README.md`
- `Synex.sln`
- `docs/SPEC.md`, `docs/PLAN.md`, `docs/PROGRESS.md`, `docs/ASSETS.md`
- `src/Synex.Core/Synex.Core.csproj`
- `src/Synex.Shared/Synex.Shared.csproj`
- `src/Synex.Client/Synex.Client.csproj`, `App.xaml`, `App.xaml.cs`,
  `MainWindow.xaml`, `MainWindow.xaml.cs`
- `src/Synex.Server/Synex.Server.csproj`, `Program.cs`
- `src/Synex.Probe/Synex.Probe.csproj`, `Program.cs`
- `tests/Synex.Tests/Synex.Tests.csproj`
- `data/definitions/.gitkeep`, `data/catalog/.gitkeep`
