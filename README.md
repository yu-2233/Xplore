# Xplore

一个极简、零安装的 Windows XRD 数据处理工具：`.brml/.raw/.xrdml → CSV` 转换、基线校正、Savitzky-Golay 平滑、XRD 精修（Rietveld）、曲线可视化与多种分析工具。单个程序，无需安装 Python/pip 或任何运行库，无需联网，Windows 10/11 直接运行。界面默认中文，可在“语言(L)”菜单切换中文 / English。

> 预编译的完整发行文件夹位于 [`Xplore 2.0/`](Xplore%202.0/)，直接运行 `Xplore 2.0\Xplore.exe`（或在下方直接下载单独 exe）。源码在 `src/`，测试在 `tests/`；在仓库根目录运行 `build.bat` / `test.bat` 可重新构建并运行全部 188 项回归测试。

## 功能说明

- **数据读取**：Bruker `.brml`（DataViews 感知、优先 `Final` 路径、多扫描）、Bruker `.raw`（RAW2 / RAW4.00 / RAW1.01 / Rigaku 二进制与文本，支持多范围/多扫描）、PANalytical `.xrdml`（支持 `counts × beamAttenuationFactors`），以及 `.csv` / `.xy` / `.xye` / `.ras` / `.txt` 两列数据。
- **批量转换**：选择输入/输出文件夹，可选递归子文件夹与 `.metadata.json`；多扫描输出 `name_scan1.csv` 等；同目录同名文件优先级 `.brml > .xrdml > .raw`，输出重名会自动消歧；默认跳过已存在输出，可显式勾选覆盖。
- **基线校正**：`ARPLS`（默认）、`AirPLS`、`AsLS`、`iModPoly`、`ModPoly`、`Polynomial`、`None`，参数 Lambda / Diff order / Max iter / Tolerance / Poly order 可调，修正后强度保持非负。
- **Savitzky-Golay 平滑**：窗口 `11`、阶数 `3`，可开关；边缘处理与 `scipy.signal.savgol_filter(mode="interp")` 一致。
- **XRD 精修（Rietveld）**：加载 CIF 结构，按全谱最小二乘精修晶胞参数（按晶系约束）、零点漂移、TCH 伪 Voigt 峰形（Caglioti U/V/W + X/Y）、Chebyshev 背景、标度因子、各位点 Biso 或各向异性 Uij、可选原子坐标与占位度、Cu Kα1/Kα2 双线、March-Dollase 择优取向、反常散射（Cromer-Liberman f′/f″）与仪器分辨率文件；输出观测/计算/背景/差值曲线、Bragg 刻度、Rwp/Rp/Rexp/χ²/GoF、参数表（含估计误差）、原子位点表、峰表与完整报告，可导出拟合 CSV、峰表 CSV、文本报告和 PNG。
- **分析与辅助工具**：结晶度分析（峰面积法）、Kα2 剥离（Rachinger）、d 值 / 2θ 计算器、晶粒尺寸分析（Scherrer / Williamson-Hall）、批量精修（同一 CIF 精修文件夹并导出汇总 CSV）。
- **曲线可视化**：上下双图（原始+基线、校正+平滑）、滚轮缩放、拖动平移、双击复位、悬停读数、叠加参考图谱；支持 PNG 与矢量 EMF 导出。
- **界面与持久化**：统一浅色主题与卡片式侧栏、中英文即时切换、参数修改实时预览、异步加载/处理与取消、项目保存/加载（`.xplore.json`）、最近文件、设置持久化、`%APPDATA%\Xplore` 诊断日志。

## 下载与安装

- **直接下载 exe（v2.1.0）**：<https://github.com/yu-2233/Xplore/releases/download/v2.1.0/Xplore.exe>
- **完整发行包（v2.1.0）**：<https://github.com/yu-2233/Xplore/releases/download/v2.1.0/Xplore-2.1.0.zip>（解压后运行 `Xplore 2.0\Xplore.exe`，包含示例数据、截图与许可文件）
- **Releases 页面**：<https://github.com/yu-2233/Xplore/releases/tag/v2.1.0>

