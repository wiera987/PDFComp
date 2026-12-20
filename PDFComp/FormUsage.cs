using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Data;
using System.Drawing;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace PDFComp
{
    public partial class FormUsage : DpiForm
    {
        public FormUsage()
        {
            InitializeComponent();
            float designScale = AutoScaleDimensions.Width / 96;
            Rectangle buttonBounds = button1.Bounds;
            int footerHeight = panelButtons.Height;
            Rectangle textBounds = label1.Bounds;
            Rectangle imageBounds = pictureBox1.Bounds;
            int linkLeft = linkLabelHowTo.Left;
            int imageGap = imageBounds.Top - linkLabelHowTo.Bottom;
            DpiDialogSize.Bind(this, fitWorkingArea: true, scaleControls: dpi =>
            {
                // Use the startup DPI for both the scrollable content and the footer.
                double factor = dpi / (96.0 * designScale);
                int Scale(int value) => (int)Math.Round(value * factor);

                panelButtons.Height = Scale(footerHeight);
                button1.SetBounds(Scale(buttonBounds.X), Scale(buttonBounds.Y),
                    Scale(buttonBounds.Width), Scale(buttonBounds.Height));

                panelContent.SuspendLayout();
                try
                {
                    ResetScroll();
                    int textWidth = Scale(textBounds.Width);
                    int preferredHeight = label1.GetPreferredSize(new Size(textWidth, 0)).Height;
                    label1.SetBounds(Scale(textBounds.X), Scale(textBounds.Y), textWidth,
                        Math.Max(Scale(textBounds.Height), preferredHeight));

                    // Position the link and the illustration after the text has been measured.
                    linkLabelHowTo.Location = new Point(Scale(linkLeft), label1.Bottom);
                    int linkHeight = linkLabelHowTo.GetPreferredSize(Size.Empty).Height;
                    pictureBox1.SetBounds(Scale(imageBounds.X), linkLabelHowTo.Top + linkHeight + Scale(imageGap),
                        Scale(imageBounds.Width), Scale(imageBounds.Height));
                }
                finally
                {
                    panelContent.ResumeLayout();
                }
            });
            Shown += (sender, e) => ResetScroll();
            string defaultLinkText = linkLabelHowTo.Text;
            LinkArea defaultLinkArea = linkLabelHowTo.LinkArea;
            UiLanguages.Bind(this, () =>
            {
                string title = UiLanguages.Text("Usage.HelpLinkText",
                    defaultLinkText.Substring(defaultLinkArea.Start, defaultLinkArea.Length));
                int start = linkLabelHowTo.Text.IndexOf(title, StringComparison.Ordinal);
                if (start >= 0)
                {
                    linkLabelHowTo.LinkArea = new LinkArea(start, title.Length);
                }
                else
                {
                    // Keep the original English link when a partial translation omits its matching title.
                    linkLabelHowTo.Text = defaultLinkText;
                    linkLabelHowTo.LinkArea = defaultLinkArea;
                }
            });
        }

        private void ResetScroll()
        {
            // The scrollable viewport can shift its content while the window is resized.
            panelContent.AutoScrollPosition = Point.Empty;
        }

        private void button1_Click(object sender, EventArgs e)
        {
            Close();
        }

        private void FormUsage_MouseClick(object sender, MouseEventArgs e)
        {
            Close();
        }

        private void linkLabelHowTo_LinkClicked(object sender, LinkLabelLinkClickedEventArgs e)
        {
            System.Diagnostics.Process.Start("https://github.com/wiera987/PDFComp/wiki");
        }
    }

    public class DpiForm : Form
    {
        internal Size DesignClientSize { get; private set; }

        protected override void ScaleControl(SizeF factor, BoundsSpecified specified)
        {
            // Capture the designer's client size before the first automatic scaling.
            if (DesignClientSize.IsEmpty)
            {
                DesignClientSize = ClientSize;
            }

            base.ScaleControl(factor, specified);
        }
    }

    internal static class DpiDialogSize
    {
        // Apply the design size at startup DPI and remember the normal size after manual resizing.
        internal static void Bind(Form form, bool keepUserSize = false, bool fitWorkingArea = false,
            Action<int> scaleControls = null, params Button[] fixedButtons)
        {
            if (LicenseManager.UsageMode == LicenseUsageMode.Designtime || form.Site?.DesignMode == true)
            {
                return;
            }

            float designDpi = form.AutoScaleDimensions.Width;
            Size logicalSize = ToLogicalSize(form.ClientSize, designDpi);
            var buttonBounds = fixedButtons.Select(button => (Button: button, Bounds: button.Bounds)).ToArray();
            if (form is DpiForm dpiForm && !dpiForm.DesignClientSize.IsEmpty)
            {
                logicalSize = dpiForm.DesignClientSize;
            }

            var fonts = new DpiControlFonts();
            AddTextControls(form);
            form.Disposed += (sender, e) => fonts.Dispose();
            bool resizeOnRestore = false;
            int startupDpi = 0;

            void AddTextControls(Control parent)
            {
                foreach (Control child in parent.Controls)
                {
                    if (child is Label || child is ButtonBase || child is TextBoxBase ||
                        child is ComboBox || child is GroupBox || child is TreeView ||
                        child is UpDownBase || child is TabControl || child is ListControl)
                    {
                        fonts.Add(child);
                    }
                    if (child.HasChildren && !(child is UserControl) && !(child is ToolStrip) &&
                        !(child is UpDownBase))
                    {
                        AddTextControls(child);
                    }
                }
            }

            void ApplyLayout()
            {
                if (form.IsDisposed)
                {
                    return;
                }

                form.SuspendLayout();
                try
                {
                    int dpi = startupDpi;
                    fonts.Apply(dpi);
                    resizeOnRestore = form.WindowState != FormWindowState.Normal;
                    if (resizeOnRestore)
                    {
                        return;
                    }

                    int width = (int)Math.Round(logicalSize.Width * dpi / 96.0);
                    int height = (int)Math.Round(logicalSize.Height * dpi / 96.0);
                    Rectangle workArea = Screen.FromControl(form).WorkingArea;
                    if (fitWorkingArea)
                    {
                        width = Math.Min(width, Math.Max(1, workArea.Width - (form.Width - form.ClientSize.Width)));
                        height = Math.Min(height, Math.Max(1, workArea.Height - (form.Height - form.ClientSize.Height)));
                    }

                    form.ClientSize = new Size(width, height);
                    int Scale(int value) => (int)Math.Round(value * dpi / (double)designDpi);
                    foreach (var item in buttonBounds)
                    {
                        Rectangle bounds = item.Bounds;
                        item.Button.SetBounds(Scale(bounds.X), Scale(bounds.Y), Scale(bounds.Width), Scale(bounds.Height));
                    }

                    scaleControls?.Invoke(dpi);
                    if (fitWorkingArea)
                    {
                        int left = Math.Max(workArea.Left, Math.Min(form.Left, workArea.Right - form.Width));
                        int top = Math.Max(workArea.Top, Math.Min(form.Top, workArea.Bottom - form.Height));
                        form.Location = new Point(left, top);
                    }
                }
                finally
                {
                    form.ResumeLayout();
                }
            }

            form.Load += (sender, e) =>
            {
                startupDpi = form.DeviceDpi;
                ApplyLayout();
            };
            form.Resize += (sender, e) =>
            {
                if (resizeOnRestore && form.WindowState == FormWindowState.Normal)
                {
                    resizeOnRestore = false;
                    ApplyLayout();
                }
            };

            if (keepUserSize)
            {
                Size resizeStartSize = Size.Empty;
                form.ResizeBegin += (sender, e) =>
                {
                    resizeStartSize = form.ClientSize;
                };
                form.ResizeEnd += (sender, e) =>
                {
                    if (startupDpi != 0 && form.WindowState == FormWindowState.Normal && form.ClientSize != resizeStartSize)
                    {
                        logicalSize = ToLogicalSize(form.ClientSize, startupDpi);
                    }
                };
            }
        }

        internal static void FitButtonRow(Form form, int dpi, params Button[] buttons)
        {
            int right = buttons[buttons.Length - 1].Right;
            for (int index = buttons.Length - 1; index >= 0; index--)
            {
                Button button = buttons[index];
                int gap = index > 0 ? button.Left - buttons[index - 1].Right : 0;
                Size preferred = button.GetPreferredSize(Size.Empty);
                button.Size = new Size(Math.Max(button.Width, preferred.Width), Math.Max(button.Height, preferred.Height));
                button.Left = right - button.Width;
                right = button.Left - gap;
            }

            // Keep the entire row inside the client area after the window is constrained to the screen.
            int margin = (int)Math.Round(6 * dpi / 96.0);
            int rowLeft = buttons[0].Left;
            int rowRight = buttons[buttons.Length - 1].Right;
            int rowBottom = buttons.Max(button => button.Bottom);
            int dx = Math.Max(margin - rowLeft, Math.Min(0, form.ClientSize.Width - margin - rowRight));
            int dy = Math.Min(0, form.ClientSize.Height - margin - rowBottom);
            foreach (Button button in buttons)
            {
                button.Location = new Point(button.Left + dx, Math.Max(0, button.Top + dy));
            }
        }

        private static Size ToLogicalSize(Size size, float dpi)
        {
            return new Size((int)Math.Round(size.Width * 96 / dpi), (int)Math.Round(size.Height * 96 / dpi));
        }
    }

    internal sealed class DpiControlFonts : IDisposable
    {
        private readonly List<(Font Original, float PixelsAt96Dpi, Action<Font> Assign)> controls =
            new List<(Font Original, float PixelsAt96Dpi, Action<Font> Assign)>();
        private readonly Dictionary<Font, Font> scaledFonts = new Dictionary<Font, Font>();

        internal void Add(Control control)
        {
            Add(control.Font, font => control.Font = font);
        }

        internal void Add(Font original, Action<Font> assign)
        {
            float pixels = original.SizeInPoints * 96 / 72;
            if (original.Unit == GraphicsUnit.Pixel)
            {
                pixels = original.Size;
            }
            else if (original.Equals(Control.DefaultFont))
            {
                // The default font comes from a system font with an unscaled pixel height.
                pixels *= original.GetHeight() / original.GetHeight(96);
            }

            controls.Add((original, pixels, assign));
        }

        // WinForms 4.8 can retain the native font after scaling the control's bounds.
        // Derive the device font from the original font at startup DPI.
        internal void Apply(int dpi)
        {
            foreach (var control in controls)
            {
                Font original = control.Original;
                if (!scaledFonts.TryGetValue(original, out Font font))
                {
                    float pixels = control.PixelsAt96Dpi * dpi / 96;
                    font = new Font(original.FontFamily, pixels, original.Style, GraphicsUnit.Pixel,
                        original.GdiCharSet, original.GdiVerticalFont);
                    scaledFonts.Add(original, font);
                }

                control.Assign(font);
            }
        }

        public void Dispose()
        {
            foreach (Font font in scaledFonts.Values)
            {
                font.Dispose();
            }

            scaledFonts.Clear();
        }
    }
}
