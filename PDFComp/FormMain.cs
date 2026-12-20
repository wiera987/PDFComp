using DiffMatchPatch;
using PdfiumViewer;
using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Data;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Imaging;
using System.Linq;
using System.Runtime.InteropServices;
using System.Runtime.InteropServices.ComTypes;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Forms;
using static PDFComp.PdfPanel;

namespace PDFComp
{
    public partial class FormMain : DpiForm
    {
        private enum ComparisonMode { Page, Bookmark, Document }
        private ComparisonMode comparisonMode = ComparisonMode.Bookmark;
        private bool updatingLanguage;
        private readonly object[] defaultDiffTypeItems;
        private readonly string[] defaultJumpTexts;
        private readonly DpiIcon[] compactToolbarIcons;
        private readonly DpiIcon[] normalToolbarIcons;
        private readonly DpiControlFonts menuAndComboFonts = new DpiControlFonts();
        private readonly int menuHeightAt96Dpi;
        private Font[] mainToolStripFonts;
        private int startupDpi;
        readonly Double ZoomInScale = 0.1;      // zoom : 10%..26%..80%..100%..200%..400%...900%  
        readonly Double ZoomOutScale = 0.01;    // scale:    -2%, -3%, -5%, +10%, +20%, +50%
        FormFind formFind = null;
        FormDiffInfo formDiffInfo = null;
        FormOptions formOptions = null;
        ToolTip tipJump1 = null;
        ToolTip tipJump2 = null;
        PdfTextStyleFlags styleFlags = PdfTextStyleFlags.None;
        PagePairList pagePairList = null;
        PdfRotation rotation;
        Double zoom;
        Boolean zoomIn;
        Boolean zoomOut;
        Boolean reduceColor = true;
        bool holdZoom = false;
        bool blinkingMarker = false;
        int blinkIntervalMS = 0;
        Stopwatch stopwatchBlinking = new Stopwatch();

        public FormMain()
        {
            InitializeComponent();
            DpiDialogSize.Bind(this, keepUserSize: true, fitWorkingArea: true);
            menuHeightAt96Dpi = (int)Math.Round(menuStrip.Height * 96 / AutoScaleDimensions.Height);
            menuAndComboFonts.Add(menuStrip);
            menuAndComboFonts.Add(toolStripComboBoxDiffType.ComboBox);
            compactToolbarIcons = new[] { toolStripButtonPanel1Prev, toolStripButtonPanel1Next,
                toolStripButtonPanel2Prev, toolStripButtonPanel2Next,
                toolStripButtonJumpScopeDiff, toolStripButtonJumpScopePage, toolStripButtonStaticMarker, toolStripButtonBlinkMarker }
                .Select(button => new DpiIcon(button.Name, button.Image, image => button.Image = image)).ToArray();
            normalToolbarIcons = toolStrip2.Items.OfType<ToolStripButton>()
                .Where(button => button.DisplayStyle == ToolStripItemDisplayStyle.Image
                    && button.ImageScaling == ToolStripItemImageScaling.SizeToFit)
                .Select(button => new DpiIcon(button.Name, button.Image, image => button.Image = image)).ToArray();
            InitializeRecentComparisons();
            defaultDiffTypeItems = toolStripComboBoxDiffType.Items.Cast<object>().ToArray();
            defaultJumpTexts = new[] { toolStripButtonPrevDiff.Text, toolStripButtonNextDiff.Text,
                previousDifferenceToolStripMenuItem.Text, nextDifferenceToolStripMenuItem.Text };
            toolStripSplitButtonCompare.Text = bookmarkToolStripMenuItem.Text;
            toolStripComboBoxDiffType.SelectedIndex = 0;
            pdfPanel1.toolStripButtonNextPage.ToolTipText = "Next Page / Ctrl + RIGHT_ARROW";
            pdfPanel1.toolStripButtonPrevPage.ToolTipText = "Prev Page / Ctrl + LEFT_ARROW";
            pdfPanel2.toolStripButtonNextPage.ToolTipText = "Next Page / Alt + RIGHT_ARROW";
            pdfPanel2.toolStripButtonPrevPage.ToolTipText = "Prev Page / Alt + LEFT_ARROW";

            previousDifferenceToolStripMenuItem.ShortcutKeyDisplayString = "Shift+F8 / P";
            nextDifferenceToolStripMenuItem.ShortcutKeyDisplayString = "F8 / N";

            // Operate Jump scope navigation like a toggle button
            SwitchJumpScopeToDiffMode();

            // Operate Blinking diff marker like a toggle button
            SwitchBlinkMarker(Properties.Settings.Default.UseBlinkingDiffMarker);

            zoom = 1.0;
            zoomIn = false;
            zoomOut = false;
            rotation = PdfRotation.Rotate0;

            tipJump1 = new ToolTip();
            tipJump2 = new ToolTip();

            // Debug ExtractDiffSpan2
            formDiffInfo = new FormDiffInfo();
#if DEBUG
            formDiffInfo.Show();

            // Debug menu is displayed only in Debug mode.
            outputDebugLogToolStripMenuItem.Visible = true;
#endif
            UiLanguages.Bind(this, RefreshLanguage);
            Disposed += (sender, e) =>
            {
                DisposeMainToolStripFonts();
                menuAndComboFonts.Dispose();
                foreach (DpiIcon icon in compactToolbarIcons)
                {
                    icon.Dispose();
                }
            };
        }

        protected override void OnLoad(EventArgs e)
        {
            startupDpi = DeviceDpi;
            ScaleMainToolStrip();
            base.OnLoad(e);
        }