下载后双击 `Xplore.exe` 即可运行；运行时仅需 Windows 10/11 自带的 .NET Framework 4.x，无需 Python、pip、第三方 DLL 或安装程序。也可以把 XRD 文件拖到窗口、通过命令行 `Xplore.exe sample.brml` 或 Windows“打开方式”启动。

**SHA-256：**

```text
b5d06cf093ca58001173059ea426551523fdfecbc319ee1abcd9bc5c11d1fa92  Xplore.exe
d86699d073ae0ae4ad480225ff39a5ddbcd2c93f09a19c5210510b28a5dd99ba  Xplore-2.1.0.zip
```

## 更新说明（v2.1.0）

更新日志：详细历史见 [CHANGELOG.md](CHANGELOG.md)（发行包内为 [`Xplore 2.0/CHANGELOG.md`](Xplore%202.0/CHANGELOG.md)）。

### 相比 v2.0.0 新增

- **全谱 Rietveld 精修（XRD 精修）**：CIF 读取与对称性展开、晶胞/零点/TCH 峰形/Chebyshev 背景/标度因子/Biso/各向异性 Uij/坐标与占位度精修、Kα1/Kα2 双线、March-Dollase 择优取向、Cromer-Liberman 反常散射、仪器分辨率文件、Rwp/Rp/Rexp/χ²/GoF、峰表/原子位点表/完整报告与多种导出。
- **更多数据格式**：Bruker RAW2 / RAW4.00 / RAW1.01、Rigaku `.raw`、`.xrdml`（含 counts × beamAttenuationFactors）、`.xye` / `.ras` / `.txt`。
- **新增工具**：Kα2 剥离、结晶度分析、d 值/2θ 计算器、晶粒尺寸（Scherrer / Williamson-Hall）、批量精修、项目文件（`.xplore.json`）、设置持久化、最近文件、叠加参考图谱、EMF/PNG 导出、诊断日志。
- **界面与交互**：全新浅色主题与卡片式界面、中英文切换、实时预览、异步加载/处理/精修与取消、绘图缩放/平移/悬停读数、密集曲线按像素列抽稀。

### 可靠性与正确性修复

- 修正 Kα2 剥离方向与 Rachinger 递推（使用低角已校正值）；拒绝大于 1 的 Kα2 比例。
- 修正 Bruker RAW2 解析：按块数、变长块头、多范围与负步长读取，避免把多块文件拼成一条扫描。
- 严格校验 CIF 对称性：非标准 H-M 轴/原点后缀（如 `:c`、`:1`、`:2`）无显式对称操作时拒绝；支持 R 中心群原始菱方设置的显式对称操作；拒绝越界空间群编号；`type_symbol` 缺失标记回退到 label；非法/越界 Biso、Uiso 报错。
- 稳健的 Levenberg-Marquardt 精修：单个参数扰动失效不再中止整次精修；非正交晶胞保留真实各向异性 Uij；标度因子/占位度参考位点避开零占位位点；显式晶系选择不再被菱方自动检测覆盖；限制择优取向轴指数范围。
- 修正 Williamson-Hall 微应变（对 `x = 4 sinθ` 斜率即 ε）；修正 Whittaker 多项式零空间判定；修正 ARPLS/AsLS 在 d 次多项式信号上的行为。
- BRML 清单缺失引用成员时直接报错；拒绝 XRDML 非 2θ 命名轴与 RAW4 不支持的扫描类型；保留有效 Locked Coupled 扫描。
- 修正仪器分辨率文件解析（`x,FWHM` 等表头、单行表、列数不一致）；批处理输出重名自动消歧；CIF/文本输入上限与流式解析；补齐全部中文错误消息；Kα2 剥离后精修对话框不再默认重新勾选 Cu Kα2 双线。
- 回归测试由 157 项扩展至 **188 项**（新增 `tests/AuditRegressionTests.cs`），覆盖上述修复场景。

