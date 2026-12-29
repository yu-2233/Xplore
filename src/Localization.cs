using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text;
using System.Windows.Forms;

namespace Xplore
{
    public static class L
    {
        private static bool _chinese = true;
        private static readonly Dictionary<object, string> TooltipKeys = new Dictionary<object, string>();

        private static readonly Dictionary<string, string> Zh = new Dictionary<string, string>
        {
            // Main menu
            { "&File", "文件(&F)" },
            { "Open &XRD Data...", "打开 XRD 数据(&X)..." },
            { "&Batch Convert XRD Files...", "批量转换 XRD 文件(&B)..." },
            { "&Close XRD Data", "关闭 XRD 数据(&C)" },
            { "E&xit", "退出(&X)" },
            { "&XRD", "XRD(&X)" },
            { "Save &Current CSV...", "保存当前 CSV(&C)..." },
            { "Save &Corrected CSV...", "保存校正结果 CSV(&R)..." },
            { "Save Plot &PNG...", "保存图像 PNG(&P)..." },
            { "&Reset Plot View", "重置绘图视图(&R)" },
            { "&Batch Convert Files to CSV...", "批量转换文件为 CSV(&B)..." },
            { "&Language", "语言(&L)" },
            { "&Help", "帮助(&H)" },
            { "&About Xplore", "关于 Xplore(&A)" },

// New features (1.0)
{ "Save Plot &EMF (vector)...", "保存图像 EMF (矢量)(&E)..." },
{ "Overlay &Reference...", "叠加参考图谱(&R)..." },
{ "Clear O&verlay", "清除叠加(&V)" },
{ "Open Reference XRD Data", "打开参考 XRD 数据" },
{ "No data found.", "未找到数据。" },
{ "Overlay Reference", "叠加参考图谱" },
{ "Reference", "参考图谱" },
{ "Processing...", "正在处理..." },
{ "Batch &Refine Files...", "批量精修文件(&R)..." },
{ "Select folder containing XRD files", "选择包含 XRD 文件的文件夹" },
{ "Select CIF structure", "选择 CIF 晶体结构" },
{ "Save batch refinement summary", "保存批量精修结果" },
{ "Batch Refine", "批量精修" },
{ "Crystallite Size...", "晶粒尺寸分析..." },
{ "Crystallite Size (Scherrer / W-H)", "晶粒尺寸分析 (Scherrer / W-H)" },
{ "Instrumental FWHM (deg):", "仪器展宽 FWHM (度):" },
{ "Shape factor K:", "形状因子 K:" },
{ "Compute", "计算" },
{ "Save...", "保存..." },
{ "XRD data|*.brml;*.raw;*.xrdml;*.csv;*.xy;*.xye;*.ras;*.txt|Bruker brml (*.brml)|*.brml|Bruker RAW (*.raw)|*.raw|PANalytical XRDML (*.xrdml)|*.xrdml|CSV / XY / XYE / RAS / TXT (*.csv;*.xy;*.xye;*.ras;*.txt)|*.csv;*.xy;*.xye;*.ras;*.txt|All files (*.*)|*.*",
  "XRD 数据|*.brml;*.raw;*.xrdml;*.csv;*.xy;*.xye;*.ras;*.txt|Bruker brml (*.brml)|*.brml|Bruker RAW (*.raw)|*.raw|PANalytical XRDML (*.xrdml)|*.xrdml|CSV / XY / XYE / RAS / TXT (*.csv;*.xy;*.xye;*.ras;*.txt)|*.csv;*.xy;*.xye;*.ras;*.txt|所有文件 (*.*)|*.*" },
{ "XRD data|*.brml;*.raw;*.xrdml;*.csv;*.xy;*.xye;*.ras;*.txt|All files (*.*)|*.*",
  "XRD 数据|*.brml;*.raw;*.xrdml;*.csv;*.xy;*.xye;*.ras;*.txt|所有文件 (*.*)|*.*" },

            // Static hints
            { "No XRD data", "没有 XRD 数据" },

            // Toolbar buttons and tooltips
            { "Open XRD", "打开 XRD" },
            { "Batch Convert", "批量转换" },
            { "Save CSV", "保存 CSV" },
            { "Save Corrected", "保存校正" },
            { "Save Plot", "保存绘图" },
            { "Open .brml/.raw/.xrdml/.csv XRD data (Ctrl+Shift+O)", "打开 .brml/.raw/.xrdml/.csv XRD 数据 (Ctrl+Shift+O)" },
            { "Convert a folder of XRD files to CSV", "将文件夹中的 XRD 文件批量转换为 CSV" },
            { "Save current scan as two-column CSV", "将当前扫描保存为两列 CSV" },
            { "Save processed data as five-column CSV", "将处理后数据保存为五列 CSV" },
            { "Export current plot as PNG", "将当前曲线导出为 PNG" },

            // About
            { "About Xplore", "关于 Xplore" },
            { "Xplore 2.1\n\nA tiny XRD data toolkit.\n\n- Open .brml/.raw/.xrdml/.csv/.xy data and batch-convert a folder to CSV\n- Baseline correction (ARPLS, AirPLS, AsLS, iModPoly, ModPoly, Polynomial)\n- Savitzky-Golay smoothing with live preview\n- Rietveld refinement from a CIF structure (cell, zero shift, TCH pseudo-Voigt profile,\n  background, scale, Biso, March-Dollase preferred orientation, anomalous dispersion and\n  instrumental resolution files; Kα1/Kα2 doublet; Rwp/Rp/GoF and Bragg peak table)\n- Interactive curve plot with zoom, pan, hover readout and PNG export\n\nNo Python or extra runtime needed. Built with the .NET Framework\nthat ships with Windows. Original Xplore code is MIT-licensed; third-party\ncomponents retain their respective licenses. See THIRD_PARTY_NOTICES.md\nfor license details.",
              "Xplore 2.1\n\n一个小巧的 XRD 数据处理工具。\n\n- 打开 .brml / .raw / .xrdml / .csv / .xy 数据，批量转换文件夹为 CSV\n- 基线校正（ARPLS、AirPLS、AsLS、iModPoly、ModPoly、Polynomial）\n- Savitzky-Golay 平滑，参数调整实时预览\n- 基于 CIF 的 Rietveld 精修（晶胞、零点漂移、TCH 伪 Voigt 峰形、背景、标度因子、Biso、\n  March-Dollase 择优取向、反常散射与仪器分辨率文件；Cu Kα1/Kα2 双线；Rwp/Rp/GoF 与 Bragg 峰表）\n- 交互式曲线图：缩放、平移、悬停读数，导出 PNG\n\n无需 Python 或额外运行库，仅依赖 Windows 自带的 .NET Framework。\nXplore 原创代码采用 MIT 许可；第三方组件遵循各自许可。许可详情\n请参阅 THIRD_PARTY_NOTICES.md。" },

            // XRD side panel
            { "Data", "数据" },
            { "Method", "基线方法" },
            { "Lambda", "Lambda" },
            { "Diff order", "差分阶数" },
            { "Max iter", "最大迭代" },
            { "Tolerance", "收敛容差" },
            { "Poly order", "多项式阶数" },
            { "Smooth window", "平滑窗口" },
            { "Smooth order", "平滑阶数" },
            { "Savitzky-Golay smoothing", "Savitzky-Golay 平滑" },
            { "Show baseline", "显示基线" },
            { "Show smoothed", "显示平滑曲线" },
            { "Process (Baseline + Smooth)", "处理（基线校正 + 平滑）" },
            { "No XRD data loaded.", "尚未加载 XRD 数据。" },

            // Plot
            { "Open an XRD data file (.brml, .raw, .xrdml, .csv) to view curves", "打开 XRD 数据文件（.brml、.raw、.xrdml、.csv）以查看曲线" },
            { "Original + Baseline", "原始曲线 + 基线" },
            { "Corrected + Smoothed", "校正曲线 + 平滑曲线" },
            { "Original", "原始" },
            { "Baseline", "基线" },
            { "Corrected", "校正" },
            { "Smoothed", "平滑" },
            { "2θ (deg)", "2θ (度)" },
            { "Intensity", "强度" },

            // XRD dialogs, stats and status
            { "Open XRD Data", "打开 XRD 数据" },
            { "Open XRD data failed", "打开 XRD 数据失败" },
            { "XRD processing", "XRD 处理" },
            { "Failed to open XRD data:", "打开 XRD 数据失败：" },
            { "XRD data|*.brml;*.raw;*.xrdml;*.csv;*.xy|Bruker brml (*.brml)|*.brml|Bruker RAW (*.raw)|*.raw|PANalytical XRDML (*.xrdml)|*.xrdml|CSV / XY (*.csv;*.xy)|*.csv;*.xy|All files (*.*)|*.*",
              "XRD 数据|*.brml;*.raw;*.xrdml;*.csv;*.xy|Bruker brml 文件 (*.brml)|*.brml|Bruker RAW 文件 (*.raw)|*.raw|PANalytical XRDML 文件 (*.xrdml)|*.xrdml|CSV / XY 文件 (*.csv;*.xy)|*.csv;*.xy|所有文件 (*.*)|*.*" },
            { "{0} pts  |  {1}  |  {2}", "{0} 个点  |  {1}  |  {2}" },
            { "smooth {0}/{1}", "平滑 {0}/{1}" },
            { "no smoothing", "无平滑" },
            { "Sample: ", "样品：" },
            { "Source: ", "光源：" },
            { "Please choose a baseline method.", "请选择基线方法。" },
            { "{0} must be a valid number.", "{0} 必须是有效数字。" },
            { "{0} must be an integer.", "{0} 必须是整数。" },
            { "{0}   ({1} pts)", "{0}   （{1} 个点）" },
            { "{0}  [{1}/{2}]   ({3} pts)", "{0}  [{1}/{2}]   （{3} 个点）" },
            { "Xplore - XRD Data", "Xplore - XRD 数据" },
            { "{0}  |  {1} pts{2}{3}", "{0}  |  {1} 个点{2}{3}" },
            { " + smooth {0}/{1}", " + 平滑 {0}/{1}" },

            // Saving
            { "Save Corrected CSV", "保存校正 CSV" },
            { "Save Plot PNG", "保存绘图 PNG" },
            { "Please process the data first.", "请先处理数据。" },
            { "Saved:\n{0}", "已保存：\n{0}" },
            { "CSV files (*.csv)|*.csv|All files (*.*)|*.*", "CSV 文件 (*.csv)|*.csv|所有文件 (*.*)|*.*" },
            { "PNG image (*.png)|*.png", "PNG 图像 (*.png)|*.png" },

            // Batch conversion
            { "Batch Convert XRD Files", "批量转换 XRD 文件" },
            { "Close", "关闭" },
            { "Input folder:", "输入文件夹：" },
            { "Output folder:", "输出文件夹：" },
            { "Browse...", "浏览..." },
            { "Include subfolders", "包含子文件夹" },
            { "If output exists:", "如果输出已存在：" },
            { "Skip existing files", "跳过已存在的文件" },
            { "Overwrite existing files", "覆盖已存在的文件" },
            { "Write metadata (.metadata.json)", "写出元数据 (.metadata.json)" },
            { "Convert", "开始转换" },
            { "Open Output Folder", "打开输出文件夹" },
            { "Supported inputs: .brml, .raw (RAW2 / RAW4.00 / RAW1.01), .xrdml. Output: two-column CSV.",
              "支持输入：.brml、.raw（RAW2 / RAW4.00 / RAW1.01）、.xrdml。输出：两列 CSV。" },
            { "Please choose an existing input folder.", "请选择存在的输入文件夹。" },
            { "Please choose an output folder.", "请选择输出文件夹。" },
            { "Converting: {0} -> {1}", "正在转换：{0} -> {1}" },
            { "Conversion done: {0} CSV file(s) written to {1}", "转换完成：已写出 {0} 个 CSV 文件到 {1}" },
            { "{0} file(s) failed.", "{0} 个文件失败。" },
            { "The output folder does not exist yet.", "输出文件夹尚不存在。" },
            { "Select folder containing .brml / .raw / .xrdml files", "选择包含 .brml / .raw / .xrdml 文件的文件夹" },
            { "Select output folder for CSV files", "选择 CSV 输出文件夹" },
            { "No .brml/.raw/.xrdml files found in: {0}", "在以下文件夹中未找到 .brml/.raw/.xrdml 文件：{0}" },
            { "{0} -> {1}: {2} points", "{0} -> {1}：{2} 个点" },
            { "[error] {0}: {1}", "[错误] {0}：{1}" },
            { "[error]", "[错误]" },
            { "Input folder does not exist: ", "输入文件夹不存在：" },

            // Baseline algorithm messages
            { "Difference order must be 1, 2 or 3.", "差分阶数必须为 1、2 或 3。" },
            { "Lambda must be a positive number.", "Lambda 必须为正数。" },
            { "Too few data points ({0}) for difference order {1}.", "数据点数（{0}）太少，无法使用差分阶数 {1}。" },
            { "At least three data points are required.", "至少需要 3 个数据点。" },
            { "Unknown baseline method: {0}", "未知的基线方法：{0}" },
            { "Smooth window must be an odd integer >= 5.", "平滑窗口必须为不小于 5 的奇数。" },
            { "Smooth polynomial order must be >= 1 and smaller than the window.", "平滑多项式阶数必须 >= 1 且小于窗口大小。" },
            { "Max iterations must be >= 1.", "最大迭代次数必须 >= 1。" },
            { "Tolerance must be > 0.", "容差必须大于 0。" },
            { "Polynomial order must be >= 0.", "多项式阶数必须 >= 0。" },
            { "Polynomial fit is singular.", "多项式拟合奇异（数据不足或阶数过高）。" },
            { "Not enough points for a polynomial of order {0}. Try a lower polynomial order.", "用于 {0} 阶多项式拟合的数据点不足，请尝试更低的阶数。" },

            // Rietveld refinement
            { "&Refine (Rietveld)...", "精修 (Rietveld)(&R)..." },
            { "Refine", "精修" },
            { "Rietveld refinement using a CIF structure (Ctrl+Shift+R)", "使用 CIF 晶体结构进行 Rietveld 精修 (Ctrl+Shift+R)" },
            { "Please open XRD data first.", "请先打开 XRD 数据。" },
            { "XRD Refinement (Rietveld)", "XRD 精修 (Rietveld)" },
            { "XRD Refinement", "XRD 精修" },
            { "CIF file", "CIF 文件" },
            { "Select CIF file", "选择 CIF 文件" },
            { "CIF files (*.cif)|*.cif|All files (*.*)|*.*", "CIF 文件 (*.cif)|*.cif|所有文件 (*.*)|*.*" },
            { "No CIF loaded.", "尚未加载 CIF。" },
            { "Failed to load CIF:", "加载 CIF 失败：" },
            { "Space group: ", "空间群：" },
            { "Cell: ", "晶胞：" },
            { "Atoms: ", "原子数：" },
            { "sites", "独立位点" },
            { "Symmetry ops: ", "对称操作数：" },
            { "Warning: ", "警告：" },
            { "Observed data", "观测数据" },
            { "Raw", "原始数据" },
            { "Baseline-corrected", "基线校正后" },
            { "Wavelength (Å)", "波长 (Å)" },
            { "Cu Kα1 + Kα2 doublet", "Cu Kα1 + Kα2 双线" },
            { "Kα2 wavelength (Å)", "Kα2 波长 (Å)" },
            { "Kα2 ratio I2/I1", "Kα2 强度比 I2/I1" },
            { "2θ min (deg)", "2θ 最小 (度)" },
            { "2θ max (deg)", "2θ 最大 (度)" },
            { "Background order", "背景多项式阶数" },
            { "Crystal system", "晶系" },
            { "Auto", "自动" },
            { "Triclinic", "三斜" },
            { "Monoclinic", "单斜" },
            { "Orthorhombic", "正交" },
            { "Tetragonal", "四方" },
            { "Trigonal / Hexagonal", "三方 / 六方" },
            { "Cubic", "立方" },
            { "Refine lattice parameters", "精修晶胞参数" },
            { "Refine zero shift", "精修零点漂移" },
            { "Refine profile parameters", "精修峰形参数" },
            { "Refine background", "精修背景" },
            { "Refine scale factor", "精修标度因子" },
            { "Refine Biso per site", "按位点精修 Biso" },
            { "Refine atomic coordinates", "精修原子坐标" },
            { "Refine occupancy", "精修占位分数" },
            { "Refine anisotropic Uij", "精修各向异性温度因子" },
            { "Anisotropic sites: ", "各向异性位点数：" },
            { "Occupancy {0}", "{0} 的占位分数" },
            { "U11 {0}", "{0} 的 U11" },
            { "U22 {0}", "{0} 的 U22" },
            { "U33 {0}", "{0} 的 U33" },
            { "U12 {0}", "{0} 的 U12" },
            { "U13 {0}", "{0} 的 U13" },
            { "U23 {0}", "{0} 的 U23" },
            { "x({0})", "x({0})" },
            { "y({0})", "y({0})" },
            { "z({0})", "z({0})" },
            { "Use anomalous dispersion (f', f'')", "使用反常散射 (f', f'')" },
            { "Energy must be finite and greater than 0.", "能量必须为有限值且大于 0。" },
            { "Energy cannot be represented as a positive finite keV value.", "能量无法表示为正的有限 keV 值。" },
            { "Anomalous scattering factors are not finite at {0} eV.", "在 {0} eV 时反常散射因子不是有限值。" },
            { "Use instrumental resolution file", "使用仪器分辨率文件" },
            { "Resolution file", "分辨率文件" },
            { "Select instrumental resolution file", "选择仪器分辨率文件" },
            { "Resolution files (*.irf;*.txt;*.csv;*.res;*.dat)|*.irf;*.txt;*.csv;*.res;*.dat|All files (*.*)|*.*",
              "分辨率文件 (*.irf;*.txt;*.csv;*.res;*.dat)|*.irf;*.txt;*.csv;*.res;*.dat|所有文件 (*.*)|*.*" },
            { "Preferred orientation (March-Dollase)", "择优取向 (March-Dollase)" },
            { "PO axis (h k l)", "择优取向轴 (h k l)" },
            { "Initial PO r", "初始择优取向 r" },
            { "Refine PO parameter", "精修择优取向参数" },
            { "March-Dollase r", "March-Dollase r" },
            { "Failed to load resolution file:", "加载分辨率文件失败：" },
            { "Initial zero (deg)", "初始零点 (度)" },
            { "Initial U", "初始 U" },
            { "Initial V", "初始 V" },
            { "Initial W", "初始 W" },
            { "Initial X", "初始 X" },
            { "Initial Y", "初始 Y" },
            { "Weighting", "权重方式" },
            { "Poisson weights", "泊松权重" },
            { "Equal weights", "等权重" },
            { "Max iterations", "最大迭代次数" },
            { "Plot", "精修图" },
            { "Peaks", "峰表" },
            { "Report", "报告" },
            { "Save PNG", "保存 PNG" },
            { "Export", "导出" },
            { "Export Report", "导出报告" },
            { "Export Peaks CSV", "导出峰表 CSV" },
            { "Export Pattern CSV", "导出拟合曲线 CSV" },
            { "Text files (*.txt)|*.txt|All files (*.*)|*.*", "文本文件 (*.txt)|*.txt|所有文件 (*.*)|*.*" },
            { "d (Å)", "d (Å)" },
            { "Mult.", "多重度" },
            { "I (%)", "I (%)" },
            { "FWHM (deg)", "半高宽 (度)" },
            { "Observed", "观测" },
            { "Calculated", "计算" },
            { "Background", "背景" },
            { "Difference", "差值" },
            { "Observed + Calculated + Background", "观测 + 计算 + 背景" },
            { "Load a CIF and run refinement to view the fitted pattern", "加载 CIF 并运行精修以查看拟合曲线" },
            { "Refining...", "正在精修..." },
            { "Observed data is not available.", "观测数据不可用。" },
            { "Refinement failed:", "精修失败：" },
            { "{0}   Rwp = {1:0.00}%   GoF = {2:0.00}", "{0}   Rwp = {1:0.00}%   GoF = {2:0.00}" },
            { "Rwp = {0:0.00}%   Rp = {1:0.00}%   Rexp = {2:0.00}%   Chi2 = {3:0.000}   GoF = {4:0.00}",
              "Rwp = {0:0.00}%   Rp = {1:0.00}%   Rexp = {2:0.00}%   χ² = {3:0.000}   GoF = {4:0.00}" },
            { "Wavelength must be a positive number.", "波长必须为正数。" },
            { "Kα2 wavelength must be larger than Kα1 wavelength.", "Kα2 波长必须大于 Kα1 波长。" },
            { "Kα2 ratio must be positive.", "Kα2 强度比必须为正数。" },
            { "2θ range max must be larger than range min.", "2θ 范围上限必须大于下限。" },
            { "Background polynomial order must be 0-12.", "背景多项式阶数必须为 0-12。" },
            { "Max iterations must be >= 0.", "最大迭代次数必须 >= 0。" },
            { "Preferred orientation axis must not be zero.", "择优取向轴不能为零向量。" },
            { "Initial March-Dollase r must be positive.", "初始 March-Dollase r 必须为正数。" },
            { "PO axis must be three integers (h k l).", "择优取向轴必须为三个整数 (h k l)。" },
            { "Select an instrumental resolution file.", "请选择仪器分辨率文件。" },
            { "Instrumental resolution file does not exist.", "仪器分辨率文件不存在。" },
            { "Instrumental resolution file contains no usable profile parameters or 2theta/FWHM table.", "仪器分辨率文件中没有可用的峰形参数或 2θ/FWHM 表。" },
            { "At least 10 observed points are required in the selected 2θ range.", "所选 2θ 范围内至少需要 10 个观测点。" },
            { "Observed data arrays are invalid.", "观测数据数组无效。" },
            { "No diffraction peaks fall within the selected 2θ range. Check the CIF, unit cell and wavelength.", "所选 2θ 范围内没有衍射峰，请检查 CIF、晶胞参数和波长。" },
            { "Unit cell volume is non-positive.", "晶胞体积非正。" },
            { "Refinement finished.", "精修完成。" },
            { "Reached maximum iterations before full convergence.", "达到最大迭代次数，尚未完全收敛。" },
            { "Zero shift", "零点漂移" },
            { "Scale", "标度因子" },
            { "Background c{0}", "背景 c{0}" },
            { "Biso {0}", "{0} 的 Biso" },
            { "Space group number must be 1-230 (got {0}).", "空间群编号必须为 1-230（当前 {0}）。" },
            { "Invalid symmetry operation: {0}", "无效的对称操作：{0}" },
            { "Symmetry generators for space group {0} did not close.", "空间群 {0} 的对称生成元未闭合。" },
            { "Unknown element symbol: {0}", "未知的元素符号：{0}" },
            { "CIF file does not exist.", "CIF 文件不存在。" },
            { "CIF is missing unit cell lengths.", "CIF 缺少晶胞边长。" },
            { "CIF unit cell parameters are invalid.", "CIF 晶胞参数无效。" },
            { "CIF has no atom sites.", "CIF 中没有原子位点。" },
            { "CIF has no atoms after symmetry expansion.", "CIF 经对称展开后没有原子。" },
            { "Invalid CIF number for {0}: {1}", "{0} 的 CIF 数值无效：{1}" },
            { "No symmetry operations or space group number in CIF; using P1.", "CIF 中未找到对称操作或空间群编号，按 P1 处理。" },
            { "Iter {0}: no further improvement (Rwp {1:0.000}%)", "迭代 {0}：无法进一步改善（Rwp {1:0.000}%）" },
            { "Iter {0}: Rwp {1:0.000}%  lambda={2:0.###E+0}", "迭代 {0}：Rwp {1:0.000}%  lambda={2:0.###E+0}" },

            // Parser messages (most common)
            { "Unsupported file type: {0}", "不支持的文件类型：{0}" },
            { "no data points found", "未找到数据点" },
            { "no RawData XML found in brml archive", "brml 压缩包中未找到 RawData XML" },
            { "not a valid brml archive ({0})", "不是有效的 brml 压缩包（{0}）" },
            { "invalid XML in {0}: {1}", "{0} 中的 XML 无效：{1}" },
            { "empty XML in {0}", "{0} 中的 XML 为空" },
            { "Datum row {0} has too few columns", "Datum 第 {0} 行列数不足" },
            { "invalid number", "无效数字" },
            { "expected columns 2theta_deg,intensity", "期望的列为 2theta_deg,intensity" },
            { "at least three valid data points are required", "至少需要 3 个有效数据点" },
            { "empty file", "文件为空" },
            { "invalid xrdml XML ({0})", "xrdml XML 无效（{0}）" },
            { "empty xrdml XML", "xrdml XML 为空" },
            { "no xrdMeasurement element found", "未找到 xrdMeasurement 元素" },
            { "no scan element found", "未找到 scan 元素" },
            { "scan {0} has no dataPoints", "第 {0} 个扫描缺少 dataPoints" },
            { "scan {0} has neither intensities nor counts", "第 {0} 个扫描既没有 intensities 也没有 counts" },
            { "scan {0} contains no data points", "第 {0} 个扫描没有数据点" },
            { "scan {0} has no usable 2Theta positions", "第 {0} 个扫描没有可用的 2Theta 位置" },

            // New in 1.2.0
            { "Save &Project...", "保存工程(&P)..." },
            { "Open P&roject...", "打开工程(&R)..." },
            { "Recent &Files", "最近文件(&F)" },
            { "Crystallinity Analysis", "结晶度分析" },
            { "Kα2 Stripping", "Kα2 剥离" },
            { "d-spacing Calculator", "d 间距 / 2θ 计算器" },
            { "Cancel", "取消" },
            { "Crystallinity analysis", "结晶度分析" },
            { "d-spacing / 2θ calculator", "d 间距 / 2θ 计算器" },
            { "No finite d exists at 0°.", "0° 时不存在有限 d 值。" },
            { "Kα2 stripping", "Kα2 剥离" },
            { "Kα2 stripping applied.", "已完成 Kα2 剥离。" },
            { "Open and process XRD data first.", "请先打开并处理 XRD 数据。" },
            { "Open XRD data first.", "请先打开 XRD 数据。" },
            { "Project saved.", "工程已保存。" },
            { "Save project", "保存工程" },
            { "Save project failed", "保存工程失败" },
            { "Load project failed", "打开工程失败" },
            { "Crystallinity index", "结晶度指数" },
            { "Open project", "打开工程" },
            { "OK", "确定" },
            { "Please confirm the Kα1 wavelength, Kα2 wavelength and Kα2/Kα1 ratio.", "请确认 Kα1 波长、Kα2 波长和 Kα2/Kα1 强度比。" },
            { "Kα2 stripping has already been applied to this scan.", "当前扫描已完成 Kα2 剥离。" },
            { "The current scan changed before Kα2 stripping.", "Kα2 剥离前当前扫描已发生变化。" },
            { "Whittaker system is rank deficient: fewer positive weights than difference order plus one.", "Whittaker 系统秩亏：正权重数量少于差分阶数加一。" },
            { "Whittaker system has a non-positive or non-finite diagonal. Check Lambda and weights.", "Whittaker 系统对角元非正或非有限，请检查 Lambda 和权重。" },
            { "Whittaker Cholesky decomposition encountered a non-finite pivot. Check Lambda and weights.", "Whittaker Cholesky 分解遇到非有限主元，请检查 Lambda 和权重。" },
            { "CIF unit cell angles do not form a valid metric tensor.", "CIF 晶胞角度无法构成有效度量张量。" },
            { "CIF unit cell volume must be finite and positive.", "CIF 晶胞体积必须为有限正数。" },
            { "CIF anisotropic ADP loop at line {0} is incomplete: all six U components are required.", "CIF 各向异性 ADP 循环（第 {0} 行）不完整：需要全部六个 U 分量。" },
            { "Invalid or missing CIF anisotropic ADP component for atom {0}: {1}", "原子 {0} 的 CIF 各向异性 ADP 分量无效或缺失：{1}" },
            { "duplicate X value at point {0}", "第 {0} 个点的 X 值重复" },
            { "file does not exist", "文件不存在" },
            { "file exceeds the {0}-byte input limit", "文件超过 {0} 字节输入上限" },
            { "Observed intensity at index {0} exceeds the supported magnitude.", "第 {0} 个观测强度超过支持范围。" },
            { "The instrumental profile width is not finite.", "仪器峰形宽度不是有限值。" },

            // Remaining UI, dialog and validation messages
            { "The processing result is not valid for the current scan.", "处理结果对当前扫描无效。" },
            { "Please process the current scan first.", "请先处理当前扫描。" },
            { "The current scan changed while saving.", "保存时当前扫描已发生变化。" },
            { "The current scan or processing result changed while saving.", "保存时当前扫描或处理结果已发生变化。" },
            { "Save Plot EMF (vector)", "保存绘图 EMF (矢量)" },
            { "Enhanced Metafile (*.emf)|*.emf", "增强型图元文件 (*.emf)|*.emf" },
            { "CIF (*.cif)|*.cif|All files (*.*)|*.*", "CIF 文件 (*.cif)|*.cif|所有文件 (*.*)|*.*" },
            { "CSV (*.csv)|*.csv", "CSV 文件 (*.csv)|*.csv" },
            { "Batch refinement cancelled.", "批量精修已取消。" },
            { "Project data file does not exist.", "工程数据文件不存在。" },
            { "Kα2 ratio must be between 0 and 1.", "Kα2 强度比必须在 0 到 1 之间。" },
            { "Cannot convert symmetry operations to rhombohedral axes.", "无法将对称操作转换为菱方轴设置。" },

            { "Baseline options must not be null.", "基线选项不能为空。" },
            { "Input intensities must not be null.", "输入强度数据不能为空。" },
            { "Intensity at index {0} must be finite and within the supported range.", "第 {0} 个强度值必须为有限值且在支持范围内。" },
            { "Max iterations must be between 1 and {0}.", "最大迭代次数必须在 1 到 {0} 之间。" },
            { "Tolerance must be finite, > 0 and <= 1.", "收敛容差必须为有限值，且大于 0、不超过 1。" },
            { "Lambda must be finite, > 0 and <= {0}.", "Lambda 必须为有限值，且大于 0、不超过 {0}。" },
            { "Polynomial order must be between 0 and {0}.", "多项式阶数必须在 0 到 {0} 之间。" },
            { "Smooth window must be an odd integer between 5 and {0}.", "平滑窗口必须为 5 到 {0} 之间的奇数。" },
            { "Least-squares system has invalid dimensions.", "最小二乘系统的维数无效。" },
            { "Least-squares right-hand side has the wrong length.", "最小二乘右端向量长度不正确。" },
            { "Q-transform right-hand side has the wrong length.", "Q 变换右端向量长度不正确。" },
            { "Transposed least-squares right-hand side has the wrong length.", "转置最小二乘右端向量长度不正确。" },

            { "Conversion cancelled.", "转换已取消。" },
            { "Close requested; waiting for the current conversion to finish...", "已请求关闭，正在等待当前转换完成…" },

            { "Non-finite coordinate generated for atom {0}.", "原子 {0} 生成了非有限坐标。" },
            { "CIF loop at line {0} has no data tags.", "第 {0} 行的 CIF 循环没有数据标签。" },
            { "CIF loop at line {0} has no values.", "第 {0} 行的 CIF 循环没有数值。" },
            { "CIF tag {0} at line {1} has no value.", "第 {1} 行的 CIF 标签 {0} 没有数值。" },
            { "Invalid CIF occupancy for atom {0}: {1}", "原子 {0} 的 CIF 占位分数无效：{1}" },
            { "CIF occupancy for atom {0} must be between 0 and 1 (got {1}).", "原子 {0} 的 CIF 占位分数必须在 0 到 1 之间（当前为 {1}）。" },
            { "Unterminated quoted CIF token at line {0}.", "第 {0} 行的 CIF 引号字符串未闭合。" },
            { "Unterminated semicolon text field at line {0}.", "第 {0} 行的 CIF 分号文本字段未闭合。" },

            { "X value at index {0} is not finite.", "第 {0} 个 X 值不是有限值。" },
            { "Intensity at index {0} is not finite.", "第 {0} 个强度值不是有限值。" },
            { "Intensity at index {0} is negative.", "第 {0} 个强度值为负。" },
            { "X values must be strictly increasing; check index {0}.", "X 值必须严格递增，请检查第 {0} 个点。" },
            { "X interval ending at index {0} is outside the supported range.", "以第 {0} 个点为终点的 X 区间超出支持范围。" },
            { "Instrumental FWHM must be finite and >= 0.", "仪器展宽 FWHM 必须为有限值且不小于 0。" },
            { "Shape factor must be finite and > 0.", "形状因子必须为有限值且大于 0。" },
            { "Wavelength must be finite.", "波长必须为有限值。" },

            { "non-finite number", "非有限数值" },
            { "truncated binary data", "二进制数据被截断" },
            { "{0} line {1}: expected at least {2} columns, found {3}", "{0} 第 {1} 行：至少需要 {2} 列，实际为 {3} 列" },
            { "{0} line {1}: expected at least 2 columns, found {2}", "{0} 第 {1} 行：至少需要 2 列，实际为 {2} 列" },
            { "[skip] {0}: target already exists (overwrite disabled): {1}", "[跳过] {0}：目标文件已存在（未启用覆盖）：{1}" },

            { "Enter finite numeric wavelength and 2θ values.", "请输入有限的数值波长和 2θ 值。" },
            { "Wavelength must be finite and greater than 0.", "波长必须为有限值且大于 0。" },
            { "2θ must be finite and within [0, 180] degrees.", "2θ 必须为有限值且在 [0, 180] 度范围内。" },
            { "d could not be calculated from these values.", "无法根据这些数值计算出 d。" },
            { "d calculated.", "已计算 d。" },
            { "Enter finite numeric wavelength and d values.", "请输入有限的数值波长和 d 值。" },
            { "Wavelength and d must be finite and greater than 0.", "波长和 d 必须为有限值且大于 0。" },
            { "d is too small for this wavelength; 2θ must not exceed 180°.", "d 对于该波长过小，2θ 不能超过 180°。" },
            { "2θ calculated.", "已计算 2θ。" },

            { "X values must not be null.", "X 值不能为空。" },
            { "Y values must not be null.", "Y 值不能为空。" },
            { "X and Y arrays must have the same length.", "X 和 Y 数组长度必须相同。" },
            { "Wavelengths and ratio must be finite and positive, and lambda2 must be greater than lambda1.", "波长和强度比必须为有限正数，且 lambda2 必须大于 lambda1。" },
            { "The wavelength ratio must be finite and greater than 1.", "波长比必须为有限值且大于 1。" },
            { "X and Y values at index {0} must be finite.", "第 {0} 个 X 和 Y 值必须为有限值。" },
            { "X value at index {0} must be within [0, 180] degrees.", "第 {0} 个 X 值必须在 [0, 180] 度范围内。" },
            { "K-alpha2 interpolation produced a non-finite intensity.", "K-alpha2 插值产生了非有限强度值。" },
            { "K-alpha2 correction overflowed the supported range.", "K-alpha2 修正结果超出支持范围。" },

            { "Project file does not exist.", "工程文件不存在。" },

            { "Reflection candidate limit must be positive.", "反射候选上限必须为正数。" },
            { "Reflection enumeration exceeds the configured resource limit.", "反射枚举超出配置的资源上限。" },
            { "Anisotropic displacement parameters produced a non-physical reflection.", "各向异性位移参数产生了非物理的反射。" },
            { "Anisotropic displacement parameters must be positive definite.", "各向异性位移参数必须为正定。" },
            { "Refinement state is null.", "精修状态为空。" },
            { "Unit cell parameters are outside their physical ranges.", "晶胞参数超出其物理范围。" },
            { "Profile, scale, zero shift, or orientation parameters are outside their physical ranges.", "峰形、标度因子、零点漂移或择优取向参数超出其物理范围。" },
            { "Background coefficients are missing.", "缺少背景系数。" },
            { "Atomic-site state arrays are inconsistent.", "原子位点状态数组不一致。" },
            { "Atomic occupancy or Biso is outside its physical range.", "原子占位分数或 Biso 超出其物理范围。" },
            { "Refinement state contains a non-finite value for {0}.", "精修状态中 {0} 为非有限值。" },
            { "The number of observed points must be greater than the number of background coefficients.", "观测点数必须大于背景系数个数。" },
            { "Wavelength2 must be non-negative.", "Wavelength2 必须为非负数。" },
            { "A Kα2 wavelength must be longer than Kα1 and have a positive ratio.", "Kα2 波长必须大于 Kα1 波长且强度比为正。" },
            { "Kα2 ratio requires a valid second wavelength.", "指定 Kα2 强度比时必须提供有效的第二波长。" },
            { "The 2θ range must satisfy 0 <= min < max <= 180 degrees.", "2θ 范围必须满足 0 <= 最小值 < 最大值 <= 180 度。" },
            { "Max iterations must be between 0 and 10000.", "最大迭代次数必须在 0 到 10000 之间。" },
            { "Crystal system mode must be 0-6.", "晶系模式必须为 0-6。" },
            { "Zero shift must be between -5 and 5 degrees.", "零点漂移必须在 -5 到 5 度之间。" },
            { "Profile parameters are outside their physical ranges.", "峰形参数超出其物理范围。" },
            { "Convergence tolerance must be between 0 and 1.", "收敛容差必须在 0 到 1 之间。" },
            { "Initial March-Dollase r must be between 0.05 and 5.", "初始 March-Dollase r 必须在 0.05 到 5 之间。" },
            { "{0} must be finite.", "{0} 必须为有限值。" },
            { "Observed 2θ value at index {0} is not finite.", "第 {0} 个观测 2θ 值不是有限值。" },
            { "Observed intensity at index {0} is not finite.", "第 {0} 个观测强度值不是有限值。" },
            { "Unit-cell parameter {0} must be finite.", "晶胞参数 {0} 必须为有限值。" },
            { "CIF unit cell volume is non-positive.", "CIF 晶胞体积非正。" },
            { "Atomic site {0} contains a non-finite value.", "原子位点 {0} 包含非有限值。" },
            { "Atomic site {0} has an invalid occupancy or Biso.", "原子位点 {0} 的占位分数或 Biso 无效。" },
            { "{0}({1})", "{0}({1})" },
            { "Refinement cancelled.", "精修已取消。" },
            { "Text files (*.txt)|*.txt", "文本文件 (*.txt)|*.txt" },

            { "Invalid instrumental profile FWHM on line {0}.", "第 {0} 行的仪器峰形 FWHM 无效。" },
            { "Incomplete Caglioti configuration; missing: {0}.", "Caglioti 配置不完整，缺少：{0}。" },
            { "Instrumental resolution file contains no usable profile parameters, 2theta/FWHM table, or zero shift.", "仪器分辨率文件中没有可用的峰形参数、2theta/FWHM 表或零点漂移。" },
            { "Invalid or missing value for instrumental keyword '{0}'.", "仪器参数关键字 '{0}' 的数值无效或缺失。" },

            { "Settings are missing.", "设置缺失。" },
            { "Invalid baseline method: {0}", "无效的基线方法：{0}" },
            { "Lambda must be a finite number between 1e-12 and 1e100.", "Lambda 必须是 1e-12 到 1e100 之间的有限数值。" },
            { "Max iterations must be between 1 and 1000000.", "最大迭代次数必须在 1 到 1000000 之间。" },
            { "Tolerance must be a finite number between 1e-15 and 1.", "收敛容差必须是 1e-15 到 1 之间的有限数值。" },
            { "Polynomial order must be between 0 and 100.", "多项式阶数必须在 0 到 100 之间。" },
            { "Smooth window must be an odd integer between 5 and 10001.", "平滑窗口必须为 5 到 10001 之间的奇数。" },
            { "Smooth polynomial order must be between 1 and 100 and smaller than the window.", "平滑多项式阶数必须在 1 到 100 之间且小于窗口大小。" },
            { "Maximum recent-file count must be between 1 and 1000.", "最近文件最大数量必须在 1 到 1000 之间。" },
            { "Recent-file list is invalid or too large.", "最近文件列表无效或过大。" },
            { "Recent-file list contains an empty path.", "最近文件列表中包含空路径。" },
            { "Language must be zh or en.", "语言必须为 zh 或 en。" },

            { "{0} line {1}: too many non-numeric header lines before data", "{0} 第 {1} 行：数据前的非数值表头行过多" },
            { "An R space group requires a hexagonal or rhombohedral unit cell; the supplied cell matches neither setting.", "R 空间群要求六方或菱方晶胞，所给晶胞两种设置均不匹配。" },
            { "CIF loop at line {0} is incomplete: {1} values do not fill rows of {2} columns.", "第 {0} 行的 CIF 循环不完整：{1} 个数值无法填满每行 {2} 列。" },
            { "Failed to parse every explicit CIF symmetry operation ({0} of {1} parsed).", "未能解析全部显式 CIF 对称操作（已解析 {0}/{1}）。" },
            { "Least-squares design matrix is rank deficient. Try a lower polynomial order.", "最小二乘设计矩阵秩亏，请尝试更低的多项式阶数。" },
            { "Not enough data points ({0}) for polynomial order {1}.", "数据点数（{0}）不足以拟合 {1} 阶多项式。" },
            { "Reflection enumeration exceeded the limit of {0} candidates. Increase MaxReflectionCandidates only if sufficient memory and time are available.", "反射枚举超过了 {0} 个候选的上限。仅在内存和时间充足时才可增大 MaxReflectionCandidates。" },
            { "Reflection enumeration needs approximately {0} candidates, exceeding the limit of {1}. Increase MaxReflectionCandidates only if sufficient memory and time are available.", "反射枚举需要约 {0} 个候选，超过上限 {1}。仅在内存和时间充足时才可增大 MaxReflectionCandidates。" },
            { "Reflection enumeration projected work exceeds the safe limit derived from MaxReflectionCandidates ({0}).", "反射枚举的预估工作量超过由 MaxReflectionCandidates 推导的安全上限（{0}）。" },
            { "Scale and occupancy are not separately identifiable. Occupancy for reference site {0} is fixed at {1:0.######}; all other occupancies and the scale are refined.", "标度因子与占位分数无法分别确定。参考位点 {0} 的占位分数固定为 {1:0.######}，其余占位分数与标度因子参与精修。" },
            { "Scale/occupancy degeneracy removed by fixing reference site {0} occupancy at {1:0.######}.", "通过将参考位点 {0} 的占位分数固定为 {1:0.######} 消除了标度因子/占位分数的简并。" },
            { "Smooth polynomial order must be between 1 and {0}, and smaller than the window.", "平滑多项式阶数必须在 1 到 {0} 之间且小于窗口大小。" },
            { "The refinement is underdetermined: {0} observed points for {1} free parameters. Reduce the parameter count or use more data points.", "精修欠定：{0} 个观测点对应 {1} 个自由参数，请减少参数数量或使用更多数据点。" },

            // Section headers
            { "Data & baseline", "数据与基线" },
            { "Smoothing & display", "平滑与显示" },
            { "Result", "结果" },
            { "Structure", "结构" },
            { "Measurement", "测量条件" },
            { "Refinement", "精修参数" },
            { "Advanced options", "高级选项" },
            { "Profile parameters", "峰形参数" },

            // CIF symmetry / validation
            { "Symmetry operations did not close to a finite group.", "对称操作未闭合为有限群。" },
            { "CIF is missing unit cell angles.", "CIF 缺少晶胞角度。" },
            { "CIF symmetry operations generate {0} operations but space group {1} requires {2} in the standard setting. Check the space group number and the explicit symmetry operations.", "CIF 对称操作生成 {0} 个操作，但空间群 {1} 的标准设置需要 {2} 个操作。请检查空间群编号与显式对称操作。" },
            { "CIF specifies space group {0} with non-standard H-M symbol '{1}' but gives no explicit symmetry operations. Add the CIF symmetry operations or use the standard-setting symbol.", "CIF 指定空间群 {0} 时使用了非标准 H-M 符号 '{1}'，但未提供显式对称操作。请补充 CIF 对称操作或改用标准设置符号。" },
            { "Invalid or missing CIF fractional coordinates for atom {0}.", "原子 {0} 的 CIF 分数坐标无效或缺失。" },
            { "CIF atom {0} has no recognizable element symbol.", "CIF 原子 {0} 没有可识别的元素符号。" },

            // Settings validation and persistence
            { "Settings file is too large.", "设置文件过大。" },
            { "Settings JSON must contain an object at the root.", "设置 JSON 的根节点必须是对象。" },
            { "Settings must be a JSON object.", "设置必须是 JSON 对象。" },
            { "Setting 'recentFile' must be a string.", "设置项 'recentFile' 必须是字符串。" },
            { "Setting 'recentFiles' must be an array.", "设置项 'recentFiles' 必须是数组。" },
            { "Every 'recentFiles' entry must be a string.", "设置项 'recentFiles' 的每一项都必须是字符串。" },
            { "Setting '{0}' must be a string.", "设置项 '{0}' 必须是字符串。" },
            { "Setting '{0}' must be a finite number.", "设置项 '{0}' 必须是有限数值。" },
            { "Setting '{0}' must be a 32-bit integer.", "设置项 '{0}' 必须是 32 位整数。" },
            { "Setting '{0}' must be true or false.", "设置项 '{0}' 必须是 true 或 false。" },

            // Project files and JSON parser
            { "Project path is required.", "必须提供项目文件路径。" },
            { "Data file path is required.", "必须提供数据文件路径。" },
            { "Project file name must end with .xplore.json.", "项目文件名必须以 .xplore.json 结尾。" },
            { "Project path must not overwrite the source XRD data file.", "项目路径不能覆盖源 XRD 数据文件。" },
            { "Project JSON must contain an object at the root.", "项目 JSON 的根节点必须是对象。" },
            { "Project JSON is missing a valid dataFile string.", "项目 JSON 缺少有效的 dataFile 字符串。" },
            { "Project setting 'settings' must be a JSON object.", "项目设置项 'settings' 必须是 JSON 对象。" },
            { "Invalid project settings: ", "无效的项目设置：" },
            { "Project file is too large.", "项目文件过大。" },
            { "JSON text is null.", "JSON 文本为空。" },
            { "Unexpected trailing content.", "末尾存在多余内容。" },
            { "JSON cannot represent a non-finite number.", "JSON 无法表示非有限数值。" },
            { "Invalid JSON at line {0}, column {1}: {2}", "第 {0} 行第 {1} 列的 JSON 无效：{2}" },
            { "JSON nesting is too deep.", "JSON 嵌套层级过深。" },
            { "Expected a value.", "应为一个值。" },
            { "Expected '{0}'.", "应为 '{0}'。" },
            { "Expected an object property name.", "应为对象属性名。" },
            { "Expected ':' after property name.", "属性名后应为 ':'。" },
            { "Unterminated object.", "对象未闭合。" },
            { "Expected ',' or '}' in object.", "对象中应为 ',' 或 '}'。" },
            { "Unterminated array.", "数组未闭合。" },
            { "Expected ',' or ']' in array.", "数组中应为 ',' 或 ']'。" },
            { "Unescaped control character in string.", "字符串中包含未转义的控制字符。" },
            { "Unterminated string escape.", "字符串转义序列未结束。" },
            { "Incomplete Unicode escape.", "Unicode 转义不完整。" },
            { "Invalid Unicode escape.", "无效的 Unicode 转义。" },
            { "Invalid string escape.", "无效的字符串转义。" },
            { "Unterminated string.", "字符串未闭合。" },
            { "Incomplete number.", "数字不完整。" },
            { "Leading zero in number.", "数字中不应有前导零。" },
            { "Invalid number.", "数字无效。" },
            { "Expected digits after decimal point.", "小数点后应有数字。" },
            { "Expected exponent digits.", "指数部分应有数字。" },
            { "Number is outside the finite JSON range.", "数字超出 JSON 有限表示范围。" },

            // XRD file readers
            { "File path is required.", "必须提供文件路径。" },
            { "excessive scan count", "扫描数量过多" },
            { "invalid or empty scan arrays", "扫描数组无效或为空" },
            { "inconsistent X ordering", "X 顺序不一致" },
            { "excessive point count", "数据点数过多" },
            { "BRML uncompressed data exceeds the input limit.", "BRML 解压数据超过输入大小上限。" },
            { "file exceeds the input size limit", "文件超过输入大小上限" },
            { "BRML archive has too many members", "BRML 压缩包成员过多" },
            { "BRML member exceeds the uncompressed size limit", "BRML 成员超过解压大小上限" },
            { "excessive BRML point or scan count", "BRML 点数或扫描数过多" },
            { "BRML archive is missing referenced member {0}", "BRML 压缩包缺少引用的成员 {0}" },
            { "BRML route has an excessive datum count", "BRML 数据路径的 Datum 数量过多" },
            { "RAW text field is too large", "RAW 文本字段过大" },
            { "unsupported RAW header \"{0}\" (supported: RAW2, RAW4.00, RAW1.01, Rigaku binary, or text export)", "不支持的 RAW 文件头 \"{0}\"（支持：RAW2、RAW4.00、RAW1.01、Rigaku 二进制或文本导出）" },
            { "truncated RAW2 file", "RAW2 文件被截断" },
            { "raw data length is not divisible by 4", "RAW 数据长度不能被 4 整除" },
            { "invalid or excessive RAW2 point count", "RAW2 点数无效或过多" },
            { "invalid RAW2 angle metadata", "RAW2 角度元数据无效" },
            { "truncated RAW4 block header", "RAW4 块头被截断" },
            { "invalid RAW4 block length", "RAW4 块长度无效" },
            { "truncated RAW4 range header", "RAW4 范围头被截断" },
            { "invalid or excessive RAW4 scan coordinates or point count", "RAW4 扫描坐标或点数无效或过多" },
            { "RAW4 records cannot contain an intensity value", "RAW4 记录不能包含强度值" },
            { "truncated RAW4 drive records", "RAW4 驱动记录被截断" },
            { "RAW4 2Theta drive contradicts the range start", "RAW4 的 2Theta 驱动与范围起点矛盾" },
            { "truncated RAW4 intensity data", "RAW4 强度数据被截断" },
            { "truncated RAW4 header", "RAW4 文件头被截断" },
            { "RAW4 measurement range is missing", "缺少 RAW4 测量范围" },
            { "excessive total point count", "总数据点数过多" },
            { "truncated RAW1.01 header", "RAW1.01 文件头被截断" },
            { "invalid RAW1.01 range count", "RAW1.01 范围数量无效" },
            { "truncated RAW1.01 range header", "RAW1.01 范围头被截断" },
            { "invalid RAW1.01 range header size", "RAW1.01 范围头大小无效" },
            { "invalid or excessive RAW1.01 scan coordinates", "RAW1.01 扫描坐标无效或过多" },
            { "RAW1.01 record size is too small", "RAW1.01 记录大小过小" },
            { "RAW1.01 measured 2theta record is too small", "RAW1.01 实测 2theta 记录过小" },
            { "truncated RAW1.01 extra data", "RAW1.01 附加数据被截断" },
            { "truncated RAW1.01 intensity data", "RAW1.01 强度数据被截断" },
            { "positions[{0}] has an invalid or excessive point count", "positions[{0}] 的点数无效或过多" },
            { "positions[{0}] has {1} values but {2} intensities", "positions[{0}] 有 {1} 个数值，但强度有 {2} 个" },
            { "scan {0} beamAttenuationFactors length does not match counts", "扫描 {0} 的 beamAttenuationFactors 长度与 counts 不匹配" },

            // Export, crystallinity and plot validation
            { "A non-empty output path is required.", "输出路径不能为空。" },
            { "The output path has no directory.", "输出路径没有目录部分。" },
            { "At least three matching X/Y data points are required.", "至少需要三个长度匹配的 X/Y 数据点。" },
            { "Threshold fraction must be finite and strictly between 0 and 1.", "阈值比例必须是严格介于 0 和 1 之间的有限数值。" },
            { "Threshold intensity is outside the supported range.", "阈值强度超出支持范围。" },
            { "Total integrated area is outside the supported range.", "总积分面积超出支持范围。" },
            { "Peak integrated area is outside the supported range.", "峰积分面积超出支持范围。" },
            { "Crystallinity analysis failed: ", "结晶度分析失败：" },
            { "Crystallinity analysis failed:", "结晶度分析失败：" },
            { "X data is empty.", "X 数据为空。" },
            { "The processing result is incomplete.", "处理结果不完整。" },
            { "X and processing result arrays must have the same length.", "X 与处理结果数组长度必须一致。" },
            { "Plot data must contain only finite values.", "绘图数据只能包含有限数值。" },
            { "The X range is too extreme to plot safely.", "X 范围过大，无法安全绘图。" },
            { "At least two plot points are required.", "至少需要两个绘图点。" },
            { "The refinement result is incomplete.", "精修结果不完整。" },
            { "Refinement result arrays must have the same length.", "精修结果数组长度必须一致。" },
            { "Enter a finite non-negative instrumental FWHM and a positive shape factor K.", "请输入有限的非负仪器 FWHM 和正的形状因子 K。" },
            { "Crystallite size analysis failed:", "晶粒尺寸分析失败：" },
            { "Kα2 ratio must be between 0 and 1, and lambda2 must be greater than lambda1.", "Kα2 比例必须介于 0 和 1 之间，且 lambda2 必须大于 lambda1。" },
            { "invalid or excessive RAW2 scan count", "RAW2 扫描数量无效或过多" },
            { "truncated RAW2 block header", "RAW2 数据块头已被截断" },
            { "truncated RAW2 intensity data", "RAW2 强度数据已被截断" },
            { "CIF file exceeds the input size limit.", "CIF 文件超过输入大小上限。" },
            { "CIF file contains too many tokens.", "CIF 文件包含的标记过多。" },
            { "Refinement stopped because no further improvement was found.", "未找到进一步改进，精修已停止。" },
            { "PO axis indices must be between -1000 and 1000.", "择优取向轴指数必须介于 -1000 和 1000 之间。" },
            { "Inconsistent instrumental resolution table: all rows must have the same number of columns.", "仪器分辨率表格不一致：所有行必须具有相同列数。" },
            { "RAW4 range uses unsupported scan type '{0}'; only 2Theta scans can be imported.", "RAW4 范围使用了不支持的扫描类型“{0}”；仅可导入 2Theta 扫描。" },
            { "Invalid CIF {0} for atom {1}: {2}", "原子 {1} 的 CIF 字段 {0} 无效：{2}" },
            { "Baseline calculation produced non-finite values. Check the input range and options.", "基线计算产生了非有限值。请检查输入范围和参数。" },
            { "Baseline correction produced non-finite values. Check the input range and options.", "基线校正产生了非有限值。请检查输入范围和参数。" },
            { "Smoothing produced non-finite values. Check the input range and options.", "平滑处理产生了非有限值。请检查输入范围和参数。" },
            { "Polynomial fit produced non-finite coefficients.", "多项式拟合产生了非有限系数。" },
            { "Savitzky-Golay coefficients are non-finite. Try a lower smoothing order.", "Savitzky-Golay 系数为非有限值。请尝试降低平滑阶数。" }
        };