        // Scale fixed toolbar sizes from the 96-DPI designer values when the main window loads.
        private void ScaleMainToolStrip()
        {
            Size Scale(int width, int height)
            {
                return new Size(LogicalToDeviceUnits(width), LogicalToDeviceUnits(height));
            }

            SuspendLayout();
            toolStrip2.SuspendLayout();
            try
            {
                menuStrip.Height = LogicalToDeviceUnits(menuHeightAt96Dpi);
                toolStrip2.Height = LogicalToDeviceUnits(33);
                toolStrip2.Padding = new Padding(0, 0, LogicalToDeviceUnits(1), 0);
                ScaleMainToolStripFonts();
                menuAndComboFonts.Apply(DeviceDpi);
                Size imageSize = Scale(24, 24);
                bool imageSizeChanged = toolStrip2.ImageScalingSize != imageSize;
                toolStrip2.ImageScalingSize = imageSize;
                foreach (DpiIcon icon in compactToolbarIcons)
                {
                    icon.Update(LogicalToDeviceUnits(16));
                }

                foreach (DpiIcon icon in normalToolbarIcons)
                {
                    icon.Update(imageSize.Width, scaleImage: false);
                }
                Padding itemMargin = new Padding(0, LogicalToDeviceUnits(1), 0, LogicalToDeviceUnits(2));
                foreach (ToolStripItem item in toolStrip2.Items)
                {
                    if (!(item is ToolStripSeparator) && item != toolStripComboBoxDiffType)
                    {
                        item.Margin = itemMargin;
                    }

                    // Refresh cached button layouts that still use the previous image size.
                    if (imageSizeChanged && item.Image != null && item.ImageScaling == ToolStripItemImageScaling.SizeToFit)
                    {
                        item.ImageScaling = ToolStripItemImageScaling.None;
                        item.ImageScaling = ToolStripItemImageScaling.SizeToFit;
                    }
                }

                toolStripButtonPanel1Prev.Size = toolStripButtonPanel1Next.Size =
                    toolStripButtonPanel2Prev.Size = toolStripButtonPanel2Next.Size = Scale(18, 30);
                toolStripButtonJumpScopeDiff.Size = toolStripButtonJumpScopePage.Size =
                    toolStripButtonStaticMarker.Size = toolStripButtonBlinkMarker.Size = Scale(23, 30);
                toolStripSplitButtonCompare.DropDownButtonWidth = LogicalToDeviceUnits(11);
                toolStripSeparator5.Size = toolStripSeparator6.Size = Scale(32, 33);
                toolStripLabel1.Size = Scale(24, 30);
                toolStripComboBoxDiffType.Margin = new Padding(LogicalToDeviceUnits(1), 0, LogicalToDeviceUnits(1), 0);
                toolStripComboBoxDiffType.Size = Scale(140, 23);
                toolStripTrackBarZoom.Size = Scale(176, 22);
            }
            finally
            {
                toolStrip2.ResumeLayout();
                ResumeLayout();
            }
        }

        // Recreate the toolbar fonts in device pixels so text measurement follows the current DPI.
        private void ScaleMainToolStripFonts()
        {
            Font ScaleFont(Font font, int pixelsAt96Dpi)
            {
                return new Font(font.FontFamily, LogicalToDeviceUnits(pixelsAt96Dpi), font.Style,
                    GraphicsUnit.Pixel, font.GdiCharSet, font.GdiVerticalFont);
            }

            var fonts = new[]
            {
                ScaleFont(toolStrip2.Font, 12),
                ScaleFont(toolStripSplitButtonCompare.Font, 12),
                ScaleFont(toolStripLabelResult.Font, 9),
                ScaleFont(toolStripLabelZoom.Font, 12)
            };

            toolStrip2.ResetFont();
            toolStripSplitButtonCompare.ResetFont();
            toolStripLabelResult.ResetFont();
            toolStripLabelZoom.ResetFont();
            toolStrip2.Font = fonts[0];
            toolStripSplitButtonCompare.Font = fonts[1];
            toolStripLabelResult.Font = fonts[2];
            toolStripLabelZoom.Font = fonts[3];
            mainToolStripFonts = fonts;
        }

        private void DisposeMainToolStripFonts()
        {
            if (mainToolStripFonts != null)
            {
                foreach (Font font in mainToolStripFonts)
                {
                    font.Dispose();
                }
            }
        }

        private void RefreshLanguage()
        {
            // Changing combo-box labels must not invoke a comparison or replace its selection.
            updatingLanguage = true;
            try
            {
                toolStripComboBoxDiffType.Items[0] = UiLanguages.Text("Main.CharacterMode", defaultDiffTypeItems[0].ToString());
                toolStripComboBoxDiffType.Items[1] = UiLanguages.Text("Main.SemanticMode", defaultDiffTypeItems[1].ToString());
                pdfPanel1.toolStripButtonNextPage.ToolTipText = UiLanguages.Format("Panel.NextPageShortcut", "Next Page / {0}", "Ctrl + RIGHT_ARROW");
                pdfPanel1.toolStripButtonPrevPage.ToolTipText = UiLanguages.Format("Panel.PreviousPageShortcut", "Prev Page / {0}", "Ctrl + LEFT_ARROW");
                pdfPanel2.toolStripButtonNextPage.ToolTipText = UiLanguages.Format("Panel.NextPageShortcut", "Next Page / {0}", "Alt + RIGHT_ARROW");
                pdfPanel2.toolStripButtonPrevPage.ToolTipText = UiLanguages.Format("Panel.PreviousPageShortcut", "Prev Page / {0}", "Alt + LEFT_ARROW");
                UpdateComparisonModeText();
                UpdateJumpTexts();
            }
            finally { updatingLanguage = false; }
        }

        private void UpdateComparisonModeText()
        {
            switch (comparisonMode)
            {
                case ComparisonMode.Page:
                    toolStripSplitButtonCompare.Text = pageToolStripMenuItem.Text;
                    toolStripSplitButtonCompare.ToolTipText = pageToolStripMenuItem.ToolTipText;
                    break;
                case ComparisonMode.Bookmark:
                    toolStripSplitButtonCompare.Text = bookmarkToolStripMenuItem.Text;
                    toolStripSplitButtonCompare.ToolTipText = bookmarkToolStripMenuItem.ToolTipText;
                    break;
                case ComparisonMode.Document:
                    toolStripSplitButtonCompare.Text = bookToolStripMenuItem.Text;
                    toolStripSplitButtonCompare.ToolTipText = bookToolStripMenuItem.ToolTipText;
                    break;
            }
        }

