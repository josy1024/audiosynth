using System.Drawing;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Windows.Forms;
using audiosynth.Core;
using Xunit;

namespace audiosynth.Tests;

/// <summary>#208: the green dot marks the chosen entry, not every row the mouse passed.</summary>
public sealed class PickBoxTests
{
    private const int SetCurrentSelection = 0x014E; // CB_SETCURSEL: moves the selection without an event, like the mouse does

    [DllImport("user32.dll")]
    private static extern IntPtr SendMessage(IntPtr window, int message, IntPtr w, IntPtr l);

    private static void Call(PickBox box, string method, object args) =>
        typeof(PickBox).GetMethod(method, BindingFlags.Instance | BindingFlags.NonPublic)!.Invoke(box, new[] { args });

    private static void Open(PickBox box) => Call(box, "OnDropDown", EventArgs.Empty);

    private static bool HasDot(PickBox box, int row)
    {
        using var bmp = new Bitmap(120, 20);
        using (var g = Graphics.FromImage(bmp))
            Call(box, "OnDrawItem", new DrawItemEventArgs(g, box.Font, new Rectangle(0, 0, 120, 20), row, DrawItemState.None));
        return Enumerable.Range(0, 16).Any(x => bmp.GetPixel(x, 10).ToArgb() == UiColors.Dot.ToArgb());
    }

    [Fact]
    public void Only_the_chosen_entry_has_a_dot_while_the_mouse_moves_over_the_list()
    {
        Exception? failure = null;
        var thread = new Thread(() =>
        {
            try
            {
                using var box = new PickBox();
                box.Items.AddRange(new object[] { "House", "Disco", "Techno", "Rock" });
                _ = box.Handle;
                box.SelectedIndex = 3;
                Open(box);
                for (int row = 0; row < 3; row++)
                {
                    SendMessage(box.Handle, SetCurrentSelection, row, 0);
                    Assert.False(HasDot(box, row), $"row {row} is only under the mouse");
                    Assert.True(HasDot(box, 3), "the chosen row keeps its dot");
                }
                box.SelectedIndex = 1; // picked: next time the dot is there
                Open(box);
                Assert.True(HasDot(box, 1));
                Assert.False(HasDot(box, 3));
            }
            catch (Exception ex) { failure = ex; }
        });
        thread.SetApartmentState(ApartmentState.STA);
        thread.Start();
        thread.Join();
        Assert.Null(failure);
    }
}
