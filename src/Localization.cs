using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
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
            { "Xplore 2.0\n\nA tiny XRD data toolkit.\n\n- Open .brml/.raw/.xrdml/.csv/.xy data and batch-convert a folder to CSV\n- Baseline correction (ARPLS, AirPLS, AsLS, iModPoly, ModPoly, Polynomial)\n- Savitzky-Golay smoothing with live preview\n- Interactive curve plot with zoom, pan, hover readout and PNG export\n\nNo Python or extra runtime needed. Built with the .NET Framework\nthat ships with Windows. MIT License.",
              "Xplore 2.0\n\n一个小巧的 XRD 数据处理工具。\n\n- 打开 .brml / .raw / .xrdml / .csv / .xy 数据，批量转换文件夹为 CSV\n- 基线校正（ARPLS、AirPLS、AsLS、iModPoly、ModPoly、Polynomial）\n- Savitzky-Golay 平滑，参数调整实时预览\n- 交互式曲线图：缩放、平移、悬停读数，导出 PNG\n\n无需 Python 或额外运行库，仅依赖 Windows 自带的 .NET Framework。\nMIT 许可。" },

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
            { "scan {0} has no usable 2Theta positions", "第 {0} 个扫描没有可用的 2Theta 位置" }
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
                File.WriteAllText(path, _chinese ? "zh" : "en");
            }
            catch
            {
            }
        }
    }
}