        private void UpdateJumpTexts()
        {
            bool pages = toolStripButtonJumpScopePage.Available;
            string previousKey = pages ? "Main.JumpPreviousPage" : "Main.JumpPreviousDifference";
            string nextKey = pages ? "Main.JumpNextPage" : "Main.JumpNextDifference";
            toolStripButtonPrevDiff.Text = UiLanguages.Text(previousKey, pages ? "Jump to Previous Page" : defaultJumpTexts[0]);
            toolStripButtonNextDiff.Text = UiLanguages.Text(nextKey, pages ? "Jump to Next Page" : defaultJumpTexts[1]);
            previousDifferenceToolStripMenuItem.Text = UiLanguages.Text(previousKey, pages ? "Jump to Previous Page" : defaultJumpTexts[2]);
            nextDifferenceToolStripMenuItem.Text = UiLanguages.Text(nextKey, pages ? "Jump to Next Page" : defaultJumpTexts[3]);
            UpdateJumpShortcutToolTips();
        }

        public async Task OpenFilesAsync(String[] files)
        {
            var documents = await Task.WhenAll(
                pdfPanel1.TryOpenFileAsync(files[0]),
                pdfPanel2.TryOpenFileAsync(files[1]));

            // Record the pair only after both requested files are displayed.
            if (documents[0] != null && documents[1] != null &&
                ReferenceEquals(pdfPanel1.pdfViewer.Document, documents[0]) &&
                ReferenceEquals(pdfPanel2.pdfViewer.Document, documents[1]))
            {
                RecordRecentComparison();
            }
        }

        protected override bool ProcessCmdKey(ref Message msg, Keys keyData)
        {
            if (keyData == (Keys.Control | Keys.L))
            {
                ActivePdfPanel.FocusAddress();
                return true;
            }

            bool next = keyData == Keys.F8 || keyData == Keys.N;
            bool previous = keyData == (Keys.Shift | Keys.F8) || keyData == Keys.P;
            if (next || previous)
            {
                Control target = Control.FromChildHandle(msg.HWnd);
                bool pdfView = target == pdfPanel1.pdfViewer.Renderer ||
                    target == pdfPanel2.pdfViewer.Renderer;
                bool functionKey = (keyData & Keys.KeyCode) == Keys.F8;
                if ((functionKey || pdfView) && !IsJumpShortcutInput(target))
                {
                    (next ? toolStripButtonNextDiff : toolStripButtonPrevDiff).PerformClick();
                    return true;
                }
            }

            return base.ProcessCmdKey(ref msg, keyData);
        }

        private static bool IsJumpShortcutInput(Control control)
        {
            // Preserve text entry, list selection and IME conversion in input controls.
            for (; control != null; control = control.Parent)
            {
                if (control is TextBoxBase || control is ComboBox || control is UpDownBase)
                {
                    return true;
                }
            }
            return false;
        }

        protected override bool ProcessDialogKey(Keys keyData)
        {
            switch (keyData)
            {
                case Keys.Left:
                    toolStripButtonPrevPages.PerformClick();
                    return true;
                case Keys.Right:
                    toolStripButtonNextPages.PerformClick();
                    return true;
                case Keys.Space:
                    toolStripSplitButtonCompare.PerformButtonClick();
                    return true;

                case Keys.Control | Keys.Left:
                    pdfPanel1.toolStripButtonPrevPage.PerformClick();
                    return true;
                case Keys.Control | Keys.Right:
                    pdfPanel1.toolStripButtonNextPage.PerformClick();
                    return true;
                case Keys.Alt | Keys.Left:
                    pdfPanel2.toolStripButtonPrevPage.PerformClick();
                    return true;
                case Keys.Alt | Keys.Right:
                    pdfPanel2.toolStripButtonNextPage.PerformClick();
                    return true;
            }

            return base.ProcessDialogKey(keyData);
        }

        private void FormMain_KeyDown(object sender, KeyEventArgs e)
        {
            switch (e.KeyData)
            {
                case Keys.Left:
                    toolStripButtonPrevPages.PerformClick();
                    break;
                case Keys.Right:
                    toolStripButtonNextPages.PerformClick();
                    break;

                case Keys.Control | Keys.Left:
                    pdfPanel1.toolStripButtonPrevPage.PerformClick();
                    break;
                case Keys.Control | Keys.Right:
                    pdfPanel1.toolStripButtonNextPage.PerformClick();
                    break;
                case Keys.Alt | Keys.Left:
                    pdfPanel2.toolStripButtonPrevPage.PerformClick();
                    break;
                case Keys.Alt | Keys.Right:
                    pdfPanel2.toolStripButtonNextPage.PerformClick();
                    break;
            }
        }

        private void FormMain_Shown(object sender, EventArgs e)
        {
            // Reload options
            formOptions = new FormOptions();
            styleFlags = formOptions.StyleFlags;
            ApplyBoundsRotationFallback(formOptions.BoundsRotationFallback);
            SetIgnoreStrings();

            // Initialize the page pair list.
            pagePairList = new PagePairList();

            // Start cyclic timer.
            timerCyclic.Enabled = true;

            // First, the text mode.
            toolStripButtonTextmode.PerformClick();
            // First, one page fits.
            toolStripButtonFitOnePage.PerformClick();
            PdfPanelAutoSize();
        }

        private void Panel1_SizeChanged(object sender, EventArgs e)
        {
            PdfPanelAutoSize();
        }

