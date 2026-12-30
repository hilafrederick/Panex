# Contributing to Panex

Researchers, engineers, educators, students, and developers are welcome to contribute.

- [Ask a question or report a bug](https://github.com/hilafrederick/Panex/issues/new/choose). For numerical discrepancies, include the Panex version, active database (LLNL EPDL or NIST XCOM), material composition/density, energy grid, and reference value if available. Report security issues privately (see [SECURITY.md](SECURITY.md)).
- Pull requests are welcome for physics bug fixes, data-handling improvements, tests, UI polish, and documentation.
- For substantial physics model or dataset changes, open an issue first to align on references, interpolation behavior, and regression tests.

## Local Development Setup (Windows x64)

### Prerequisites

- [.NET 8.0 SDK](https://dotnet.microsoft.com/download/dotnet/8.0) (targeting `net8.0-windows10.0.19041.0`; newer SDKs such as .NET 11 can also build with the .NET 8 workload/targeting pack).
- Visual Studio 2022 with Desktop C# / WinUI 3 (Windows App SDK 1.8) tooling and Windows 10/11 SDK (`10.0.26100`).
- Optional: [Inno Setup 6](https://jrsoftware.org/isinfo.php) (`ISCC.exe`) for compiling the Windows installer.

### Build and Test

From the repository root in PowerShell:

```powershell
# Run the unit test suite (x64)
dotnet test Panex.Tests/Panex.Tests.csproj -c Release -p:Platform=x64

# Build the desktop application (Release, x64)
dotnet build Panex/Panex.csproj -c Release -p:Platform=x64

# Publish a self-contained x64 build
dotnet publish Panex/Panex.csproj -c Release -p:PublishProfile=win-x64 -p:WindowsAppSDKSelfContained=true
```

### Build the Windows Installer

`build\build-release.bat` reads `<Version>` from `Panex\Panex.csproj`, clears `dist\`, publishes a self-contained English-only build, and compiles `dist\Panex-v<version>-<arch>-Setup.exe` via Inno Setup 6:

```powershell
cmd /c build\build-release.bat --no-pause
```

Pass `x64` (default), `arm64`, or `x86` to target another architecture profile.

## License & Notices

Contributions submitted to this repository are governed by Section 5 of the [Apache License, Version 2.0](LICENSE). Please preserve all third-party library and scientific dataset attributions in [`NOTICE`](NOTICE), and avoid committing local tooling, credentials, or generated build outputs under `dist/`.
