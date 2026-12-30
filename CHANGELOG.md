# Changelog

All notable changes to Panex are documented in this file.

## [1.0.0-beta.1] — 2026-12-30 (Public Beta Pre-Release)

First public beta release for community testing and feedback, built from the updated Panex branding, UI polish, and physics/data refinements.

### Added
- Multi-architecture publish profiles (`win-x64`, `win-x86`, `win-arm64`) and parameterized `build\build-release.bat` / `build\InnoSetup.iss` installer scripts.
- Unit test coverage for material library persistence/management (`MaterialLibraryTests`), physics table construction (`PhysicsTableTests`), workspace flows (`WorkspaceTests`), and NIST XCOM parsing/interpolation (`XcomDataServiceTests`).
- `ClipboardHelper` utility and reusable `MaterialLibraryGrid` control.
- GitHub Pages release site (`site/`), automated deployment workflow (`.github/workflows/pages.yml`), issue templates, `CITATION.cff`, `CONTRIBUTING.md`, `SECURITY.md`, `RELEASE_NOTES.md`, and `SHA256SUMS.txt` release verification.

### Changed
- Replaced branding icons and logos with the transparent Spectrum P-Ribbon mark (`Panex.ico`, `app.ico`, `logo.png`, and MSIX tile/splash assets); removed unused `LockScreenLogo.scale-200.png`.
- Simplified the empty state and updated the Material Composer header icon and UI polish across `MainWindow`, `PhysicsDataTableControl`, and plot settings.
- Refined NIST XCOM, LLNL EPDL, buildup factor, and periodic table services, models, and view models.
- Removed unused NIST XCOM index/auxiliary files (`ATWTS.DAT`, `ENB.DAT`, `HASH1.DAT`, `HASH2.DAT`, `INDEX.DAT`) and unused `BuildupFactorTypeToBoolConverter`.
- Updated `NOTICE`, `.gitignore`, and installer publisher/support/updates URLs.

## [1.0.0] — 2026-11-13 (Initial Public Release)

- Initial public release of Panex (Apache-2.0 source license, Windows x64 `Setup.exe` installer).
- Dual switchable photoatomic cross-section databases: LLNL EPDL (EPICS2025) and NIST XCOM (`Z = 1–100`).
- Unified JENDL-5 photonuclear CSV (`pn_jendl5_xs.csv`, 286 nuclides; commit `4188f0f` followed on 2026-11-14 with Ta-180m loading fix).
- Six synchronized physics tabs: Cross Section, Mass Attenuation, Linear Attenuation, Depths, Effective Z, and Buildup Factors (ANSI/ANS-6.4.3).
- Reference material libraries (NIST SRD-124 ESTAR and PNNL-15870 Rev. 2) plus persistent custom materials.
- DOST-PNRI copyright, DOST-PCIEERD Project No. 1213067 funding acknowledgement, and clean installer license (`7560081`, 2026-11-14).