        private void PdfPanelAutoSize()
        {
            pdfPanel1.Left = 0 + pdfPanel1.Margin.Left;
            pdfPanel1.Width = panelBoth.Width / 2 - pdfPanel1.Margin.Horizontal;

            pdfPanel2.Left = panelBoth.Width / 2 + pdfPanel2.Margin.Left;
            pdfPanel2.Width = panelBoth.Width / 2 - pdfPanel2.Margin.Horizontal;
        }

        private void TimerButton_Tick(object sender, EventArgs e)
        {
            timerButton.Interval = 100;

            if (zoomOut)
            {
                ZoomOut();
            }

            if (zoomIn)
            {
                ZoomIn();
            }
        }

        private void timerCyclic_Tick(object sender, EventArgs e)
        {
            if (pdfPanel1.pdfViewer.Renderer.FlashTextAlpha > 0)
            {
                pdfPanel1.pdfViewer.Renderer.CalcFlashTextAlpha();
                pdfPanel2.pdfViewer.Renderer.CalcFlashTextAlpha();
            }

            if (blinkingMarker)
            {
                if (stopwatchBlinking.ElapsedMilliseconds >= blinkIntervalMS)
                {
                    stopwatchBlinking.Restart();
                    timerMarker_Tick();
                }
            }
        }


        private void ButtonBookmark_Click(object sender, EventArgs e)
        {
            pdfPanel1.ToggleBookmarks();
            pdfPanel2.ToggleBookmarks();
        }

        private void ButtonRotateLeft_Click(object sender, EventArgs e)
        {
            rotation--;
            if (rotation < PdfRotation.Rotate0)
            {
                rotation = PdfRotation.Rotate270;
            }

            pdfPanel1.Rotate(rotation);
            pdfPanel2.Rotate(rotation);
        }

        private void ButtonRotateRight_Click(object sender, EventArgs e)
        {
            rotation++;
            if (rotation > PdfRotation.Rotate270)
            {
                rotation = PdfRotation.Rotate0;
            }

            pdfPanel1.Rotate(rotation);
            pdfPanel2.Rotate(rotation);
        }

        private void ExitToolStripMenuItem_Click(object sender, EventArgs e)
        {
            Application.Exit();
        }

        private void CopyToolStripMenuItem_Click(object sender, EventArgs e)
        {
            // Copy SelectedText of focused pdfPanel.
            // Tag is set when just focused on pdfPanel.
            DataObject data = new DataObject();

            if ((string)Tag == "pdfPanel1")
            {
                var text = pdfPanel1.pdfViewer.Renderer.SelectedText;
                if (text?.Length > 0)
                {
                    data.SetData(DataFormats.Text, text);
                }

                if (pdfPanel1.toolStripTextBoxFile.Focused)
                {
                    var text2 = pdfPanel1.toolStripTextBoxFile.SelectedText;
                    if (text2?.Length > 0)
                    {
                        data.SetData(DataFormats.Text, text2);
                        Clipboard.SetDataObject(data, true);
                        return;
                    }
                }

                if (pdfPanel1.toolStripTextBoxPageInput.Focused)
                {
                    var text3 = pdfPanel1.toolStripTextBoxPageInput.SelectedText;
                    if (text3?.Length > 0)
                    {
                        data.SetData(DataFormats.Text, text3);
                        Clipboard.SetDataObject(data, true);
                        return;
                    }
                }
            }

            if ((string)Tag == "pdfPanel2")
            {
                var text = pdfPanel2.pdfViewer.Renderer.SelectedText;
                if (text?.Length > 0)
                {
                    data.SetData(DataFormats.Text, text);
                }

                if (pdfPanel2.toolStripTextBoxFile.Focused)
                {
                    var text2 = pdfPanel2.toolStripTextBoxFile.SelectedText;
                    if (text2?.Length > 0)
                    {
                        data.SetData(DataFormats.Text, text2);
                        Clipboard.SetDataObject(data, true);
                        return;
                    }
                }

                if (pdfPanel2.toolStripTextBoxPageInput.Focused)
                {
                    var text3 = pdfPanel2.toolStripTextBoxPageInput.SelectedText;
                    if (text3?.Length > 0)
                    {
                        data.SetData(DataFormats.Text, text3);
                        Clipboard.SetDataObject(data, true);
                        return;
                    }
                }
            }

            // At the same time, copy the comparison image.
            if ((pdfPanel1.pdfViewer.Document != null) || (pdfPanel2.pdfViewer.Document != null))
            {
                Bitmap bitmap = new Bitmap(panelBoth.ClientSize.Width, panelBoth.ClientSize.Height);
                panelBoth.DrawToBitmap(bitmap, new Rectangle(0, 0, bitmap.Width, bitmap.Height));
                reduceColor = Properties.Settings.Default.EnableColorReductionCopy;
                if (reduceColor)
                {
                    int finalCol = (int)Properties.Settings.Default["ReduceFinalColor"];
                    int fixedCol = (int)Properties.Settings.Default["ReduceFixedColor"];
                    ImageProcess imgp = new ImageProcess(finalCol, fixedCol);
                    imgp.CountColors(bitmap);
                    imgp.Quantize256(bitmap, false);
                    //imgp.CountColors(bitmap);
                }
                data.SetData(DataFormats.Bitmap, bitmap);
            }

            Clipboard.SetDataObject(data, true);
        }

        private void CopyFile1ToolStripMenuItem_Click(object sender, EventArgs e)
        {
            if (pdfPanel1.pdfViewer.Document != null)
            {
                Bitmap bitmap = new Bitmap(pdfPanel1.ClientSize.Width, pdfPanel1.ClientSize.Height);
                pdfPanel1.DrawToBitmap(bitmap, new Rectangle(0, 0, bitmap.Width, bitmap.Height));
                reduceColor = Properties.Settings.Default.EnableColorReductionCopy;
                if (reduceColor)
                {
                    int finalCol = (int)Properties.Settings.Default["ReduceFinalColor"];
                    int fixedCol = (int)Properties.Settings.Default["ReduceFixedColor"];
                    ImageProcess imgp = new ImageProcess(finalCol, fixedCol);
                    imgp.CountColors(bitmap);
                    imgp.Quantize256(bitmap, false);
                    //imgp.CountColors(bitmap);
                }
                Clipboard.SetImage(bitmap);
            }
        }

