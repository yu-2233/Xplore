# Changelog

## 2.1.0 — 2026-12-29

### Fixed
- Reject CIFs that rely on a non-standard H-M axis/origin symbol without explicit symmetry operations, validate explicit symmetry-operation closure and consistency with the declared space-group number, reject malformed atom coordinate rows and missing cell angles instead of silently altering the model, and preserve rhombohedral metrics for trigonal P groups in rhombohedral axes. Removed malformed H-M lookup aliases and added standard-setting H-M aliases derived from spglib.
- Refine atomic coordinates on special positions along their symmetry-allowed directions instead of freezing all three coordinates of every special-position site.
- Guard the UI against uncaught crystallinity / crystallite-size input errors, keep the current dataset when opening a new file fails, refuse to save a project over its source data file (or without the `.xplore.json` extension), quarantine invalid settings files, and synchronize smoothing parameters only when smoothing is enabled.
- Include visible reference-overlay values in the plot Y range, enforce the aggregate point limit for multi-range RAW1/RAW4 files, reject BRML manifests with missing members, honor cancellation during reflection enumeration/profile accumulation, and decimate dense plot series per pixel column to keep painting responsive.
- Complete missing Chinese translations for settings, project/JSON, XRD reader, export and plot validation error messages; refresh hover text and uppercase section-header styling on language changes; restore case-insensitive baseline method selection.
- Correct the Savitzky-Golay `Rᵀ` solve index, remove silent negative-value clipping, and reuse one
  QR decomposition per window; smoothing now preserves low-order polynomials and matches scipy-style
  interpolation without corrupting linear signals.
- Stop AirPLS before it solves a rank-deficient weight system, equilibrate Whittaker systems for
  very large Lambda values, and reject non-finite pivots instead of silently continuing.
- Keep cubic lattice refinement tied to `A=B=C`, refresh the final reflection cache before building
  the peak table, and honor the X/Y mixing parameters for FWHM-only instrumental resolution tables.
- Allow pure-Gaussian fixed Caglioti files (`X=0` or `Y=0`), zero-occupancy CIF sites, and widen
  reflection enumeration margins to cover the actual 15×FWHM profile truncation.
- Reject incomplete anisotropic ADP loops, geometrically invalid unit cells, malformed headerless
  data rows, duplicate X values, oversized XML/RAW/text inputs, and overflowing fit statistics.
- Detect text `.raw` files before binary heuristics, remove the unconstrained Rigaku heuristic, sort
  scans into ascending X order, and use round-trip-safe `G17` double formatting.
- Replace hard-coded Cu Kα2 stripping with validated scan metadata or user confirmation, preserve
  the pre-strip scan for raw CSV export, and prevent repeated/double-doublet correction.
- Save current UI processing parameters into project files, keep application-level recent-file and
  language state out of projects, and exclude recent paths from serialized project files.
- Wire batch-conversion cancellation through `ConvertDirectory`, commit CSV/metadata pairs with
  rollback, and remove temporary staging files after success.
- Guard asynchronous file loading, baseline processing, batch conversion and refinement against stale
  results, window-close races and overlapping runs.
- Reject overflowing RAW lengths, non-finite binary data and malformed CSV/CIF rows before allocation
  or processing; preserve zero-occupancy CIF sites and quoted labels.
- Handle rhombohedral and hexagonal settings consistently, validate symmetry operations and numerical
  refinement inputs, preserve positive-definite ADPs, and prevent silent reflection truncation.
- Correct threshold-crossing crystallinity integration, instrumental-width handling and out-of-range
  Kα2 interpolation; stabilize polynomial and Savitzky-Golay fitting.
- Restore processing settings from project files and skip existing batch outputs unless overwrite is
  explicitly enabled; write exports atomically.
- Prevent plot tick loops for extreme ranges, dispose timers/cancellation sources, and clear the
  reference overlay when plot data is cleared.
- Reject infinite-order symmetry shears by validating the finite crystallographic order of parsed
  rotation matrices.
- Treat 2θ = 180° as a valid d-spacing result and return zero for non-finite calculator results.
- Reject invalid anomalous-scattering energies and non-finite f′/f″ results with explicit errors.
- Complete the Chinese localization table: all user-facing dialogs, validation messages and error
  messages now have Chinese translations.
- Align the About dialog with the Chinese/English localization table and clarify original-code and
  third-party licensing.
