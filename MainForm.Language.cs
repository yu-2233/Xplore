using System.Drawing;

namespace Xplore
{
    internal sealed partial class MainForm
    {
        private void SetLanguage(bool chinese)
        {
            L.SetLanguage(chinese, true);
            if (_langZhItem != null) _langZhItem.Checked = chinese;
            if (_langEnItem != null) _langEnItem.Checked = !chinese;
            ApplyLanguage();
        }

        private void ApplyLanguage()
        {
            L.ApplyTo(this);
            if (_scanCombo != null && _xrdScans.Count > 0)
            {
                PopulateScanCombo();
            }
            if (_xrdInfoLabel != null)
            {
                if (_currentXrdScan != null && _xrdResult != null)
                {
                    UpdateXrdInfo(_xrdResult);
                }
                else if (_currentXrdScan == null)
                {
                    _xrdInfoLabel.ForeColor = SystemColors.ControlText;
                    _xrdInfoLabel.Text = L.T("No XRD data loaded.");
                }
                else
                {
                    // Re-run to regenerate a validation error in the new language.
                    ProcessCurrentXrd(false);
                }
            }
            if (_curvePlot != null)
            {
                _curvePlot.Invalidate();
            }
            UpdateTitle();
            UpdateStatus();
        }
    }
}