        private void CopyFile2ToolStripMenuItem_Click(object sender, EventArgs e)
        {
            if (pdfPanel2.pdfViewer.Document != null)
            {
                Bitmap bitmap = new Bitmap(pdfPanel2.ClientSize.Width, pdfPanel2.ClientSize.Height);
                pdfPanel2.DrawToBitmap(bitmap, new Rectangle(0, 0, bitmap.Width, bitmap.Height));
                reduceColor = Properties.Settings.Default.EnableColorReductionCopy;
                if (reduceColor)
                {
                    int finalCol = (int)Properties.Settings.Default["ReduceFinalColor"];
                    int fixedCol = (int)Properties.Settings.Default["ReduceFixedColor"];
                    ImageProcess imgp = new ImageProcess(finalCol, fixedCol);
                    imgp.CountColors(bitmap);
                    imgp.Quantize256(bitmap, false);
                    //imgp.CountColors(bitmap);
                }
                Clipboard.SetImage(bitmap);
            }
        }

        private void CopyBookmarks1ToolStripMenuItem_Click(object sender, EventArgs e)
        {
            string text = pdfPanel1.GetBookmarksText();
            if (text != null)
            {
                Clipboard.SetText(text);
            }
        }

        private void CopyBookmarks2ToolStripMenuItem_Click(object sender, EventArgs e)
        {
            string text = pdfPanel2.GetBookmarksText();
            if (text != null)
            {
                Clipboard.SetText(text);
            }
        }

        private void optionsToolStripMenuItem_Click(object sender, EventArgs e)
        {
            // Keep each view's current choice so canceling only reverses the preview.
            var boundsFallback1 = pdfPanel1.pdfViewer.Renderer.BoundsRotationFallback;
            var boundsFallback2 = pdfPanel2.pdfViewer.Renderer.BoundsRotationFallback;
            formOptions.StartPosition = FormStartPosition.CenterParent;
            var result = formOptions.ShowDialog(this);
            if (result == DialogResult.OK)
            {
                styleFlags = formOptions.StyleFlags;
                ApplyBoundsRotationFallback(formOptions.BoundsRotationFallback);
                SetIgnoreStrings();
            }
            else
            {
                pdfPanel1.pdfViewer.Renderer.BoundsRotationFallback = boundsFallback1;
                pdfPanel2.pdfViewer.Renderer.BoundsRotationFallback = boundsFallback2;
            }

            // Revert to the correct setting after previewing in the options form.
            SwitchBlinkMarker(Properties.Settings.Default.UseBlinkingDiffMarker);
        }

        internal void ApplyBoundsRotationFallback(PdfBoundsRotationFallback fallback)
        {
            pdfPanel1.pdfViewer.Renderer.BoundsRotationFallback = fallback;
            pdfPanel2.pdfViewer.Renderer.BoundsRotationFallback = fallback;
        }

        private PdfPanel ActivePdfPanel => Tag as string == "pdfPanel2" ? pdfPanel2 : pdfPanel1;

        private async void OpenToolStripMenuItem_Click(object sender, EventArgs e)
        {
            string leftPath;
            string rightPath;

            // Collect the paths first and open the left PDF alone if the right picker returns no file.
            try
            {
                leftPath = SelectPdfForOpen(pdfPanel1, UiLanguages.Text("Main.OpenLeftPdf", "Open PDF for the left pane"));
                if (leftPath == null)
                {
                    return;
                }

                rightPath = SelectPdfForOpen(pdfPanel2, UiLanguages.Text("Main.OpenRightPdf", "Open PDF for the right pane"));
                if (rightPath == null)
                {
                    await pdfPanel1.OpenFileAsync(leftPath);
                    return;
                }
            }
            catch (COMException ex)
            {
                MessageBox.Show(this, ex.Message, UiLanguages.Text("Common.Error", "Error"),
                    MessageBoxButtons.OK, MessageBoxIcon.Error);
                return;
            }

            await OpenFilesAsync(new[] { leftPath, rightPath });
        }

        private string SelectPdfForOpen(PdfPanel panel, string title)
        {
            var selection = panel.SelectLocalPdf(title);
            if (selection.Address != null)
            {
                MessageBox.Show(this, UiLanguages.Text("Main.OpenLocalFilesOnly",
                    "Select two local PDFs. To open a URL, enter it in a pane's address field and press Enter."),
                    title, MessageBoxButtons.OK, MessageBoxIcon.Information);
            }
            return selection.FileName;
        }

        private void usageToolStripMenuItem_Click(object sender, EventArgs e)
        {
            using (FormUsage form = new FormUsage())
            {
                form.ShowDialog(this);
            }
        }

        private void outputDebugLogToolStripMenuItem_Click(object sender, EventArgs e)
        {
            OutputDebugLog();
        }

        private void AboutPDFCompToolStripMenuItem_Click(object sender, EventArgs e)
        {
            using (FormAbout form = new FormAbout())
            {
                form.ShowDialog(this);
            }
        }

        private void ComparePageToolStripMenuItem_Click(object sender, EventArgs e)
        {
            ComparePage();
        }

        private void compareBookmarkToolStripMenuItem_Click(object sender, EventArgs e)
        {
            CompareBookmark();
        }

        private void compareDocumentToolStripMenuItem_Click(object sender, EventArgs e)
        {
            CompareDocument();
        }

        private void ClearMarker1ToolStripMenuItem_Click(object sender, EventArgs e)
        {
            pdfPanel1.ClearDiffMarker(pdfPanel1.pdfViewer.Renderer.ComparisonPage, true);
        }

