# Panex — Photon Attenuation & Cross-Section Studio

Panex is a native Windows desktop application for calculating, visualizing, and comparing photon interaction cross sections, attenuation coefficients, shielding depths, effective atomic numbers (*Z*<sub>eff</sub>), and gamma-ray buildup factors across elements, chemical compounds, custom mixtures, and standard reference materials.

Built with C# (.NET 8), WinUI 3, and ScottPlot 5 at the **Department of Science and Technology – Philippine Nuclear Research Institute (DOST-PNRI)**, Panex brings together **LLNL EPDL (EPICS2025)** and **NIST XCOM** photoatomic cross-section models alongside **JENDL-5** photonuclear data and **ANSI/ANS-6.4.3** buildup factor parameters in a single interactive workspace.

## Download for Windows 10/11 (x64) — v1.0.0-beta.1

- **[Download Windows Installer (`Setup.exe`, 82.8 MiB)](https://github.com/hilafrederick/Panex/releases/download/v1.0.0-beta.1/Panex-v1.0.0-beta.1-win-x64-Setup.exe)** — self-contained installer with Start Menu and optional Desktop shortcuts.
- [Project website](https://hilafrederick.github.io/Panex/) · [Release notes & assets](https://github.com/hilafrederick/Panex/releases/tag/v1.0.0-beta.1) · [SHA-256 checksums](https://github.com/hilafrederick/Panex/releases/download/v1.0.0-beta.1/SHA256SUMS.txt)

No separate `.NET 8` or `Windows App SDK` installation is required. `LICENSE` and `NOTICE` are installed in the application folder; custom materials are stored per user in `%LOCALAPPDATA%\Panex\Data\Material_User.json`, and theme preference in `%LOCALAPPDATA%\Panex\theme.txt`.

> **Before running:** Public beta binaries are unsigned (not Authenticode code-signed), so Windows SmartScreen may display an “unknown publisher” warning. Verify the installer against [SHA256SUMS.txt](https://github.com/hilafrederick/Panex/releases/download/v1.0.0-beta.1/SHA256SUMS.txt) using PowerShell (`Get-FileHash`). See [RELEASE_NOTES.md](RELEASE_NOTES.md#verify-downloads).

> **Public beta:** `v1.0.0-beta.1` is published for community testing and feedback. Please report bugs, UX suggestions, or numerical discrepancies via [GitHub Issues](https://github.com/hilafrederick/Panex/issues/new/choose).

## Quick Start

1. Download and run `Panex-v1.0.0-beta.1-win-x64-Setup.exe`, review the Apache License 2.0 terms, and launch **Panex**.
2. Choose **LLNL EPDL (EPICS2025)** or **NIST XCOM** from the **Database** selector in the title bar.
3. Click **Create material** (element, compound formula, or atom/weight-fraction mixture) or **Load from library** (**NIST SRD-124 ESTAR** or **PNNL-15870 Rev. 2**).
4. Explore the six synchronized physics tabs, switch between **Chart** and **Data**, enable **Compare** to overlay multiple materials, and export **SVG/PNG** plots or copy tab-delimited tables.

<!-- Screenshots drop-in placeholder: place PNG/WebP captures in site/assets/ and uncomment
| Workspace Overview | Comparison & Data Table |
| :---: | :---: |
| [![Panex Main Workspace](site/assets/screenshot-main.webp)](site/assets/screenshot-main.webp) | [![Panex Comparison View](site/assets/screenshot-compare.webp)](site/assets/screenshot-compare.webp) |
-->

---

## Key Features

| Capability | Summary |
| :--- | :--- |
| **Dual Photoatomic Libraries** | Live-switchable **LLNL EPDL (EPICS2025)** (`Z = 1–100`, up to `100 GeV`, photoelectric subshells & edges) and **NIST XCOM** (`Z = 1–100`, `1 keV – 100 GeV`, log-log cubic spline, threshold-reduced pair/triplet, and hybrid photoelectric interpolation). |
| **Photonuclear & Isotopic Data** | **JENDL-5** total photoabsorption cross sections (`MT=3` / `MT=5`) across **286 nuclides** (`84` elements), with per-isotope filtering in plots and data tables, plus **288 natural isotopes**. |
| **Material Composer & Libraries** | Create **Elements** (`100` elements, `Z = 1–100`), **Compounds** (chemical formula parser, e.g., `H2O`, `NaCl`, `Fe2O3`), or **Mixtures** (atom or weight/mass fraction). Load from **NIST SRD-124 ESTAR** (`117` materials) and **PNNL-15870 Rev. 2** (`411` materials), or save persistent custom materials. |
| **Six Synchronized Physics Tabs** | **Cross Section** (`barns/atom`), **Mass Attenuation** (`cm²/g`), **Linear Attenuation** (`cm⁻¹`, requires `ρ > 0`), **Depths** (`cm`: `MFP`, `HVL`, `TVL`, arbitrary *n*-th value layer), **Effective Z** (*Z*<sub>eff</sub>), and **Buildup Factors** (ANSI/ANS-6.4.3 **EBF**, **EABF**, and *Z*<sub>eq</sub>). |
| **Multi-Material Comparison** | Check multiple materials in the sidebar to overlay and tabulate side by side across all six tabs, with **Direct** and **Interpolated** *Z*<sub>eff</sub> methods. |
| **Diagnostics & Export** | Composition inspector (Z, symbol, atomic mass, atom %, mass %), photoelectric X-ray absorption edge table (`keV` / `MeV`), **ScottPlot 5** log/linear axes, crosshair & energy inspector, custom axis bounds, curve styling, Light/Dark theme persistence, **SVG/PNG** plot export, and clipboard copy using natural or custom energy lists (`MeV`). |

---

## System Requirements

### Running the Release Installer (`Setup.exe`)
- **OS:** Windows 10 version 1809 (`10.0.17763.0`) or later / Windows 11 (`x64`)
- **Runtime:** None required — `.NET 8` and `Windows App SDK 1.8` are bundled self-contained (`win-x64`).

### Building from Source
- **SDK:** `.NET 8.0 SDK` (`net8.0-windows10.0.19041.0`; newer SDKs such as `.NET 11` also build with the workload/targeting pack)
- **Platform Tooling:** Windows 10/11 SDK (`10.0.26100`) and Visual Studio 2022 with Desktop C# / WinUI 3 (Windows App SDK 1.8) tooling
- **Optional (Installer Packaging):** [Inno Setup 6](https://jrsoftware.org/isinfo.php) (`ISCC.exe`)

```powershell
git clone https://github.com/hilafrederick/Panex.git
cd Panex

# Run unit tests (x64)
dotnet test Panex.Tests/Panex.Tests.csproj -c Release -p:Platform=x64

# Build Release (x64)
dotnet build Panex/Panex.csproj -c Release -p:Platform=x64

# Package self-contained Windows installer into dist/
cmd /c build\build-release.bat --no-pause
```

See [CONTRIBUTING.md](CONTRIBUTING.md) for development and packaging details (`win-x64`, `win-x86`, and `win-arm64` publish profiles are included).

---

## Scientific Data Sources & Attribution

Bundled nuclear, atomic, and material datasets live under [`Panex/Data/`](Panex/Data/) and are documented in [`NOTICE`](NOTICE):

| Dataset / File | Description | Source & Reference |
| :--- | :--- | :--- |
| `PA_EPDL_2025/` | Photoatomic cross sections & subshell absorption edges (`Z = 1–100`) | LLNL Evaluated Photon Data Library (EPDL / EPICS2025) |
| `PA_NIST_XCOM/` | Photon cross sections, thresholds & hybrid grids (`Z = 1–100`) | NIST XCOM v3.1 (M. J. Berger & J. H. Hubbell, NBSIR-87) |
| `PN_JENDL5/` | Photonuclear total photoabsorption cross sections (`pn_jendl5_xs.csv`; `286` nuclides, `MT=3` / `MT=5`) | JENDL-5 Photonuclear Data File, JAEA Nuclear Data Center |
| `ANSI_EBF.csv`, `ANSI_EABF.csv` | G-P buildup factor parameters (`23` elements, `0.015–15.0 MeV`) | ANSI/ANS-6.4.3 Standard |
| `Material_NIST-ESTAR.json` | Reference elements & compounds (`117` entries) | [NIST SRD-124](https://dx.doi.org/10.18434/T4NC7P) |
| `Material_PNNL-15870-Rev2.json` | Compendium material compositions (`411` entries) | Detwiler et al., [PNNL-15870 Rev. 2](https://doi.org/10.2172/1782721) (Apr. 2021) |
| `Elements.csv`, `Isotopes.csv` | Atomic weights (`100` elements) & natural abundances/masses (`288` isotopes) | Standard elemental & isotopic reference tables |

---

## Documentation & Support

- [Project website](https://hilafrederick.github.io/Panex/) · [Release notes](RELEASE_NOTES.md) · [Changelog](CHANGELOG.md)
- [Contributing](CONTRIBUTING.md) · [Security policy](SECURITY.md) · [Citation metadata](CITATION.cff)
- [Report a bug, suggest a feature, or ask a question](https://github.com/hilafrederick/Panex/issues/new/choose)

---

## Funding, Attribution & Citation

- **Author / Developer:** Frederick C. Hila (`fchila@pnri.dost.gov.ph` · ORCID [0000-0002-4877-2187](https://orcid.org/0000-0002-4877-2187)) — Department of Science and Technology – Philippine Nuclear Research Institute (DOST-PNRI)
- **Copyright:** Copyright © 2026 Department of Science and Technology – Philippine Nuclear Research Institute (DOST-PNRI)
- **Funding:** Primarily funded and monitored by the **Department of Science and Technology – Philippine Council for Industry, Energy and Emerging Technology Research and Development (DOST-PCIEERD)** under **Project No. 1213067**.

If you use Panex in published research or engineering reports, please cite **Panex** (see [`CITATION.cff`](CITATION.cff) or GitHub's **Cite this repository**) alongside the underlying nuclear/atomic data libraries used in your calculation (LLNL EPDL / EPICS2025, NIST XCOM, JENDL-5, ANSI/ANS-6.4.3, PNNL-15870 Rev. 2, and/or NIST SRD-124).

---

## License

- **Panex Application Source Code:** Licensed under the **Apache License, Version 2.0** — see [`LICENSE`](LICENSE) and [`NOTICE`](NOTICE).
- **Datasets & Third-Party Libraries:** Bundled reference datasets (`Panex/Data/`) and NuGet dependencies (`CommunityToolkit.Mvvm`, `CommunityToolkit.WinUI`, `Microsoft.Extensions.DependencyInjection`, `ScottPlot.WinUI`, `SkiaSharp`, `HarfBuzzSharp`, `WinUIEx`, `Windows App SDK`) remain governed by their respective original terms, licenses, and citations — see [`NOTICE`](NOTICE).
