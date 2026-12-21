using System;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Windows.Forms;
using audiosynth;
using audiosynth.Core;
using Xunit;

namespace audiosynth.Tests;

/// <summary>D67: on a 1920 × 1080 laptop at 150 % the text grew but the layout did not
/// (josy's bug report 2026-12-21). The whole window now grows by one factor that fits the screen.</summary>
public sealed class UiScaleTests
{
    private static Size WindowAt(float factor, float windowsScale) => new(
        (int)Math.Ceiling(UiScale.DesignClient.Width * factor + UiScale.Chrome.Width * windowsScale),
        (int)Math.Ceiling(UiScale.DesignClient.Height * factor + UiScale.Chrome.Height * windowsScale));

    [Fact]
    public void Laptop_at_150_percent_grows_but_still_fits()
    {
        var work = new Size(1920, 1032); // 1080 minus the taskbar
        float f = UiScale.Fit(1.5f, work);
        Assert.InRange(f, 1.3f, 1.45f);
        var window = WindowAt(f, 1.5f);
        Assert.True(window.Width <= work.Width && window.Height <= work.Height, $"window {window} > work area {work}");
    }

    [Theory]
    [InlineData(1.0f, 1920, 1040, 1.0f)]   // 100 %: nothing changes
    [InlineData(1.25f, 2560, 1400, 1.25f)] // room enough: exactly the Windows scaling
    [InlineData(2.0f, 3840, 2080, 2.0f)]   // 4K at 200 %
    [InlineData(1.5f, 1280, 700, 1.0f)]    // too small even at 100 %: stays 100 %, the window scrolls
    [InlineData(1.0f, 1366, 728, 1.0f)]
    public void Factor_is_windows_scaling_limited_by_the_screen(float windowsScale, int w, int h, float expected)
    {
        Assert.Equal(expected, UiScale.Fit(windowsScale, new Size(w, h)), 3);
    }

    [Fact]
    public void Broken_screen_values_give_100_percent()
    {
        Assert.Equal(1f, UiScale.Fit(0f, new Size(1920, 1080)));
        Assert.Equal(1f, UiScale.Fit(1.5f, Size.Empty));
    }

    [Theory]
    [InlineData("1.4", 1.4f)]
    [InlineData("140", 1.4f)]
    [InlineData("140%", 1.4f)]
    [InlineData(" 1.25 ", 1.25f)]
    public void Override_reads_factor_or_percent(string value, float expected)
    {
        Assert.Equal(expected, UiScale.Override(value)!.Value, 3);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("big")]
    [InlineData("0.1")]
    [InlineData("900")]
    public void Override_ignores_nonsense(string? value) => Assert.Null(UiScale.Override(value));

    [Fact]
    public void Apply_grows_bounds_and_text_together_and_keeps_right_edge()
    {
        using var form = new Form { ClientSize = new Size(200, 100), Font = new Font("Segoe UI", 9f) };
        var button = new Button
        {
            Location = new Point(150, 10), Size = new Size(40, 20),
            Anchor = AnchorStyles.Top | AnchorStyles.Right, Font = new Font("Segoe UI", 12f, FontStyle.Bold),
        };
        var label = new Label { Location = new Point(10, 40), Size = new Size(100, 20) }; // inherits the form's font
        form.Controls.Add(button);
        form.Controls.Add(label);

        UiScaler.Apply(form, 1.5f);

        Assert.Equal(new Size(300, 150), form.ClientSize);
        Assert.Equal(new Rectangle(225, 15, 60, 30), button.Bounds);
        Assert.Equal(new Rectangle(15, 60, 150, 30), label.Bounds);
        Assert.Equal(GraphicsUnit.Pixel, button.Font.Unit);
        Assert.Equal(12f * 4f / 3f * 1.5f, button.Font.Size, 2);
        Assert.Equal(FontStyle.Bold, button.Font.Style);
        Assert.Equal(9f * 4f / 3f * 1.5f, label.Font.Size, 2);
    }

    [Fact]
    public void Apply_at_100_percent_changes_nothing()
    {
        using var form = new Form { ClientSize = new Size(200, 100) };
        var button = new Button { Location = new Point(150, 10), Size = new Size(40, 20), Font = new Font("Segoe UI", 12f) };
        form.Controls.Add(button);
        UiScaler.Apply(form, 1f);
        Assert.Equal(new Rectangle(150, 10, 40, 20), button.Bounds);
        Assert.Equal(GraphicsUnit.Point, button.Font.Unit);
    }

    // The bug: WinForms grew only the text (AutoScaleMode.Font, per-monitor DPI) while the
    // hand-placed layout stayed at 100 %. The app now scales itself and turns that off.
    [Fact]
    public void WinForms_font_autoscaling_is_off_and_the_app_scales_itself()
    {
        var src = Path.Combine(RepoRoot(), "audiosynthSOL", "audiosynth");
        var designers = Directory.GetFiles(src, "*.Designer.cs", SearchOption.AllDirectories)
            .Where(f => !f.Contains($"{Path.DirectorySeparatorChar}obj{Path.DirectorySeparatorChar}")
                     && !f.Contains($"{Path.DirectorySeparatorChar}bin{Path.DirectorySeparatorChar}"))
            .ToList();
        Assert.NotEmpty(designers);
        foreach (var file in designers)
            Assert.DoesNotContain("AutoScaleMode.Font", File.ReadAllText(file));

        var program = File.ReadAllText(Path.Combine(src, "Program.cs"));
        Assert.Contains("HighDpiMode.SystemAware", program);
        Assert.Contains("UiScaler.Init()", program);
        Assert.Contains("UiScaler.Apply(this)", File.ReadAllText(Path.Combine(src, "UI", "KeyPlayerForm.cs")));
    }

    // josy 2026-12-21: with D67 no button text shrinks because its label is long
    // (the quick fix made every label over 6 letters 2 pt smaller, at 100 % too).
    [Fact]
    public void Long_button_labels_keep_their_text_size()
    {
        var layout = File.ReadAllText(Path.Combine(RepoRoot(), "audiosynthSOL", "audiosynth", "UI", "KeyPlayerForm.Layout.cs"));
        Assert.DoesNotContain("Text.Length>6", layout.Replace(" ", ""));
    }

    private static string RepoRoot()
    {
        var dir = new DirectoryInfo(AppContext.BaseDirectory);
        while (dir != null && !File.Exists(Path.Combine(dir.FullName, "AGENTS.md"))) dir = dir.Parent;
        return dir?.FullName ?? throw new DirectoryNotFoundException("repo root");
    }
}