- Make `test.bat` independent of the caller's working directory and add boundary regression tests.
- Correct Kα2 stripping to subtract the Kα2 contribution from the lower-angle Kα1 position using already-corrected intensities (true Rachinger recursion); reject ratios above 1.
- Parse Bruker RAW2 files block by block (block count, variable block-header lengths, multiple ranges, negative steps) instead of assuming one 324-byte header.
- Reject non-standard H-M setting suffixes (`:c`, `:1`, `:2`, …) without explicit symmetry operations while keeping supported `:H`/`:R` settings for R-centred groups; accept explicit rhombohedral symmetry operations for R groups in primitive rhombohedral cells; reject out-of-range CIF space-group numbers.
- Let Levenberg-Marquardt retry or zero a single invalid finite-difference perturbation instead of aborting the whole refinement, and report a no-improvement stop accurately.
- Preserve genuine anisotropic CIF Uij values in non-orthogonal cells; pick the first occupied site as the scale/occupancy reference; honour an explicit crystal-system choice for rhombohedral cells; bound preferred-orientation hkl indices.
- Correct the Williamson-Hall microstrain report (slope is already ε for x = 4 sinθ); fix the Whittaker polynomial early-exit degree; make ARPLS/AsLS handle degree-d polynomial signals.
- Reject BRML manifests with missing referenced members; reject non-2Theta XRDML named axes and unsupported RAW4 scan types; keep valid Locked Coupled scans.
- Fix resolution-table parsing for `x,FWHM`-style headers, single-row tables and inconsistent column counts; reject invalid CIF Biso/Uiso values and fall back to the label when `type_symbol` is a missing-value marker.
- Disambiguate batch-conversion output-name collisions; cap CIF/text sizes and token counts before large allocations; complete Chinese translations for all error messages; keep the Kα2-stripped state from re-enabling the Cu Kα2 doublet in the refinement dialog.

### Changed
- Refresh the desktop UI with a unified light Swiss-minimal theme (`src/Theme.cs`): card-based side
  panels, one blue accent, Segoe UI / Consolas typography, rounded cards, themed menu, toolbar and
  status renderers, underline tab strip in the refinement dialog, modern data grid, styled dialogs,
  accessible contrast and focus states, plus Chinese translations for the new section headers.
- Document both conventional hexagonal and primitive rhombohedral R settings, and clarify that batch
  conversion writes to `csv_results` under the input folder by default.
- Replace the space-group generator dataset with data derived from the spglib space-group database
  (`src/spg_database.c`, BSD 3-Clause), removing the unresolved `ftherrien/spg-generators` source;
  add `LICENSES/spglib-BSD-3-Clause.txt` and update `THIRD_PARTY_NOTICES.md`.
- Include license files, third-party notices and the README in the CI artifact.
- Add third-party license notices and full MPL-2.0/pymatgen/spglib license texts.
- Ignore generated `tests/TestRunner.exe` in `.gitignore`.
- Unify the application manifest version at 2.1.0.0.

## 1.2.0 — 2026-12-28

### Added
- Settings persistence: last-used processing parameters (method, Lambda, smoothing, etc.) are saved to
  `%APPDATA%\Xplore\settings.json` and restored on startup.
- Recent files menu under File, plus project save/load (`.xplore.json`) capturing data path and params.
- Crystallinity analysis dialog (peak-area method) in the XRD menu.
- Kα2 stripping (Rachinger) utility in the XRD menu.
- d-spacing / 2θ calculator dialog.
- Cancel button for Rietveld refinement (cooperative cancellation via CancellationToken).
- Diagnostic logging to `%APPDATA%\Xplore\xplore.log` (Rigaku parse failures, IO errors).
- CI: upload `Xplore.exe` as a build artifact.

### Improved
- Rigaku `.raw` reader now tries multiple known header layouts and a heuristic scan, with logged
  diagnostics instead of silently swallowed errors.
- Removed `CrystalSystemMode` compiler warning.

### Notes
- Phase identification/search-match, multi-phase Rietveld, dark mode, undo/redo and guided workflows
  are larger items tracked for future releases.

## 1.1.0 — 2026-12-28