        private void ClearMarker2ToolStripMenuItem_Click(object sender, EventArgs e)
        {
            pdfPanel2.ClearDiffMarker(pdfPanel2.pdfViewer.Renderer.ComparisonPage, true);
        }

        private void clearBook1MarkerToolStripMenuItem_Click(object sender, EventArgs e)
        {
            // The data couldn’t be merged, so...
            // Clear PdfPanel’s page comparison data and MainForm’s PagePairList.
            pdfPanel1.ClearAllDiffMarker();
            PagePairClearAll();
        }

        private void clearBook2MarkerToolStripMenuItem_Click(object sender, EventArgs e)
        {
            // The data couldn’t be merged, so...
            // Clear PdfPanel’s page comparison data and MainForm’s PagePairList.
            pdfPanel2.ClearAllDiffMarker();
            PagePairClearAll();
        }

        private void FindToolStripMenuItem_Click(object sender, EventArgs e)
        {
            if (formFind == null)
            {
                formFind = new FormFind(startupDpi);
                formFind._pdfPanel1 = pdfPanel1;
                formFind._pdfPanel2 = pdfPanel2;
                formFind.StartPosition = FormStartPosition.Manual;
                formFind.Location = Location + formFind.Size;
            }
            formFind.Hide();
            formFind.Show(this);
        }

        private void FindDiffByMode()
        {
            Console.WriteLine("Find diff Button click!");

            JumpByMode(true);
        }

        private void PrevDiffByMode()
        {
            Console.WriteLine("Prev diff Button click!");

            JumpByMode(false);
        }

        private void FormMain_FormClosed(object sender, FormClosedEventArgs e)
        {
            Properties.Settings.Default.Save(); // Saves settings in application configuration file.
        }

        private void toolStripButtonBookmarks_Click(object sender, EventArgs e)
        {
            pdfPanel1.ToggleBookmarks();
            pdfPanel2.ToggleBookmarks();
        }

        public void PanelBookmarkClosed(object sender)
        {
        	// When you press the close button on a bookmark,
        	// the other bookmark will also be closed.
            if (sender == pdfPanel1)
            {
                pdfPanel2.SetShowBookmarks(false);
            }

            if (sender == pdfPanel2)
            {
                pdfPanel1.SetShowBookmarks(false);
            }
        }

        private void toolStripButtonNextPages_Click(object sender, EventArgs e)
        {
            pdfPanel1.NextPage();
            pdfPanel2.NextPage();
        }

        private void toolStripButtonPrevPages_Click(object sender, EventArgs e)
        {
            pdfPanel1.PrevPage();
            pdfPanel2.PrevPage();
        }

        private void toolStripButtonPanel1Prev_Click(object sender, EventArgs e)
        {
            pdfPanel1.PrevPage();
        }

        private void toolStripButtonPanel1Next_Click(object sender, EventArgs e)
        {
            pdfPanel1.NextPage();
        }

        private void toolStripButtonPanel2Prev_Click(object sender, EventArgs e)
        {
            pdfPanel2.PrevPage();
        }

        private void toolStripButtonPanel2Next_Click(object sender, EventArgs e)
        {
            pdfPanel2.NextPage();
        }

        private void toolStripButtonRotateAnticlockwise_Click(object sender, EventArgs e)
        {
            rotation--;
            if (rotation < PdfRotation.Rotate0)
            {
                rotation = PdfRotation.Rotate270;
            }

            pdfPanel1.Rotate(rotation);
            pdfPanel2.Rotate(rotation);
        }

        private void toolStripButtonRotateClockwise_Click(object sender, EventArgs e)
        {
            rotation++;
            if (rotation > PdfRotation.Rotate270)
            {
                rotation = PdfRotation.Rotate0;
            }

            pdfPanel1.Rotate(rotation);
            pdfPanel2.Rotate(rotation);
        }

        private void toolStripButtonHandmode_Click(object sender, EventArgs e)
        {
            // like RadioButton
            toolStripButtonHandmode.BackColor = SystemColors.GradientActiveCaption;
            toolStripButtonTextmode.BackColor = SystemColors.Control;
            toolStripButtonBoundsmode.BackColor = SystemColors.Control;

            pdfPanel1.pdfViewer.Renderer.CursorMode = PdfCursorMode.Pan;
            pdfPanel2.pdfViewer.Renderer.CursorMode = PdfCursorMode.Pan;
            pdfPanel1.pdfViewer.Renderer.MouseWheelMode = MouseWheelMode.PanAndZoom;
            pdfPanel2.pdfViewer.Renderer.MouseWheelMode = MouseWheelMode.PanAndZoom;
        }

        private void toolStripButtonTextmode_Click(object sender, EventArgs e)
        {
            // like RadioButton
            toolStripButtonHandmode.BackColor = SystemColors.Control;
            toolStripButtonTextmode.BackColor = SystemColors.GradientActiveCaption;
            toolStripButtonBoundsmode.BackColor = SystemColors.Control;

            pdfPanel1.pdfViewer.Renderer.CursorMode = PdfCursorMode.TextSelection;
            pdfPanel2.pdfViewer.Renderer.CursorMode = PdfCursorMode.TextSelection;
            pdfPanel1.pdfViewer.Renderer.MouseWheelMode = MouseWheelMode.PanAndZoom;
            pdfPanel2.pdfViewer.Renderer.MouseWheelMode = MouseWheelMode.PanAndZoom;
        }

        private void toolStripButtonBoundsmode_Click(object sender, EventArgs e)
        {
            // like RadioButton
            toolStripButtonHandmode.BackColor = SystemColors.Control;
            toolStripButtonTextmode.BackColor = SystemColors.Control;
            toolStripButtonBoundsmode.BackColor = SystemColors.GradientActiveCaption;

            pdfPanel1.pdfViewer.Renderer.CursorMode = PdfCursorMode.Bounds;
            pdfPanel2.pdfViewer.Renderer.CursorMode = PdfCursorMode.Bounds;
            pdfPanel1.pdfViewer.Renderer.MouseWheelMode = MouseWheelMode.PanAndZoom;
            pdfPanel2.pdfViewer.Renderer.MouseWheelMode = MouseWheelMode.PanAndZoom;
        }