        public static bool IsChinese
        {
            get { return _chinese; }
        }

        public static string T(string english)
        {
            if (!_chinese) return english;
            string chinese;
            if (Zh.TryGetValue(english, out chinese)) return chinese;
            return english;
        }

        public static string F(string english, params object[] args)
        {
            return string.Format(CultureInfo.InvariantCulture, T(english), args);
        }

        public static void Bind(Control control, string english)
        {
            control.Tag = english;
            control.Text = T(english);
        }

        public static void Bind(ToolStripItem item, string english, string tooltipEnglish = null)
        {
            item.Tag = english;
            item.Text = T(english);
            if (tooltipEnglish != null)
            {
                item.ToolTipText = T(tooltipEnglish);
                TooltipKeys[item] = tooltipEnglish;
            }
        }

        public static void ApplyTo(Control root)
        {
            ApplyControl(root);
        }

        private static void ApplyControl(Control control)
        {
            string key = control.Tag as string;
            if (key != null)
            {
                control.Text = T(key);
            }
            ToolStrip strip = control as ToolStrip;
            if (strip != null)
            {
                ApplyItems(strip.Items);
            }
            foreach (Control child in control.Controls)
            {
                ApplyControl(child);
            }
        }

        private static void ApplyItems(ToolStripItemCollection items)
        {
            foreach (ToolStripItem item in items)
            {
                string key = item.Tag as string;
                if (key != null)
                {
                    item.Text = T(key);
                }
                string tooltipKey;
                if (TooltipKeys.TryGetValue(item, out tooltipKey))
                {
                    item.ToolTipText = T(tooltipKey);
                }
                ToolStripMenuItem menuItem = item as ToolStripMenuItem;
                if (menuItem != null && menuItem.HasDropDownItems)
                {
                    ApplyItems(menuItem.DropDownItems);
                }
            }
        }

        public static void SetLanguage(bool chinese, bool save)
        {
            _chinese = chinese;
            if (save) Save();
        }

        private static string LanguageFilePath
        {
            get
            {
                string appData = Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData);
                return Path.Combine(Path.Combine(appData, "Xplore"), "language.txt");
            }
        }

        public static void Load()
        {
            try
            {
                string path = LanguageFilePath;
                if (File.Exists(path))
                {
                    string text = File.ReadAllText(path).Trim().ToLowerInvariant();
                    _chinese = !(text == "en" || text == "english");
                }
            }
            catch
            {
                _chinese = true;
            }
        }

        public static void Save()
        {
            try
            {
                string path = LanguageFilePath;
                string folder = Path.GetDirectoryName(path);
                if (!Directory.Exists(folder)) Directory.CreateDirectory(folder);
                AtomicFileUtility.WriteAllText(path, _chinese ? "zh" : "en", new UTF8Encoding(false));
            }
            catch
            {
            }
        }
    }
}