### Added
- Rietveld atomic-structure refinement:
  - atomic coordinate refinement for asymmetric sites on general positions (special positions held fixed);
  - per-site occupancy refinement;
  - anisotropic displacement parameters (ADP/Uij): CIF `_atom_site_aniso_U_11` … `_atom_site_aniso_U_23`
    parsing, symmetry-equivalent atoms rotated by their generating operation, site-symmetry constraints
    on Uij, optional Uij refinement (takes the place of isotropic Biso refinement), and equivalent
    isotropic Ueq reporting.
- Preferred-orientation correction (March–Dollase) with configurable hkl axis and initial/refined r.
- Anomalous dispersion f′/f″ calculated with Cromer–Liberman and Kissel–Pratt corrections (Z = 3–92,
  evaluated at the chosen wavelength, including Kα2).
- Instrumental resolution file support: fixed Caglioti U/V/W/X/Y (FullProf-style `GU/GV/GW/LX/LY` and
  optional `Zero`) or a `2theta FWHM [eta]` table (fixed profile; a table without eta keeps X/Y as the
  pseudo-Voigt mixing parameters).
- Atomic-site table in the refinement report (coordinates, occupancy, Ueq and Uij) plus a report
  summary of which structural parameters were refined.
- UI controls: refine atomic coordinates, refine occupancy, refine anisotropic Uij, anomalous
  dispersion, preferred orientation and instrumental resolution file; anisotropic site count shown in
  the CIF info box.
- Regression tests for anomalous factors, resolution files, PO/anomalous/resolution integration,
  anisotropic Uij parsing/constraints, coordinates and occupancy refinement (47 tests).

### Improved
- Structure-factor cache keyed by a structural state version, so coordinate, occupancy, ADP and Biso
  changes invalidate reflections correctly while other parameter changes reuse them.
- Dynamic symmetry expansion uses the current state coordinates and transforms each symmetry-equivalent
  atom's ADP by its generating operation; special-position detection uses the actual general
  multiplicity rather than the raw operator count.
- Numerical safety for non-positive-definite ADP tensors (Debye–Waller damping clamped to ≤ 1).

### Changed
- Refinement notes updated: atomic coordinates, occupancies, anisotropic Uij, preferred orientation,
  anomalous dispersion and instrumental resolution files are supported; refinement remains single-phase
  and special-position coordinates are held fixed.

## 1.0.0

### Added
- XRD refinement (Rietveld) module: load a CIF structure and refine the current pattern by
  whole-pattern least squares — crystal-system-constrained lattice parameters, zero shift,
  TCH pseudo-Voigt profile (Caglioti U/V/W + X/Y), Chebyshev background, scale factor,
  per-site Biso, optional Cu Kα1/Kα2 doublet. Reports Rwp/Rp/Rexp/χ²/GoF, refined parameters
  with estimated standard errors, cell volume, peak table and full report; exports pattern CSV,
  peaks CSV, text report and PNG.
- Rigaku (Japan) binary `.raw` format support, plus text-based `.raw`/`.ras`/`.txt`/`.xye`
  exports.
- Vector plot export: `Save Plot EMF (vector)...` writes an Enhanced Metafile of the plot.
- Overlay Reference: overlay a second XRD pattern for comparison.
- Numerical regression test harness (`test.bat`) and GitHub Actions CI build/test workflow.
- Asynchronous, non-blocking UI for file opening, processing and refinement.
- Crystallite size analysis (Scherrer + Williamson-Hall) dialog in the refinement window.
- Batch refinement: refine all XRD files in a folder with one CIF and export a summary CSV.
- Durbin-Watson diagnostic in the refinement report.

### Features
- Read `.brml`, `.raw` (Bruker RAW1/2/4 and Rigaku binary/text), `.xrdml`, `.csv`, `.xy`,
  `.xye`, `.ras`, `.txt`.
- Batch convert folders to two-column CSV with optional metadata JSON.
- Baseline correction: ARPLS, AirPLS, AsLS, iModPoly, ModPoly, Polynomial, None.
- Savitzky-Golay smoothing matching `scipy.signal.savgol_filter(mode="interp")`.
- Live preview on parameter change; two stacked plots with zoom/pan/hover readout.
- Save CSV / Save Corrected / Save Plot (PNG) / Save Plot (EMF).

### Notes
- Single-phase refinement; atomic coordinates and occupancies are fixed.
- No preferred-orientation correction, anomalous dispersion or instrumental resolution file.