        private void toolStripTrackBarZoom_ValueChanged(object sender, EventArgs e)
        {
            zoom = GetZoomFromTBValue(toolStripTrackBarZoom.Value);

            toolStripLabelZoom.Text = String.Format("{0} %", zoom * 100);

            // If holdZoom=true, adjusting the trackbar will not change the zoom level.
            if (!holdZoom)
            {
                pdfPanel1.SetZoom(zoom);
                pdfPanel2.SetZoom(zoom);
            }
        }

        private double GetZoomFromTBValue(int value)
        {
            if (value >= 0)
            {
                // Zoom in (1.0 - 9.0x)
                if (value <= 10)
                {
                    zoom = 1.0 + value * ZoomInScale;
                }
                else if (value <= 20)
                {
                    zoom = 2.0 + (value - 10) * ZoomInScale * 2;
                }
                else
                {
                    zoom = 4.0 + (value - 20) * ZoomInScale * 5;
                }
            }
            else
            {
                // Zoom out (1.0 - 0.01x)
                if (value >= -4)
                {
                    zoom = 1.0 + value * ZoomOutScale * 5;
                }
                else if (value >= -22)
                {
                    zoom = 0.8 + (value + 4) * ZoomOutScale * 3;
                }
                else
                {
                    zoom = 0.26 + (value + 22) * ZoomOutScale * 2;
                }
            }

            return zoom;
        }

        private int GetTBValueFromZoom(double inZoom)
        {
            int value = 0;

            if (inZoom >= 1.0)
            {
                // Zoom in (1.0 - 9.0x)
                if (inZoom <= 2.0)
                {
                    value = (int)Math.Round(0 + (inZoom - 1.0) / (ZoomInScale));
                }
                else if (inZoom <= 4.0)
                {
                    value = (int)Math.Round(10 + (inZoom - 2.0) / (ZoomInScale * 2));
                }
                else
                {
                    value = (int)Math.Round(20 + (inZoom - 4.0) / (ZoomInScale * 5));
                }
            }
            else
            {
                // Zoom out (1.0 - 0.01x)
                if (inZoom >= 0.8)
                {
                    value = (int)Math.Round(0 + (inZoom - 1.0) / (ZoomOutScale * 5));
                }
                else if (inZoom >= 0.26)
                {
                    value = (int)Math.Round(-4 + (inZoom - 0.8) / (ZoomOutScale * 3));
                }
                else
                {
                    value = (int)Math.Round(-22 + (inZoom - 0.26) / (ZoomOutScale * 2));
                }
            }
            return value;
        }

        public void AdjustTrackBarZoom(double inZoom)
        {
            // Adjusting the trackbar value when wheel zoomed in the PdfPanel.
            int value = GetTBValueFromZoom(inZoom);

            holdZoom = true;
            toolStripTrackBarZoom.Value = value;
            holdZoom = false;
        }

        private void ZoomIn()
        {
            if (toolStripTrackBarZoom.Value < toolStripTrackBarZoom.Maximum)
            {
                toolStripTrackBarZoom.Value++;
            }
        }

        private void ZoomOut()
        {
            if (toolStripTrackBarZoom.Value > toolStripTrackBarZoom.Minimum)
            {
                toolStripTrackBarZoom.Value--;
            }
        }

        private void toolStripButtonZoomIn_MouseDown(object sender, MouseEventArgs e)
        {
            ZoomIn();
            zoomIn = true;
            timerButton.Interval = 250;
            timerButton.Enabled = true;
        }

        private void toolStripButtonZoomIn_MouseUp(object sender, MouseEventArgs e)
        {
            zoomIn = false;
            timerButton.Enabled = false;
        }

        private void toolStripButtonZoomIn_MouseLeave(object sender, EventArgs e)
        {
            // Stop zooming when the mouse leaves the button.
            // Because the mouse-up event does not occur.
            zoomIn = false;
            timerButton.Enabled = false;
        }

        private void toolStripButtonZoomOut_MouseDown(object sender, MouseEventArgs e)
        {
            ZoomOut();
            zoomOut = true;
            timerButton.Interval = 250;
            timerButton.Enabled = true;
        }

        private void toolStripButtonZoomOut_MouseUp(object sender, MouseEventArgs e)
        {
            zoomOut = false;
            timerButton.Enabled = false;
        }

        private void toolStripButtonZoomOut_MouseLeave(object sender, EventArgs e)
        {
            // Stop zooming when the mouse leaves the button.
            // Because the mouse-up event does not occur.
            zoomOut = false;
            timerButton.Enabled = false;
        }

        private void toolStripButtonPrevDiff_Click(object sender, EventArgs e)
        {
			PrevDiffByMode();
        }

        private void toolStripButtonNextDiff_Click(object sender, EventArgs e)
        {
			FindDiffByMode();
        }

        private void toolStripButtonFitOnePage_Click(object sender, EventArgs e)
        {
            // like RadioButton
            toolStripButtonFitOnePage.BackColor = SystemColors.GradientActiveCaption;
            toolStripButtonFitWidth.BackColor = SystemColors.Control;

            // zoom 100 %
            toolStripTrackBarZoom.Value = 0;

            pdfPanel1.FitBest();
            pdfPanel2.FitBest();
        }

        private void toolStripButtonFitWidth_Click(object sender, EventArgs e)
        {
            // like RadioButton
            toolStripButtonFitOnePage.BackColor = SystemColors.Control;
            toolStripButtonFitWidth.BackColor = SystemColors.GradientActiveCaption;

            // zoom 100 %
            toolStripTrackBarZoom.Value = 0;

            pdfPanel1.FitWidth();
            pdfPanel2.FitWidth();
        }

