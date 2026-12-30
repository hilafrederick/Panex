# Panex v1.0.0-beta.1 — Public Beta Pre-Release

Released 30 December 2026 · Windows 10 (1809+) / Windows 11 (`x64`)

- **[Download Windows Installer (`Panex-v1.0.0-beta.1-win-x64-Setup.exe`, 82.8 MiB)](https://github.com/hilafrederick/Panex/releases/download/v1.0.0-beta.1/Panex-v1.0.0-beta.1-win-x64-Setup.exe)**
- [SHA256SUMS.txt](https://github.com/hilafrederick/Panex/releases/download/v1.0.0-beta.1/SHA256SUMS.txt) · [Release page](https://github.com/hilafrederick/Panex/releases/tag/v1.0.0-beta.1) · [Project website](https://hilafrederick.github.io/Panex/)

The installer bundles `.NET 8` and `Windows App SDK 1.8` self-contained — **no separate runtime installation is required**. Custom materials are stored per user in `%LOCALAPPDATA%\Panex\Data\Material_User.json`, and theme preferences in `%LOCALAPPDATA%\Panex\theme.txt`.

> **SmartScreen:** Public beta binaries are unsigned (not Authenticode code-signed). Windows SmartScreen may display an “unknown publisher” warning. Verify the SHA-256 checksum before running.

> **Public Beta:** This pre-release is intended for public testing and feedback before the next stable release. Please report bugs, UX issues, or numerical discrepancies via [GitHub Issues](https://github.com/hilafrederick/Panex/issues/new/choose).

## Verify Downloads

In PowerShell, open the folder containing the downloaded installer and run:

```powershell
Get-FileHash .\Panex-v1.0.0-beta.1-win-x64-Setup.exe -Algorithm SHA256
```

Expected SHA-256 (`86,844,900` bytes):

```text
118716c3b7da4fa1abb01578ec7fb560a40144c9a41e8ac4b9131064593fceb3  Panex-v1.0.0-beta.1-win-x64-Setup.exe
```

Compare against [SHA256SUMS.txt](https://github.com/hilafrederick/Panex/releases/download/v1.0.0-beta.1/SHA256SUMS.txt).

## What's New in `v1.0.0-beta.1`

- **Updated Branding & Assets:** New transparent Spectrum P-Ribbon mark across `Panex.ico`, `app.ico`, `logo.png`, and MSIX tile/splash assets; cleaner empty state and Material Composer header icon.
- **UI & Table Polish:** Refined `MainWindow`, `PhysicsDataTableControl`, and plot settings layouts; added `ClipboardHelper` and reusable `MaterialLibraryGrid`.
- **Physics & Data Refinements:** Refinements across NIST XCOM, LLNL EPDL, buildup factor, and periodic table services, models, and view models; removed unused XCOM index files (`ATWTS.DAT`, `ENB.DAT`, `HASH1.DAT`, `HASH2.DAT`, `INDEX.DAT`) and unused `BuildupFactorTypeToBoolConverter`.
- **Unified JENDL-5 Photonuclear Data & DOST-PNRI Attribution:** Includes all changes since the original `v1.0.0` release tag (Nov 13, 2026), including the unified `pn_jendl5_xs.csv` refactor, Ta-180m loading fix, DOST-PNRI copyright, DOST-PCIEERD Project No. 1213067 funding acknowledgement, and clean installer license.
- **Multi-Architecture Packaging & Tests:** Added `win-x64`, `win-x86`, and `win-arm64` publish profiles, parameterized `build\build-release.bat` / `build\InnoSetup.iss`, and expanded unit test coverage (`MaterialLibraryTests`, `PhysicsTableTests`, `WorkspaceTests`, `XcomDataServiceTests`).
- **Release Site & Repository Readiness:** Added the [GitHub Pages website](https://hilafrederick.github.io/Panex/), issue templates, `CITATION.cff`, `CONTRIBUTING.md`, `SECURITY.md`, and `CHANGELOG.md`.

## Known Scope & Limitations

- Only the Windows `x64` installer (`Setup.exe`) is attached to this release; `win-arm64` and `win-x86` publish profiles are provided for source builds.
- Installer binaries are unsigned (Authenticode code signing is not yet configured).
- Linear Attenuation and Depths tabs require a positive material density (`ρ > 0`); Buildup Factors cover the ANSI/ANS-6.4.3 parameter set (`23` elements, `0.015–15.0 MeV`).
- Always verify critical radiation-shielding or dosimetry calculations independently against primary evaluated standards and reference tools.

## Licensing & Attribution

- **Application source code:** [Apache License, Version 2.0](https://github.com/hilafrederick/Panex/blob/v1.0.0-beta.1/LICENSE).
- **Datasets & third-party libraries:** Bundled scientific reference datasets (`Panex/Data/`) and NuGet dependencies remain governed by their respective terms and citations — see [NOTICE](https://github.com/hilafrederick/Panex/blob/v1.0.0-beta.1/NOTICE).
- **Author & Funding:** Frederick C. Hila, DOST-PNRI. Primarily funded and monitored by **DOST-PCIEERD Project No. 1213067**.