---

## 详细说明文档（完整 README 原文）
A tiny, zero-install Windows desktop app for XRD data: file conversion, baseline correction,
Savitzky-Golay smoothing, Rietveld refinement and curve visualization.
The interface is **Chinese by default** and can be switched between 中文 and English from the **Language** menu.

一个极简的 XRD 数据处理工具：`.brml/.raw/.xrdml → CSV` 转换、基线矫正、Savitzky-Golay 平滑、XRD 精修（Rietveld）和曲线可视化。
单个 exe，无需安装 Python/pip 或任何运行库，无需联网，Windows 10/11 直接运行。界面默认中文，可在“语言(L)”菜单切换中文 / English。

![Xplore screenshot](Xplore%202.0/docs/screenshot.png)

## Features

- **Read XRD files**: Bruker `.brml` (DataViews-aware, prefers `Final` route, multi-scan), Bruker `.raw`
  (RAW2 / RAW4.00 / RAW1.01, multi-range), PANalytical `.xrdml` (including `counts × beamAttenuationFactors`),
  plus `.csv` / `.xy` / `.xye` / Rigaku `.ras` / `.txt` two-column data.
- **Batch convert** to two-column CSV (`2theta_deg,intensity`): choose input/output folders, optional
  subfolder recursion, optional `.metadata.json`. Multi-scan files become `name_scan1.csv`, `name_scan2.csv`, …
  When a folder has the same stem in several formats, priority is `.brml > .xrdml > .raw`.
  The default output folder is `csv_results` under the selected input folder. Existing output files
  are skipped by default; enable overwrite explicitly in the batch dialog.
- **Baseline correction** (same parameter set as the earlier Python tool):
  - Methods: `ARPLS` (default), `AirPLS`, `AsLS`, `iModPoly`, `ModPoly`, `Polynomial`, `None`
  - Parameters: Lambda `1e8`, Diff order `3`, Max iter `100`, Tolerance `1e-6`, Poly order `3`
  - Results match the Python `pybaselines` reference to ~1e-5 relative error; corrected intensities stay non-negative.
- **Savitzky-Golay smoothing**: window `11`, order `3`, can be toggled; edge handling matches `scipy.signal.savgol_filter(mode="interp")`.
- **Rietveld refinement (XRD 精修)**: load a CIF structure and refine the current pattern by whole-pattern
  least squares — crystal-system-constrained lattice parameters, zero shift, TCH pseudo-Voigt profile
  (Caglioti U/V/W + X/Y), Chebyshev background, scale factor, per-site isotropic Biso or anisotropic
  Uij, optional refinement of atomic coordinates and occupancies, optional Cu Kα1/Kα2 doublet,
  optional March-Dollase preferred orientation (chosen hkl axis + r), anomalous dispersion (Cromer-Liberman
  f′/f″ at the chosen wavelength) and an instrumental resolution file (fixed Caglioti U/V/W/X/Y or a
  2θ/FWHM table).
  Shows observed/calculated/background/difference curves with Bragg ticks, Rwp/Rp/Rexp/χ²/GoF,
  peak table (2θ, d, hkl, multiplicity, relative intensity, FWHM) and a full report; exports pattern CSV,
  peaks CSV, text report and PNG.
- **Live preview**: changing any side-panel parameter (method, Lambda, smoothing window/order, etc.)
  automatically re-runs the processing and refreshes the plot; the **Process** button is still available.
- **Curve visualization**: two stacked plots (Original + Baseline, Corrected + Smoothed), mouse-wheel zoom on the
  X axis, drag to pan, double-click to reset, hover for 2θ and intensity readout in the status bar.