        private void toolStripComboBox1_SelectedIndexChanged(object sender, EventArgs e)
        {
            if (updatingLanguage)
            {
                return;
            }
            toolStripSplitButtonCompare.PerformClick();
        }

        private void toolStripSplitButtonCompare_ButtonClick(object sender, EventArgs e)
        {
            CompareByMode();
        }

        private void CompareByMode()
        {
            switch (comparisonMode)
            {
                case ComparisonMode.Page:
                    ComparePage(); break;
                case ComparisonMode.Bookmark:
                    CompareBookmark(); break;
                case ComparisonMode.Document:
                    CompareDocument(); break;
            }
        }

        private void pageToolStripMenuItem_Click(object sender, EventArgs e)
        {
            comparisonMode = ComparisonMode.Page;
            UpdateComparisonModeText();
        }

        private void bookmarkToolStripMenuItem_Click(object sender, EventArgs e)
        {
            comparisonMode = ComparisonMode.Bookmark;
            UpdateComparisonModeText();
        }
        
        private void bookToolStripMenuItem_Click(object sender, EventArgs e)
        {
            comparisonMode = ComparisonMode.Document;
            UpdateComparisonModeText();
        }

        private void toolStripButtonJumpScopeDiff_Click(object sender, EventArgs e)
        {
            // Switched from Diff mode to Page mode.
            SwitchJumpScopeToPageMode();
        }
        private void toolStripButtonJumpScopePage_Click(object sender, EventArgs e)
        {
            // Switched from Page mode to Diff mode.
            SwitchJumpScopeToDiffMode();
        }

        private void SwitchJumpScopeToPageMode()
        {
            toolStripButtonJumpScopeDiff.Visible = false;
            toolStripButtonJumpScopePage.Visible = true;
            UpdateJumpTexts();
        }

        private void SwitchJumpScopeToDiffMode()
        {
            toolStripButtonJumpScopeDiff.Visible = true;
            toolStripButtonJumpScopePage.Visible = false;
            UpdateJumpTexts();
        }

        private void UpdateJumpShortcutToolTips()
        {
            toolStripButtonPrevDiff.ToolTipText = toolStripButtonPrevDiff.Text + "\nShift+F8 / P";
            toolStripButtonNextDiff.ToolTipText = toolStripButtonNextDiff.Text + "\nF8 / N";
        }

        private void toolStripButtonStaticMarker_Click(object sender, EventArgs e)
        {
            SwitchBlinkMarker(true);
        }

        private void toolStripButtonBlinkMarker_Click(object sender, EventArgs e)
        {
            SwitchBlinkMarker(false);
        }

        private void SwitchBlinkMarker(bool isBlinking)
        {
            // Start Blinking Marker when necessary
            ResetBlinkingMarkerTiming(isBlinking);

            // Save Blinking Marker property
            Properties.Settings.Default.UseBlinkingDiffMarker = isBlinking;
            Properties.Settings.Default.Save();
        }

        private void ResetBlinkingMarkerTiming(bool isBlinking)
        {
            if (isBlinking)
            {
                // Blinking Marker
                toolStripButtonBlinkMarker.Visible = true;
                toolStripButtonStaticMarker.Visible = false;
                StartMarkerFlashing(Properties.Settings.Default.BlinkingPeriodMS);
            }
            else
            {
                // Static Marker
                toolStripButtonBlinkMarker.Visible = false;
                toolStripButtonStaticMarker.Visible = true;
                StopMarkerFlashing();
            }
        }

        public void StartMarkerFlashing(int intervalMs)
        {
            pdfPanel1.pdfViewer.Renderer.SetMarkerVisible(true);
            pdfPanel2.pdfViewer.Renderer.SetMarkerVisible(true);
            blinkIntervalMS = intervalMs / 2;
            stopwatchBlinking.Restart();
            blinkingMarker = true;
        }

        public void StopMarkerFlashing()
        {
            blinkIntervalMS = 0;
            blinkingMarker = false;
            pdfPanel1.pdfViewer.Renderer.SetMarkerVisible(true);
            pdfPanel2.pdfViewer.Renderer.SetMarkerVisible(true);
        }

        private void timerMarker_Tick()
        {
            pdfPanel1.pdfViewer.Renderer.ToggleMarkerVisible();
            pdfPanel2.pdfViewer.Renderer.ToggleMarkerVisible();
        }

    }

    internal sealed class DpiIcon : IDisposable
    {
        private readonly Image normalImage;
        private readonly Image highDpiImage;
        private readonly Action<Image> assign;
        private Bitmap resizedImage;
        private int currentSize;

        internal DpiIcon(string resourceName, Image normalImage, Action<Image> assign)
        {
            this.normalImage = normalImage;
            this.assign = assign;
            highDpiImage = (Image)Properties.Resources.ResourceManager.GetObject(resourceName + "HighDpiImage");
        }

        // Use an exact-size resource when available and own only the generated intermediate bitmap.
        internal void Update(int size, bool scaleImage = true)
        {
            if (currentSize == size)
            {
                return;
            }

            Image source = size > normalImage.Width ? highDpiImage ?? normalImage : normalImage;
            Bitmap next = scaleImage && source.Width != size ? new Bitmap(source, size, size) : null;
            assign(next ?? source);
            Dispose();
            resizedImage = next;
            currentSize = size;
        }

        internal static void Bind(UserControl owner, Action apply, params DpiIcon[] icons)
        {
            owner.HandleCreated += (sender, e) => apply();
            owner.Load += (sender, e) => owner.BeginInvoke(apply);

            owner.Disposed += (sender, e) =>
            {
                foreach (DpiIcon icon in icons)
                {
                    icon.Dispose();
                }
            };
        }

        public void Dispose()
        {
            resizedImage?.Dispose();
            resizedImage = null;
        }
    }

}
