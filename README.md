> **中文教程 / Chinese tutorial:** [Xplore 中文使用教程](Xplore-中文使用教程.md) — 使用公开 XRD 数据，从打开文件、基线校正和平滑，到导出 CSV / PNG 的完整示例。

# Xplore

A tiny, zero-install Windows desktop app for XRD data: file conversion, baseline correction,
Savitzky-Golay smoothing and curve visualization.
The interface is **Chinese by default** and can be switched between 中文 and English from the **Language** menu.

一个极简的 XRD 数据处理工具：`.brml/.raw/.xrdml → CSV` 转换、基线矫正、Savitzky-Golay 平滑和曲线可视化。
单个 exe，无需安装 Python/pip 或任何运行库，无需联网，Windows 10/11 直接运行。界面默认中文，可在“语言(L)”菜单切换中文 / English。

## Features

- **Read XRD files**: Bruker `.brml` (DataViews-aware, prefers `Final` route, multi-scan), Bruker `.raw`
  (RAW2 / RAW4.00 / RAW1.01, multi-range), PANalytical `.xrdml` (including `counts × beamAttenuationFactors`),
  plus `.csv` / `.xy` two-column data.
- **Batch convert** to two-column CSV (`2theta_deg,intensity`): choose input/output folders, optional
  subfolder recursion, optional `.metadata.json`. Multi-scan files become `name_scan1.csv`, `name_scan2.csv`, …
  When a folder has the same stem in several formats, priority is `.brml > .xrdml > .raw`.
- **Baseline correction** (same parameter set as the earlier Python tool):
  - Methods: `ARPLS` (default), `AirPLS`, `AsLS`, `iModPoly`, `ModPoly`, `Polynomial`, `None`
  - Parameters: Lambda `1e8`, Diff order `3`, Max iter `100`, Tolerance `1e-6`, Poly order `3`
  - Results match the Python `pybaselines` reference to ~1e-5 relative error; corrected intensities stay non-negative.
- **Savitzky-Golay smoothing**: window `11`, order `3`, can be toggled; edge handling matches `scipy.signal.savgol_filter(mode="interp")`.
- **Live preview**: changing any side-panel parameter (method, Lambda, smoothing window/order, etc.)
  automatically re-runs the processing and refreshes the plot; the **Process** button is still available.
- **Curve visualization**: two stacked plots (Original + Baseline, Corrected + Smoothed), mouse-wheel zoom on the
  X axis, drag to pan, double-click to reset, hover for 2θ and intensity readout in the status bar.
- **Export**:
  - `Save CSV` → two-column original data
  - `Save Corrected` → five-column CSV: `2theta_deg,intensity_original,intensity_baseline,intensity_corrected,intensity_smoothed`
  - `Save Plot` → 1400×900 white-background PNG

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
| Zoom / pan / reset plot | Mouse wheel / left-drag / double-click or **XRD > Reset Plot View** |

Workflow: open a file (or batch-convert a folder) → adjust Method/Lambda/smoothing etc. (plot updates
automatically) → **Save Corrected** / **Save Plot**.

## Build from source

No SDK needed: Windows 10/11 includes the .NET Framework 4.x C# compiler (`csc.exe`).
From this folder run:

```bat
build.bat
```

It compiles the C# sources in `src\` into `Xplore.exe` in about a second, with no downloads.
The prebuilt `Xplore.exe` is already included, so rebuilding is optional.

Runtime requirements: Windows 10/11 with the built-in .NET Framework 4.x. No Python, no pip, no extra
installers, no registry writes, no background processes. The interface is Chinese by default; switching to
English is remembered in `%APPDATA%\Xplore\language.txt` (created only after you change the language).

## Project layout

```text
Xplore/
├─ Xplore.exe          prebuilt runnable program (~91 KB)
├─ src/
│  ├─ Program.cs           entry point, main window and menus
│  ├─ Localization.cs      Chinese/English string table and helpers
│  ├─ MainForm.Language.cs runtime language switching
│  ├─ MainForm.Xrd.cs      XRD UI, processing, live preview, saving and dialogs
│  ├─ XrdData.cs           brml / raw / xrdml / csv readers and CSV export
│  ├─ XrdBaseline.cs       ARPLS/AirPLS/AsLS/poly baselines + Savitzky-Golay
│  ├─ CurvePlotPanel.cs    two-panel curve plot with zoom/pan/hover
│  ├─ XrdBatchForm.cs      batch conversion dialog
│  └─ app.manifest         DPI-awareness manifest
├─ build.bat               rebuilds Xplore.exe with system csc.exe
├─ LICENSE                 MIT
└─ README.md
```

## Scope

Xplore focuses on the core XRD workflow: conversion, baseline correction, smoothing and plotting.
The whole project is ~281 KB (the `.exe` is ~91 KB). It writes nothing into the project folder;
only the optional language preference file in `%APPDATA%` is created when you switch language.

## 中文快速说明

- 双击 `Xplore.exe` 打开。
- 界面默认中文；顶部 **语言(L)** 菜单可在 **中文 / English** 之间即时切换，切换结果会自动记住（`%APPDATA%\Xplore\language.txt`），新电脑没有该文件时默认中文。
- `打开 XRD` 打开 `.brml/.raw/.xrdml/.csv/.xy`，或 `批量转换` 选择文件夹批量转 CSV（可勾选包含子文件夹、写出元数据 .metadata.json）。
  右侧选择基线方法（默认 ARPLS）、Lambda、平滑窗口/阶数等参数，**修改参数会自动重新处理并实时刷新图表**（也可点 `处理（基线校正 + 平滑）`）；
  上下图表可滚轮缩放、拖动平移、双击复位，鼠标悬停状态栏显示数值；
  `保存 CSV` 保存两列原始数据，`保存校正` 保存五列处理结果，`保存绘图` 导出 1400×900 PNG。
- **零环境依赖**：不需要 Python/pip/任何下载，只需要 Windows 10/11 自带的 .NET Framework 4.x；直接拷贝这个文件夹到新电脑即可运行。
  修改 `src\*.cs` 后运行 `build.bat` 即可重新编译出 `Xplore.exe`（使用系统自带 `csc.exe`，约 1 秒）。
- C# 版 XRD 转换与基线算法已与之前的 Python 版本逐点比对：文件解析/CSV 输出完全一致，ARPLS/AirPLS/AsLS/多项式与 pybaselines 相对偏差约 1e-5，Savitzky–Golay 与 scipy 一致。

## License

MIT — see [LICENSE](LICENSE).