- **Tools**: crystallinity analysis (peak-area method), Kα2 stripping (Rachinger), d-spacing / 2θ calculator,
  recent files and project save/load (`.xplore.json`, restores the data path and processing settings;
  co-located data paths are stored relative to the project so the folder can be moved or shared),
  diagnostic log in `%APPDATA%\Xplore\`.
- **Export**:
  - `Save CSV` → two-column original data
  - `Save Corrected` → five-column CSV: `2theta_deg,intensity_original,intensity_baseline,intensity_corrected,intensity_smoothed`
  - `Save Plot` → 1400×900 white-background PNG
  - `Save Plot EMF (vector)` → vector Enhanced Metafile of the current plot
  - `Overlay Reference...` → overlay a second XRD pattern for comparison

## Rietveld refinement (XRD 精修)

Workflow: open and process a pattern → **XRD > Refine (Rietveld)...** or toolbar **Refine**
(`Ctrl+Shift+R`) → choose a CIF (a same-stem `.cif` next to the data or in a sibling `cif/` folder is
auto-filled) → click **Refine**.

- **CIF input**: unit cell, H-M symbol/number, symmetry operations (`_symmetry_equiv_pos_as_xyz` or
  `_space_group_symop_operation_xyz` loops are preferred; otherwise built-in standard operations for
  all 230 space groups), atom sites, occupancy, Uiso/Biso and anisotropic Uij
  (`_atom_site_aniso_U_11` … `_atom_site_aniso_U_23`). Asymmetric sites are expanded to the
  full unit cell with periodic deduplication.
- **Model**: structure factors with 4-Gaussian atomic scattering factors and the same formula/table as
  pymatgen, Lorentz-polarization factor, full-sphere reflection enumeration (systematic absences come
  from the symmetry-expanded structure), Thompson-Cox-Hastings pseudo-Voigt profile with Caglioti
  Gaussian width (U, V, W) and Lorentzian width (X, Y), Chebyshev background polynomial, one scale
  factor, optional per-site isotropic Biso or anisotropic Uij (site-symmetry constrained, symmetry-
  equivalent atoms rotated by their generating operation), optional refinement of atomic coordinates
  (general positions and symmetry-allowed directions of special positions) and occupancies, and optional Cu Kα1/Kα2
  doublet. Parameters are refined by Levenberg-Marquardt least squares with Poisson (`1/I`) or equal
  weights.
- **Results**: Rwp, Rp, Rexp, reduced χ² and GoF; refined parameters with estimated standard errors;
  cell volume; atomic-site table with coordinates, occupancy, Ueq and Uij; peak table with 2θ, d, hkl,
  multiplicity, relative intensity and FWHM; interactive
  observed/calculated/background/difference plot with Bragg ticks (wheel zoom, drag pan, hover readout);
  exports of pattern CSV, peaks CSV, text report and PNG.
- **Notes and limitations**: single phase; cell, zero shift, profile, background, scale, isotropic
  Biso, anisotropic Uij, positions (general positions and symmetry-allowed special-position directions), occupancies and March-Dollase r can be refined;
  anisotropic Uij are constrained by the site symmetry and take the place of isotropic Biso refinement;
  preferred orientation uses
  the March-Dollase model along a chosen hkl axis (r < 1 enhances 00l-type planes normal to that axis,
  r > 1 enhances planes perpendicular to it, r = 1 has no effect); anomalous dispersion uses
  Cromer-Liberman f′/f″ with Kissel-Pratt corrections for Z = 3–92, evaluated at the chosen wavelength;
  an instrumental resolution file can supply fixed Caglioti U/V/W/X/Y coefficients or a `2theta FWHM
  [eta]` table in place of refined profile parameters; CIFs using a non-standard origin or axis setting should
  carry explicit symmetry operations (as the example CIFs do); rhombohedral R groups support both the
  conventional hexagonal setting (a=b, α=β=90°, γ=120°) and the primitive rhombohedral setting
  (a=b=c, α=β=γ≠90°). The amethyst example pattern has strong preferred orientation, so its Rwp with a
  standard powder model is high (try enabling March-Dollase with axis `0 0 1` and an initial r around
  0.5); with the default settings (including up to 100 iterations) the calcite example refines to
  Rwp ≈ 31% and converges in about 60 iterations.

Instrumental resolution files are plain text. Use either a Caglioti block such as
`U = 0.01`, `V = -0.005`, `W = 0.01`, `X = 0.03`, `Y = 0.02` (FullProf-style `GU`, `GV`, `GW`, `LX`,
`LY` are also accepted, and an optional `Zero = ...`), or a two/three-column `2theta FWHM [eta]` table
with comma, space or tab separators. Lines beginning with `#`, `//` or `;` are comments. When a
Caglioti file is loaded the profile is fixed to those coefficients (the peak-width parameters are no
longer refined); a table without an eta column keeps X/Y as the pseudo-Voigt mixing parameters.

