using System;
using System.Drawing;
using System.Linq;
using System.Windows.Forms;

namespace audiosynth
{
    /// <summary>
    /// Audio outputs (josy 2026-12-19): the main mix follows the Windows default live or plays on a
    /// picked device (picker under Reset Audio); the mic monitor has its own output, always a
    /// headset (picker next to Monitor in MIC LOOP). Picks are saved in the session and win over
    /// the settings start values Audio:OutputDeviceName / Audio:MonitorDeviceName.
    /// </summary>
    public partial class KeyPlayerForm
    {
        private const string WindowsDefaultItem = "Windows-Standard (folgt)";
        private const string AutoHeadsetItem = "Auto"; // = first headset

        private ComboBox cboOutput = null!;
        private ComboBox cboMonitor = null!;
        /// <summary>Main output picked in the app; "" = Windows default; null = never picked.</summary>
        private string? outputChoice;
        /// <summary>Monitor device picked in the app; "" = first headset; null = never picked.</summary>
        private string? monitorChoice;

        private void BuildAudioPickers()
        {
            // Header, under Reset Audio (window coordinates after the style bar moved everything 58 px down).
            cboOutput = new ComboBox
            {
                Location = new Point(860, 136), Size = new Size(160, 21),
                DropDownStyle = ComboBoxStyle.DropDownList, DropDownWidth = 320, TabStop = false,
                Font = new Font("Segoe UI", 8F),
            };
            cboOutput.DropDown += (_, _) => FillOutputPicker();
            cboOutput.SelectionChangeCommitted += (_, _) =>
            {
                outputChoice = cboOutput.SelectedIndex <= 0 ? "" : (string)cboOutput.SelectedItem!;
                synthEngine.SwitchOutput(outputChoice);
            };
            Controls.Add(cboOutput);
            cboOutput.BringToFront();
            keyTips.SetToolTip(cboOutput,
                "Audio-Ausgang. \"Windows-Standard\" wechselt mit, wenn Windows umschaltet (z. B. Kopfhörer → Lautsprecher).");

            // MIC LOOP, right of the Monitor checkbox.
            cboMonitor = new ComboBox
            {
                Location = new Point(chkMicMonitor.Right + 4, chkMicMonitor.Top - 2), DropDownStyle = ComboBoxStyle.DropDownList,
                DropDownWidth = 320, TabStop = false, Font = new Font("Segoe UI", 8F),
            };
            cboMonitor.Width = grpMic.ClientSize.Width - cboMonitor.Left - 6;
            cboMonitor.DropDown += (_, _) => FillMonitorPicker();
            cboMonitor.SelectionChangeCommitted += (_, _) =>
            {
                monitorChoice = cboMonitor.SelectedIndex <= 0 ? "" : (string)cboMonitor.SelectedItem!;
                if (!synthEngine.SetMonitorDevice(monitorChoice)) chkMicMonitor.Checked = false;
            };
            grpMic.Controls.Add(cboMonitor);

            FillOutputPicker();
            FillMonitorPicker();
        }

        private void FillOutputPicker() =>
            FillPicker(cboOutput, WindowsDefaultItem, synthEngine.Options.OutputDeviceName);

        private void FillMonitorPicker()
        {
            FillPicker(cboMonitor, AutoHeadsetItem, synthEngine.MonitorDeviceName);
            if (cboMonitor == null) return;
            string now = synthEngine.MonitorDeviceInUse is { } d ? $"Jetzt: {d}." : "Monitor aus.";
            keyTips.SetToolTip(cboMonitor,
                $"Monitor-Ausgang: nur das Mikro, immer auf den Kopfhörer — nie über Lautsprecher. \"Auto\" = erster Kopfhörer. {now}");
        }

        private void FillPicker(ComboBox box, string firstItem, string current)
        {
            if (box == null) return;
            try
            {
                var names = AudioDevices.OutputNames();
                box.BeginUpdate();
                box.Items.Clear();
                box.Items.Add(firstItem);
                foreach (var n in names) box.Items.Add(n);
                if (string.IsNullOrWhiteSpace(current)) box.SelectedIndex = 0;
                else
                {
                    var match = names.FirstOrDefault(n => string.Equals(n, current, StringComparison.OrdinalIgnoreCase))
                        ?? names.FirstOrDefault(n => n.Contains(current, StringComparison.OrdinalIgnoreCase));
                    if (match == null) { box.Items.Add(current); match = current; } // unplugged: keep the choice visible
                    box.SelectedItem = match;
                }
            }
            finally
            {
                box.EndUpdate();
            }
        }

        /// <summary>Settings start values, then the session picks (which win).</summary>
        private void ApplyAudioChoices(SessionState? session)
        {
            outputChoice = session?.OutputDevice;
            monitorChoice = session?.MonitorDevice;
            var output = outputChoice ?? settings.Audio.OutputDeviceName ?? "";
            if (!string.Equals(output, synthEngine.Options.OutputDeviceName, StringComparison.Ordinal))
                synthEngine.SwitchOutput(output);
            synthEngine.SetMonitorDevice(monitorChoice ?? settings.Audio.MonitorDeviceName ?? "");
            FillOutputPicker();
            FillMonitorPicker();
        }

        /// <summary>Audio options from the settings with the in-app output pick on top.</summary>
        private AudioOptions EffectiveAudioOptions() =>
            AudioOptions.From(settings.Audio) with { OutputDeviceName = outputChoice ?? settings.Audio.OutputDeviceName ?? "" };

        /// <summary>Monitor checkbox: on only with a headset output.</summary>
        private void ApplyMonitorCheckbox()
        {
            if (!synthEngine.SetMonitor(chkMicMonitor.Checked) && chkMicMonitor.Checked)
                chkMicMonitor.Checked = false; // no headset: stays off, the status bar says why
            FillMonitorPicker();
        }
    }
}