## Usage

Double-click `Xplore.exe`. You can also drag an XRD file onto the window, pass a path on the command line
(`Xplore.exe sample.brml`), or use Windows "Open with".

| Action | Control |
| --- | --- |
| Open XRD data | `Ctrl+Shift+O` or **File > Open XRD Data...** or **Open XRD** button |
| Batch convert XRD folder | **File > Batch Convert XRD Files...** or **Batch Convert** button |
| Close XRD data | `Ctrl+W` or **File > Close XRD Data** |
| Switch language | **语言(L)** / **Language** menu → 中文 (default) / English |
| Process with current parameters | Side-panel **Process (Baseline + Smooth)** button (also automatic on change) |
| Rietveld refinement | **XRD > Refine (Rietveld)...** or toolbar **Refine** (`Ctrl+Shift+R`) |
| Zoom / pan / reset plot | Mouse wheel / left-drag / double-click or **XRD > Reset Plot View** |

Workflow: open a file (or batch-convert a folder) → adjust Method/Lambda/smoothing etc. (plot updates
automatically) → **Save Corrected** / **Save Plot** / **Refine**.

## Example data

Public example patterns are included in [`examples/public-xrd/`](Xplore%202.0/examples/public-xrd/) — real
experimental Cu Kα patterns (2θ = 10–90°) for amethyst (quartz), graphite and calcite, from a
Zenodo dataset published by Adriana Jiménez-Vázquez under CC BY 4.0
(DOI: [10.5281/zenodo.20032690](https://doi.org/10.5281/zenodo.20032690)). See
[`examples/public-xrd/README.md`](Xplore%202.0/examples/public-xrd/README.md) for the full attribution.

Example CIF structures for trying the Rietveld refinement with these patterns are included in
[`examples/cif/`](Xplore%202.0/examples/cif/) (ambient α-quartz, calcite and graphite; see
[`examples/cif/README.md`](Xplore%202.0/examples/cif/README.md) for their COD/source attribution). The refinement
dialog automatically looks for a same-stem `.cif` next to the data or in a sibling `cif/` folder.

Try it quickly:

```bat
Xplore.exe examples\public-xrd\calcite.xy
```

Then open **XRD > Refine (Rietveld)...** (the matching `examples/cif/calcite.cif` is filled in
automatically) and click **Refine**.

## Build from source

No SDK needed: Windows 10/11 includes the .NET Framework 4.x C# compiler (`csc.exe`).
From the source repository root (the folder containing `build.bat`, `src\`, and the
`Xplore 2.0\` release folder), run:

```bat
build.bat
```

It compiles the C# sources in `src\` into `Xplore 2.0\Xplore.exe` in about a second, with no
downloads. The prebuilt `Xplore 2.0\Xplore.exe` is already included, so rebuilding is optional.

Run the numerical regression tests from that same repository root with:
```bat
test.bat
```
The tests automatically locate the example data in `Xplore 2.0\examples\` (or `examples\` when the
source tree is checked out as a standalone folder).

The suite also includes focused fix regressions in `tests/FixRegressionTests.cs` and `tests/AuditRegressionTests.cs`.

Runtime requirements: Windows 10/11 with the built-in .NET Framework 4.x. No Python, no pip, no extra
installers, no registry writes, no background processes. The interface is Chinese by default; switching to
English is remembered in `%APPDATA%\Xplore\language.txt` (created only after you change the language).

## Project layout

```text
Xplore/                    source repository root
├─ src/
│  ├─ Program.cs           entry point, main window and menus
│  ├─ Localization.cs      Chinese/English string table and helpers
│  ├─ Theme.cs             light UI theme: palette, fonts, cards, toolbar/menu renderers
│  ├─ MainForm.Language.cs runtime language switching
│  ├─ MainForm.Xrd.cs      XRD UI, processing, live preview, saving and dialogs
│  ├─ XrdData.cs           brml / raw / xrdml / csv readers and CSV export
│  ├─ XrdAtomicIO.cs       atomic export helper
│  ├─ XrdBaseline.cs       ARPLS/AirPLS/AsLS/poly baselines + Savitzky-Golay
│  ├─ SpaceGroup.cs        symmetry operations, CIF symop parser, H-M lookup
│  ├─ SpaceGroupData.cs    compact 230-space-group generator table and H-M map
│  ├─ SpaceGroupStandardData.cs  standard-setting H-M symbol aliases (spglib)
│  ├─ XrdScattering.cs     atomic X-ray scattering factors
│  ├─ ScatteringData.cs    element scattering coefficient data
│  ├─ XrdAnomalous.cs      Cromer-Liberman anomalous dispersion f'/f''
│  ├─ AnomalousData.cs     anomalous scattering coefficient data
│  ├─ XrdResolution.cs     instrumental resolution file parser/model
│  ├─ XrdCif.cs            CIF reader, cell and symmetry atom expansion
│  ├─ XrdRefine.cs         Rietveld engine, least squares, peak table and exports
│  ├─ XrdRefinePlotPanel.cs refinement plot with observed/calculated/difference curves
│  ├─ XrdRefineForm.cs     refinement dialog
│  ├─ CurvePlotPanel.cs    two-panel curve plot with zoom/pan/hover
│  ├─ XrdBatchForm.cs      batch conversion dialog
│  ├─ XrdCrystallite.cs    Scherrer / Williamson-Hall analysis
│  ├─ XrdCrystallinity.cs  peak-area crystallinity estimate
│  ├─ XrdKa2Strip.cs       Rachinger Kα2 stripping
│  ├─ XrdDspacing.cs       d-spacing / 2θ calculator
│  ├─ XrdProject.cs        project save/load
│  ├─ XrdLog.cs            diagnostic logging
│  ├─ XrdSettings.cs       persistent settings and recent files
│  └─ app.manifest         DPI-awareness manifest
├─ tests/                     regression test runner and test cases
├─ build.bat                  rebuilds Xplore 2.0\Xplore.exe with system csc.exe
├─ test.bat                   builds and runs regression tests
└─ Xplore 2.0/                release folder (copy this whole folder to distribute)
   ├─ Xplore.exe              built runnable program
   ├─ examples/
   │  ├─ public-xrd/          public CC BY 4.0 XRD patterns (amethyst, graphite, calcite)
   │  └─ cif/                 example CIF structures (quartz, calcite, graphite) with attribution
   ├─ docs/
   │  └─ screenshot.png       app screenshot (using the public amethyst pattern)
   ├─ LICENSE                 MIT (original Xplore code)
   ├─ LICENSES/               full third-party license texts
   ├─ THIRD_PARTY_NOTICES.md  derived-code attribution and license scope
   ├─ CHANGELOG.md
   └─ README.md
```

## Scope

Xplore focuses on the core XRD workflow: conversion, baseline correction, smoothing, Rietveld
refinement and plotting.
Runtime preferences and diagnostics are stored under `%APPDATA%\Xplore`
(`settings.json`, optional `language.txt`, and `xplore.log`); recent-file paths are included in the
settings file. Exports are written only to locations you choose. The application does not modify the
project folder merely by running, but batch conversion defaults to creating `csv_results` under the
selected input folder, so that input folder is modified when conversion is run.

## 中文快速说明

- 双击 `Xplore.exe` 打开。
- 界面默认中文；顶部 **语言(L)** 菜单可在 **中文 / English** 之间即时切换，切换结果会自动记住（`%APPDATA%\Xplore\language.txt`），新电脑没有该文件时默认中文。
- `打开 XRD` 打开 `.brml/.raw/.xrdml/.csv/.xy`，或 `批量转换` 选择文件夹批量转 CSV（可勾选包含子文件夹、写出元数据 .metadata.json）。
  批量转换默认在所选输入文件夹下创建 `csv_results` 并输出 CSV，因此运行转换会修改该输入文件夹；可在对话框中更改输出位置。
  右侧选择基线方法（默认 ARPLS）、Lambda、平滑窗口/阶数等参数，**修改参数会自动重新处理并实时刷新图表**（也可点 `处理（基线校正 + 平滑）`）；
  上下图表可滚轮缩放、拖动平移、双击复位，鼠标悬停状态栏显示数值；
  `保存 CSV` 保存两列原始数据，`保存校正` 保存五列处理结果，`保存绘图` 导出 1400×900 PNG。
- **XRD 精修（Rietveld）**：`XRD` 菜单 → `精修 (Rietveld)...`，或工具栏 `精修`（`Ctrl+Shift+R`）。选择 CIF 晶体结构后点击 `精修`：
  可精修晶胞参数（按晶系约束）、零点漂移、TCH 伪 Voigt 峰形（U/V/W/X/Y）、Chebyshev 背景、标度因子、各位点各向同性 Biso 或各向异性 Uij，以及可选精修原子坐标（一般位置及特殊位置的对称允许方向）和占位分数；
  可选 Cu Kα1/Kα2 双线；显示观测/计算/背景/差值曲线、Bragg 刻度、Rwp/Rp/Rexp/χ²/GoF、带估计误差的精修参数表、
  原子位点表（坐标、占位度、Ueq/Uij）、峰表（2θ、d、hkl、多重度、相对强度、FWHM）和完整报告；可导出拟合曲线 CSV、峰表 CSV、文本报告和 PNG。
  单相精修；各向异性 Uij 按位点对称约束精修并取代各向同性 Biso 精修；可选 March-Dollase 择优取向（指定 hkl 轴与 r，r=1 无修正；r<1 增强垂直于所选轴的 00l 类晶面，r>1 增强平行于该轴的晶面）、反常散射（按波长用 Cromer-Liberman 计算 f′/f″，Z=3–92）以及仪器分辨率文件（U/V/W/X/Y 或 2θ/FWHM 表，固定峰形）；使用非标准原点或非标准轴设置的 CIF 请保留显式对称操作。
   三方 R 空间群同时支持常规六方设置（a=b，α=β=90°，γ=120°）和原始菱方设置（a=b=c，α=β=γ≠90°）。
  超出标准粉末模型（如示例紫水晶的强择优取向）时 Rwp 会偏高，可勾选择优取向、轴填 `0 0 1`、初始 r≈0.5 试试；示例方解石在默认参数下（最多 100 次迭代）Rwp≈31%，约 60 次迭代收敛。
  仪器分辨率文件是纯文本：可写 `U = 0.01`、`V = -0.005`、`W = 0.01`、`X = 0.03`、`Y = 0.02`（也接受 FullProf 风格 `GU/GV/GW/LX/LY` 和可选 `Zero = ...`），或写两/三列 `2θ FWHM [eta]` 表格（逗号、空格或制表符分隔），以 `#`、`//` 或 `;` 开头的行是注释。
- **示例数据**：`examples/public-xrd/` 附带公开的矿物 XRD 实测数据（紫水晶/石英、石墨、方解石，Cu Kα，2θ 10–90°），来自 Zenodo DOI [10.5281/zenodo.20032690](https://doi.org/10.5281/zenodo.20032690)，CC BY 4.0 许可；可直接用 `打开 XRD` 或 `Xplore.exe examples\public-xrd\amethyst_quartz.xy` 试用。
  `examples/cif/` 附带对应的示例 CIF（常压 α-石英、方解石、石墨）及来源说明；精修对话框会自动查找数据同名 CIF（同目录或上级 `cif/` 目录）。
- **零环境依赖**：不需要 Python/pip/任何下载，只需要 Windows 10/11 自带的 .NET Framework 4.x；直接拷贝这个文件夹到新电脑即可运行。
  修改 `src\*.cs` 后，在源码仓库根目录（`build.bat` 所在目录）运行 `build.bat`，即可重新编译出 `Xplore 2.0\Xplore.exe`（使用系统自带 `csc.exe`，约 1 秒）；运行 `test.bat` 会自动定位 `Xplore 2.0\examples\` 下的示例数据（也兼容直接位于根目录的 `examples\`）。
- C# 版 XRD 转换与基线算法已与之前的 Python 版本逐点比对：文件解析/CSV 输出完全一致，ARPLS/AirPLS/AsLS/多项式与 pybaselines 相对偏差约 1e-5，Savitzky–Golay 与 scipy 一致。

## References and attribution

- **Atomic scattering factors / XRD formula**: pymatgen `XRDCalculator`
  ([materialsproject/pymatgen](https://github.com/materialsproject/pymatgen),
  `pymatgen/analysis/diffraction/xrd.py` and `atomic_scattering_params.json`).
- **Space-group generators**: [spglib](https://github.com/spglib/spglib) space-group database
  (`src/spg_database.c`, BSD 3-Clause); 230-space-group closure is computed in `SpaceGroup.cs`.
  See `THIRD_PARTY_NOTICES.md` and `LICENSES/spglib-BSD-3-Clause.txt`.
- **Hermann-Mauguin symbol / number mapping**: [Gemmi](https://github.com/project-gemmi/gemmi)
  (`src/symmetry.cpp`, MPL-2.0).
- **Anomalous dispersion**: [Gemmi](https://github.com/project-gemmi/gemmi) `src/fprime.cpp`
  (Cromer–Liberman method with Kissel–Pratt corrections, MPL-2.0), based on Larch / Cowan–Brennan /
  D. T. Cromer; Cromer & Liberman, *Acta Cryst.* A37 (1981) 267 and Kissel & Pratt, *Acta Cryst.* A46
  (1990) 170.
- **Preferred orientation**: March–Dollase model, Dollase, *J. Appl. Cryst.* 19 (1986) 267.
- **Profile model**: Thompson, Cox & Hastings, *J. Appl. Cryst.* 20 (1987) 79–83 (TCH pseudo-Voigt).
- **Example CIFs**: COD entries 9000777, 9008569 and 9009668 — see
  [`examples/cif/README.md`](Xplore%202.0/examples/cif/README.md).

## License

Original Xplore code is MIT-licensed — see [LICENSE](Xplore%202.0/LICENSE). Derived Gemmi code remains under
MPL-2.0, pymatgen scattering data under MIT, and the spglib space-group data under BSD 3-Clause.
Full notices are in [THIRD_PARTY_NOTICES.md](Xplore%202.0/THIRD_PARTY_NOTICES.md) and `LICENSES/`.
