using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Drawing;
using System.Data;
using System.Globalization;
using System.Linq;
using System.Text;
using System.Runtime.InteropServices;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Forms;
using System.Diagnostics;
using PdfiumViewer;
using System.Runtime.CompilerServices;

namespace PDFComp
{
    public partial class PdfPanel : UserControl, IMessageFilter
    {
        readonly int pagesPerTick = 10;
        private double _zoom = 1.0;
        private PdfRotation _rotation = PdfRotation.Rotate0;
        private PdfPoint _contextMenuPosition;
        private PdfSearchManager _searchManager;
        private Uri _documentUri;
        private enum SourceState { Idle, Loading, Failed }
        private string _openedSource;
        private string _lastLocalFile;
        private string _sourceError;
        private bool _sourceErrorDismissed;
        private SourceState _sourceState;
        private int _sourceEditVersion;
        private bool _updatingSourceText;
        private CancellationTokenSource _openCancellation;

        private int _pageReading;
        private bool _mouseDrag = false;
        private PdfPoint _mouseDown;
        private PdfPoint _mouseUp;
        private Dictionary<(int page, int index), PdfTextStyle> _textStyleCache = null;  // Cache for text styles

        enum PdfMarkerTag {
            Search,
            Diff
        };

        /// <summary>
        /// Data class for text enclosed in bounds.
        /// </summary>
        public class PageTextData
        {
            // Page with Text
            public int Page { get; }
            // Text enclosed in bounds
            public string Text { get; }
            // Array to hold the position of each character in the text on the page
            private int[] PagePos { get; }                      // Set to null if PagePos conversion is not needed.

            // Constructor
            public PageTextData(int page, string text, int[] pagePos)
            {
                Page = page;
                Text = text;
                PagePos = pagePos;
            }

            // Get position of characters on the page.
            public int GetPagePos(int textIndex)
            {
                if (PagePos == null)
                {
                    // If PagePos is null, the selection is the entire page, so return it as is.
                    return textIndex;
                }
                return PagePos[textIndex];
            }
        }

        /// <summary>
        /// List class for text enclosed in bounds.
        /// Add one page of text at a time.
        /// </summary>
        public class PageTextList
        {
            private List<PageTextData> _pageTextList;
            private int _textLength;

            public IReadOnlyList<PageTextData> Pages => _pageTextList.AsReadOnly();
            public int TextLength => _textLength;

            // All text enclosed in bounds
            public string Text
            {
                get
                {
                    return GetText();
                }
            }

            public int LastPage
            {
                get
                {
                    if (_pageTextList == null || _pageTextList.Count == 0)
                    {
                        return -1;
                    }

                    return _pageTextList[_pageTextList.Count - 1].Page;
                }
            }

            // Constructor
            public PageTextList()
            {
                _pageTextList = new List<PageTextData>();
            }

            // Constructor
            public PageTextList(PageTextData pageTextData)
            {
                _pageTextList = new List<PageTextData>
                {
                    pageTextData
                };
                _textLength = pageTextData.Text.Length;
            }

            // Add one page of text data at a time.
            public void Add(PageTextData pageTextData)
            {
                _textLength = checked(_textLength + pageTextData.Text.Length);
                _pageTextList.Add(pageTextData);
            }

            /// <summary>
            /// Get the text of the entire PageTextList.
            /// </summary>
            /// <returns></returns>
            public string GetText()
            {
                StringBuilder sb = new StringBuilder();
                foreach (PageTextData pageTextData in _pageTextList)
                {
                    sb.Append(pageTextData.Text);
                }
                return sb.ToString();
            }

            /// <summary>
            /// Get a portion of the text from the entire PageTextList.
            /// </summary>
            /// <param name="start">Start offset in PageTextList</param>
            /// <param name="end">End offset +1 in PageTextList</param>
            /// <returns></returns>
            public string GetText(int start, int end)
            {
                return GetText().Substring(start, end - start);
            }

            /// <summary>
            /// Get the page and the position of the character in the text on the page.
            /// When the offset is exceeded, return the offset of the last character.
            /// </summary>
            /// <param name="offset">Offset position counted throughout the entire PageTextList</param>
            /// <returns>Page and pagePos. The pagePos is the offset position in the text obtained with GetPdfText().</returns>
            public (int page, int pagePos) GetPagePos(int offset)
            {
                if (offset < 0 || offset > TextLength)
                {
                    throw new ArgumentOutOfRangeException(nameof(offset));
                }
                var last = _pageTextList.Last();

                foreach (PageTextData pageTextData in _pageTextList)
                {
                    // There are times when PageTextData.Text is "".
                    if (pageTextData.Text.Length == 0)
                    {
                        if (pageTextData == last)
                        {
                            // An empty page has no character position to index, even at its boundary.
                            return (pageTextData.Page, 0);
                        }
                        else
                        {
                            continue;   // Skip blank
                        }
                    }

                    // Normally
                    if (offset < pageTextData.Text.Length)
                    {
                        return (pageTextData.Page, pageTextData.GetPagePos(offset));
                    }
                    offset -= pageTextData.Text.Length;
                }
                if (offset == 0)
                {
                    // Not expected to reach here; returns the last character’s offset if the offset end is exceeded.
                    if (last.Text.Length > 0)
                    {
                        return (last.Page, last.GetPagePos(last.Text.Length - 1));
                    }
                    else
                    {
                        // Can this code path ever be reached?
                        return (last.Page, 0);
                    }
                }
                throw new ArgumentOutOfRangeException("offset");
            }

            /// <summary>
            /// Returns the offset position of the first character of the page.
            /// </summary>
            /// <param name="page">Page for which you want to know the top position.</param>
            /// <returns>Offset position counted throughout the entire PageTextList</returns>
            public int GetOffset(int page)
            {
                int offset = 0;

                // Get the offset of the page in the text.
                foreach (PageTextData pageTextData in _pageTextList)
                {
                    if (pageTextData.Page == page)
                    {
                        return offset;
                    }
                    offset += pageTextData.Text.Length;
                }

                return offset;      // return the offset of last page.
            }

            /// <summary>
            /// Get a list of PdfTextSpan from the specified range in the PageTextList.
            /// </summary>
            /// <param name="start">Start offset in PageTextList</param>
            /// <param name="end">End offset +1 in PageTextList</param>
            /// <returns></returns>
            public List<PdfTextSpan> GetTextSpans(int start, int end)
            {
                // Validate both endpoints before allowing an empty range to bypass character lookup.
                if (start < 0 || start > TextLength)
                {
                    throw new ArgumentOutOfRangeException(nameof(start));
                }
                if (end < start || end > TextLength)
                {
                    throw new ArgumentOutOfRangeException(nameof(end));
                }

                List<PdfTextSpan> textSpans = new List<PdfTextSpan>();
                // A zero-length range has no character position to look up, including on blank pages.
                if (start == end)
                {
                    return textSpans;
                }
                int startCount = 0;

                (int startPage, int startPos) = GetPagePos(start);

                for (int i = start; i < end; i++)
                {
                    (int page, int pagePos) = GetPagePos(i);

                    if ((pagePos != startPos + startCount) || (page != startPage))
                    {
                        // Add a new PdfTextSpan
                        textSpans.Add(new PdfTextSpan(startPage, startPos, startCount));
                        startPage = page;
                        startPos = pagePos;
                        startCount = 1;
                    }
                    else
                    {
                        startCount++;
                    }
                }

                if (startCount > 0)
                {
                    // Add a new PdfTextSpan
                    textSpans.Add(new PdfTextSpan(startPage, startPos, startCount));
                }

                return textSpans;
            }

        }

        /// <summary>
        /// Constructor
        /// </summary>
        public PdfPanel()
        {
            InitializeComponent();
            InitializeViewHistory();
            toolStripTextBoxFile.AutoSize = false;
            toolStripTextBoxFile.TextBox.HandleCreated += (sender, args) => RefreshSourcePlaceholder();
            toolStrip1.Layout += ToolStrip1_Layout;
            int toolbarHeightAt96Dpi = toolStrip1.Height;
            var fonts = new DpiControlFonts();
            fonts.Add(toolStrip1);
            fonts.Add(toolStripTextBoxFile.Font, font => toolStripTextBoxFile.Font = font);
            fonts.Add(toolStripTextBoxPageInput.Font, font => toolStripTextBoxPageInput.Font = font);
            fonts.Add(contextMenuStripPdf);
            fonts.Add(labelSourceError);
            fonts.Add(linkLabelSourceErrorDetails);
            fonts.Add(buttonSourceErrorClose);
            if (_historyBookmarks != null)
            {
                fonts.Add(_historyBookmarks);
            }

            Disposed += (sender, e) => fonts.Dispose();
            var historyBack = new DpiIcon(toolStripButtonHistoryBack.Name, toolStripButtonHistoryBack.Image,
                image => toolStripButtonHistoryBack.Image = image);
            var historyForward = new DpiIcon(toolStripButtonHistoryForward.Name, toolStripButtonHistoryForward.Image,
                image => toolStripButtonHistoryForward.Image = image);
            DpiIcon.Bind(this, () =>
            {
                toolStrip1.Height = LogicalToDeviceUnits(toolbarHeightAt96Dpi);
                fonts.Apply(DeviceDpi);
                if (toolStripTextBoxPageInput.Available)
                {
                    UpdatePageInputWidth();
                }

                int size = LogicalToDeviceUnits(20);
                toolStrip1.ImageScalingSize = new Size(size, size);
                historyBack.Update(size, scaleImage: false);
                historyForward.Update(size, scaleImage: false);
                toolStrip1.PerformLayout();
            }, historyBack, historyForward);
            toolStrip1.PerformLayout();
            this.MouseWheel += PdfPanel_MouseWheel;

            pdfViewer.LinkClick += PdfViewer_LinkClick;
            pdfViewer.PanelBookmarkClosed += PanelBookmarkClosed;
            pdfViewer.Renderer.DisplayRectangleChanged += Renderer_DisplayRectangleChanged;
            pdfViewer.Renderer.MouseDown += Renderer_MouseDown;
            pdfViewer.Renderer.MouseMove += Renderer_MouseMove;
            pdfViewer.Renderer.MouseUp += Renderer_MouseUp;

            pdfViewer.Renderer.ContextMenuStrip = contextMenuStripPdf;
            UiLanguages.Current.Bind(pdfViewer, "PdfiumViewer");
            UiLanguages.Bind(this, () =>
            {
                RefreshSourceUi();
                RefreshSourcePlaceholder();
            }, contextMenuStripPdf);
            Disposed += (sender, args) =>
            {
                Application.RemoveMessageFilter(this);
                CancelFileOpen(false);
                pdfViewer.Document?.Dispose();
            };

            pdfViewer.Renderer.ZoomMin = 0.1;
            pdfViewer.Renderer.ZoomMax = 9.0;

            _pageReading = -1;
            Application.AddMessageFilter(this);
        }

        /// <summary>
        /// Allocates the remaining width to the file name input after accounting for other visible items and margins.
        /// </summary>
        /// <remarks>
        /// Calculate during Layout to handle page input visibility and font size changes as well as resizing.
        /// Keep a DPI-scaled minimum width and set the input width only when it changes to avoid redundant layout passes.
        /// </remarks>
        private void ToolStrip1_Layout(object sender, LayoutEventArgs e)
        {
            int width = toolStrip1.DisplayRectangle.Width - toolStripTextBoxFile.Margin.Horizontal;
            foreach (ToolStripItem item in toolStrip1.Items)
            {
                if (item != toolStripTextBoxFile && item.Available)
                {
                    width -= (item.AutoSize ? item.GetPreferredSize(Size.Empty).Width : item.Width)
                        + item.Margin.Horizontal;
                }
            }

            // Leave a usable minimum at narrow sizes; ToolStrip handles overflow.
            width = Math.Max(40 * toolStrip1.DeviceDpi / 96, width);
            if (toolStripTextBoxFile.Width != width)
            {
                toolStripTextBoxFile.Width = width;
            }
        }

        public void NextPage()
        {
            toolStripButtonNextPage.PerformClick();
        }

        public void PrevPage()
        {
            toolStripButtonPrevPage.PerformClick();
        }

        private void PdfPanel_MouseWheel(object sender, MouseEventArgs e)
        {
            // Adjust trackbar value when wheel zoomed.

            var parentForm = FindForm() as FormMain;
            parentForm?.AdjustTrackBarZoom(GetZoom());
        }

        public double GetZoom()
        {
            if (pdfViewer.Document != null)
            {
                _zoom = pdfViewer.Renderer.Zoom;
            }
            return _zoom;
        }

        public void SetZoom(double zoom)
        {
            _zoom = zoom;

            if (pdfViewer.Document != null)
            {
                pdfViewer.Renderer.Zoom = _zoom;
            }
        }

        public void FitHeight()
        {
            if (pdfViewer.Document != null)
            {
                int page = pdfViewer.Renderer.Page;
                pdfViewer.ZoomMode = PdfViewerZoomMode.FitHeight;
                pdfViewer.Renderer.Zoom = 1;
                pdfViewer.Renderer.Page = page;

            }
        }

        public void FitWidth()
        {
            if (pdfViewer.Document != null)
            {
                int page = pdfViewer.Renderer.Page;
                pdfViewer.ZoomMode = PdfViewerZoomMode.FitWidth;
                pdfViewer.Renderer.Zoom = 1;
                pdfViewer.Renderer.Page = page;

            }
        }

        public void FitBest()
        {
            if (pdfViewer.Document != null)
            {
                int page = pdfViewer.Renderer.Page;
                pdfViewer.ZoomMode = PdfViewerZoomMode.FitBest;
                pdfViewer.Renderer.Zoom = 1;
                pdfViewer.Renderer.Page = page;

            }
        }

        public String GetBookmarksText()
        {
            if (pdfViewer.Document != null)
            {
                StringBuilder sb = new StringBuilder();
                PdfBookmarkCollection bookmarks = pdfViewer.Document.Bookmarks;

                GetBookmarkText(sb, bookmarks);

                if (sb.Length > 0)
                {
                    return sb.ToString();
                }
            }

            return null;
        }

        private static void GetBookmarkText(StringBuilder sb, PdfBookmarkCollection bookmarks)
        {
            foreach (var bookmark in bookmarks)
            {
                string title = bookmark.Title;
                if ((bool)Properties.Settings.Default["CopyBookmarkPage"])
                {
                    title += "\t" + (bookmark.PageIndex + 1).ToString();
                }
                sb.AppendLine(title);

                if (bookmark.Children != null)
                {
                    GetBookmarkText(sb, bookmark.Children);
                }
            }
        }

        /// <summary>
        /// Returns one page of text data, but discards any area not enclosed by compBounds.
        /// </summary>
        /// <param name="page"></param>
        /// <returns>Returns PageTextData mapping text extracted from compBounds to each character's offset on the original page.</returns>
        public PageTextData GetPageTextData(int page)
        {
            if (pdfViewer.Document != null)
            {
                if (pdfViewer.Renderer.IsEmptyCompareBounds)
                {
                    // Extract the entire page.
                    int[] pagePos = null;
                    string text = pdfViewer.Document.GetPdfText(page);
                    return new PageTextData(page, text, pagePos);
                }
                else
                {
                    // Extract a range of CompareBounds.
                    var text = pdfViewer.Document.GetPdfText(page);
                    var pageText = new StringBuilder();
                    var compBounds = pdfViewer.Renderer.GetCompareBounds(page);
                    if (compBounds.IsEmpty)
                    {
                        return new PageTextData(page, string.Empty, new int[0]);
                    }
                    var count = 0;

                    int[] pagePos = new int[text.Length];

                    //Console.WriteLine($"Page{page+1}: text.Length{text.Length}");
                    //Console.WriteLine($"CompareBounds({compBounds})");

                    for (int i = 0; i < text.Length; i++)
                    {
                        var textSpan = new PdfTextSpan(page, i, 1);

                        var charBounds = pdfViewer.Renderer.Document.GetTextBounds(textSpan);
                        var charRect = charBounds[0].Bounds;
                        NormRectangle(ref charRect);

                        //Console.WriteLine($"Page{textSpan.Page+1}: Offset{textSpan.Offset}, {i}/{textSpan.Length} = {text[i]}, {charRect}");

                        // If the entire charRect is included in the compBounds, extract the character.
                        if (IsIncludedEntire(compBounds, charRect))
                        {
                            pageText.Append(text[i]);
                            pagePos[count] = i;
                            count++;
                        }

                    }
                    //Console.WriteLine("GetPageTextData = {0}", pageText);
                    return new PageTextData(page, pageText.ToString(), pagePos);
                }
            }

            return new PageTextData(-1, "NULL", null);
        }

        public void NormRectangle(ref RectangleF rect)
        {
            if (rect.Width < 0)
            {
                rect.X += rect.Width;
                rect.Width = -rect.Width;
            }
            if (rect.Height < 0)
            {
                rect.Y += rect.Height;
                rect.Height = -rect.Height;
            }
        }

        public bool IsIncludedEntire(RectangleF base_rect, RectangleF rect)
        {
            // If the entire rect is included in the comp_rect, extract the character.
            if ((rect.X + rect.Width <= base_rect.X + base_rect.Width) &&
                (base_rect.X <= rect.X) &&
                (rect.Y + rect.Height <= base_rect.Y + base_rect.Height) &&
                (base_rect.Y <= rect.Y))
            {
                return true;
            }

            return false;
        }

        /// <summary>
        /// Gets the page range of the bookmark that corresponds to the specified page.
        /// </summary>
        /// <param name="page"></param>
        /// <returns></returns>
        public (int start, int end) GetBookmarkPages(int page)
        {
            int start = -1;
            int end = -1;
            
            if (pdfViewer.Document != null)
            {
                // If the document contains no bookmarks, the entire document will be returned.
                var bookmarks = pdfViewer.Document.Bookmarks;
                if (bookmarks == null || bookmarks.Count == 0)
                {
                    return (0, pdfViewer.Document.PageCount - 1);
                }

                // Returns the hierarchical range (chapter, section, etc.) of the bookmark currently selected
                // in the Bookmark panel’s tree view.
                pdfViewer.GetBookmarkPageRange(page, out start, out end);
            }
            return (start, end);
        }

        public void ToggleBookmarks()
        {
            pdfViewer.ShowBookmarks = !pdfViewer.ShowBookmarks;
        }

        public bool GetShowBookmarks()
        {
            return pdfViewer.ShowBookmarks;
        }

        public void SetShowBookmarks(bool show)
        {
            pdfViewer.ShowBookmarks = show;
        }

        public void Rotate(PdfRotation rotation)
        {
            _rotation = rotation;

            if (pdfViewer.Document != null)
            {
                pdfViewer.Renderer.Rotation = _rotation;
            }
        }

        /// <summary>
        /// Clear difference markers in diffpage.
        /// </summary>
        /// <param name="diffpage">Difference comparison page</param>
        /// <param name="OneFullPage">If comparing the entire page, clear regardless of CompareBounds.</param>
        public void ClearDiffMarker(int diffpage, bool OneFullPage)
        {
            if (diffpage >= 0)
            {
                var comp_rect = OneFullPage ? RectangleF.Empty : pdfViewer.Renderer.GetCompareBounds(diffpage);
                if (!OneFullPage && comp_rect.IsEmpty)
                {
                    return;
                }

                // Delete difference markers in the diffpage.
                for (int i = pdfViewer.Renderer.Markers.Count - 1; i >= 0; i--)
                {
                    PdfMarker marker = (PdfMarker)pdfViewer.Renderer.Markers[i];
                    // Decrease the amount increased in AddDiffMarker().
                    var boundsRect = new RectangleF(
                                        marker.Bounds.Left + 1,
                                        marker.Bounds.Top - 1,
                                        marker.Bounds.Width - 2,
                                        marker.Bounds.Height + 2);

                    if ((marker.Page == diffpage) &&
                        (marker.Tag == (int)PdfMarkerTag.Diff) &&
                        (OneFullPage || IsIncludedEntire(comp_rect, boundsRect)))
                    {
                        pdfViewer.Renderer.Markers.RemoveAt(i);
                    }
                }
            }
        }

        public void ClearAllDiffMarker()
        {
            if (pdfViewer.Document != null)
            {
                pdfViewer.Renderer.Markers.Clear();
            }
        }

        public void AddDiffMarker(List<PdfTextSpan> indexes)
        {
            if (indexes != null)
            {
                //Console.WriteLine("AddDiffMarker Page{0}:Count{1}", -999, indexes.Count);

                foreach (PdfTextSpan textSpan in indexes)
                {
                    //Console.WriteLine("textSpan Page{0}: Offset{1}, Len{2}", textSpan.Page, textSpan.Offset, textSpan.Length);
                    var page = textSpan.Page;
                    var bounds = pdfViewer.Renderer.Document.GetTextBounds(textSpan);

                    foreach (PdfRectangle pdfrect in bounds)
                    {

                        var boundsRect = new RectangleF(
                            pdfrect.Bounds.Left - 1,
                            pdfrect.Bounds.Top + 1,
                            pdfrect.Bounds.Width + 2,
                            pdfrect.Bounds.Height - 2);

                        //Console.Write("({0}, {1}, {2}, {3})", boundsText.Left, boundsText.Top, boundsText.Right, boundsText.Bottom);

                        var marker = new PdfMarker(
                            page,
                            boundsRect,
                            Color.FromArgb(64, Color.Red),
                            Color.FromArgb(64, Color.Red),
                            0,
                            (int)PdfMarkerTag.Diff);            // Add a difference marker.

                        pdfViewer.Renderer.Markers.Add(marker);

                        //Console.WriteLine("Added");
                    }
                }
            }
        }

        public void FocusAddress()
        {
            toolStripTextBoxFile.TextBox.Focus();
            toolStripTextBoxFile.TextBox.SelectAll();
        }

        // ToolStrip handles Escape before KeyDown. Intercept it only for this address editor.
        bool IMessageFilter.PreFilterMessage(ref Message message)
        {
            if (message.Msg == 0x100 && message.WParam.ToInt32() == (int)Keys.Escape &&
                ModifierKeys == Keys.None && toolStripTextBoxFile.TextBox.IsHandleCreated &&
                message.HWnd == toolStripTextBoxFile.TextBox.Handle)
            {
                CancelFileOpen();
                toolStripTextBoxFile.TextBox.SelectAll();
                return true;
            }
            return false;
        }

        private async void ToolStripButtonBrowse_Click(object sender, EventArgs e)
        {
            await BrowseFileAsync();
        }

        // Let the caller confirm the selection before changing the panel's document or address.
        internal (string FileName, string Address) SelectLocalPdf(string title = null)
        {
            return LocalPdfDialog.Show(ParentForm, _lastLocalFile, title);
        }

        /// <summary>
        /// Opens the selected PDF file or the URL entered in the picker.
        /// Loads a URL in the same way as pressing Enter in the address bar.
        /// </summary>
        public async Task BrowseFileAsync()
        {
            try
            {
                var selection = SelectLocalPdf();
                if (selection.Address != null)
                {
                    FocusAddress();
                    await OpenFileAsync(selection.Address);
                }
                else if (selection.FileName != null)
                {
                    _lastLocalFile = selection.FileName;
                    await OpenFileAsync(selection.FileName);
                }
            }
            catch (COMException ex)
            {
                SetSourceFailure(_openedSource, ex.Message);
            }
        }

        private async void ToolStripTextBoxFile_KeyDown(object sender, KeyEventArgs e)
        {
            if (e.KeyCode == Keys.Enter && e.Modifiers == Keys.None)
            {
                e.Handled = e.SuppressKeyPress = true;
                if (!string.IsNullOrWhiteSpace(toolStripTextBoxFile.Text))
                {
                    await OpenFileAsync(toolStripTextBoxFile.Text);
                }
            }
        }

        private void ToolStripTextBoxFile_TextChanged(object sender, EventArgs e)
        {
            if (!_updatingSourceText)
            {
                _sourceEditVersion++;
                if (_openCancellation == null)
                {
                    _sourceState = SourceState.Idle;
                    _sourceError = null;
                    RefreshSourceUi();
                }
            }
        }

        public Task OpenFileAsync(string source) => TryOpenFileAsync(source);

        /// <summary>
        /// Returns the document committed by this request. A failed or superseded load returns null.
        /// Preserve the displayed document and address edits while preparing the new PDF.
        /// </summary>
        internal async Task<PdfDocument> TryOpenFileAsync(string source)
        {
            source = PdfSource.NormalizeSource(source);
            if (IsDisposed || Disposing || string.IsNullOrEmpty(source))
            {
                return null;
            }

            var (cancellation, editVersion) = BeginFileOpen(source);
            PdfDocument pendingDocument = null;

            try
            {
                var opened = await PdfSource.OpenAsync(ParentForm, source, cancellation.Token);
                pendingDocument = opened.Document;

                cancellation.Token.ThrowIfCancellationRequested();
                if (!IsCurrentFileOpen(cancellation))
                {
                    return null;
                }

                ShowDocument(pendingDocument, source, opened.DocumentUri, editVersion == _sourceEditVersion);
                pendingDocument = null; // The viewer now owns the document.
                _sourceState = SourceState.Idle;
                return opened.Document;
            }
            catch (Exception ex) when (IsFileOpenFailure(ex, cancellation))
            {
                ReportFileOpenFailure(source, cancellation, ex);
                return null;
            }
            finally
            {
                FinishFileOpen(cancellation, pendingDocument);
            }
        }

        private void SourceErrorDetails_Click(object sender, EventArgs e)
        {
            if (_sourceState == SourceState.Failed)
            {
                MessageBox.Show(this, _sourceError, UiLanguages.Text("Common.Error", "Error"),
                    MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void SourceErrorClose_Click(object sender, EventArgs e)
        {
            // Dismissing the notice leaves the failed address available for Enter to retry.
            _sourceErrorDismissed = true;
            RefreshSourceUi();
            toolStripTextBoxFile.TextBox.Focus();
        }

        private void PdfPanel_DragEnter(object sender, DragEventArgs e)
        {
            e.Effect = GetDropSources(e.Data) == null ? DragDropEffects.None
                : (e.AllowedEffect & DragDropEffects.Copy) != 0 ? DragDropEffects.Copy
                : e.AllowedEffect & DragDropEffects.Link;
        }

        private async void PdfPanel_DragDrop(object sender, DragEventArgs e)
        {
            string[] sources = GetDropSources(e.Data);
            if (sources == null || sources.Length == 0)
            {
                return;
            }

            // Mark this pane as last active so Ctrl+L focuses its address field.
            Parent.Parent.Tag = this.Name;

            if (sources.Length == 1)
            {
                // Drop only the first file.
                await OpenFileAsync(sources[0]);
            }
            else
            {
                // Drop in FormMain.
                await ((FormMain)FindForm()).OpenFilesAsync(sources);
            }
        }

        /// <summary>
        /// Confirms the PDF's external target before asking the Windows Shell to open it.
        /// </summary>
        private void PdfViewer_LinkClick(object sender, LinkClickEventArgs e)
        {
            if (e.Handled || string.IsNullOrEmpty(e.Link.Uri))
            {
                return;
            }

            e.Handled = true;
            if (e.Link.TargetPage.HasValue)
            {
                return;
            }

            string target = ResolveShellTarget(e.Link.Uri, _documentUri);
            if (target == null)
            {
                return;
            }

            bool isWebsite = Uri.TryCreate(target, UriKind.Absolute, out var uri) &&
                (uri.Scheme == Uri.UriSchemeHttp || uri.Scheme == Uri.UriSchemeHttps);
            string message = isWebsite
                ? UiLanguages.Text("Panel.ConfirmExternalWebsite",
                    "Windows will open the following site. Do you trust this site?" + Environment.NewLine +
                    "Click OK only if you trust it.")
                : UiLanguages.Text("Panel.ConfirmExternalLink",
                    "Windows will open the following link. Do you trust this link?" + Environment.NewLine +
                    "Click OK only if you trust it.");
            string destination = UiLanguages.Text("Panel.ExternalLinkDestination", "Link target");
            string prompt = message + Environment.NewLine + Environment.NewLine + destination + Environment.NewLine + target;
            if (MessageBox.Show(this, prompt, "PDFComp",
                MessageBoxButtons.OKCancel, MessageBoxIcon.Warning, MessageBoxDefaultButton.Button2) == DialogResult.OK)
            {
                OpenShellTarget(target);
            }
        }

        /// <summary>
        /// Use the URI supplied by the Viewer when PDFium has applied a document base.
        /// Resolve a remaining relative reference against the opened PDF's location.
        /// </summary>
        private static string ResolveShellTarget(string target, Uri documentUri)
        {
            if (!IsDisplayableShellTarget(target))
            {
                return null;
            }

            // A reference beginning with "//" inherits the base URI's scheme.
            if (!target.StartsWith("//", StringComparison.Ordinal) &&
                Uri.TryCreate(target, UriKind.Absolute, out _))
            {
                return target;
            }

            if (documentUri != null && Uri.TryCreate(target, UriKind.Relative, out var reference) &&
                Uri.TryCreate(documentUri, reference, out var resolved))
            {
                target = resolved.AbsoluteUri;
                return IsDisplayableShellTarget(target) ? target : null;
            }

            return null;
        }

        /// <summary>
        /// Rejects text that could obscure the target shown in the confirmation.
        /// </summary>
        private static bool IsDisplayableShellTarget(string target)
        {
            if (string.IsNullOrEmpty(target) || target != target.Trim())
            {
                return false;
            }

            for (int i = 0; i < target.Length; i++)
            {
                char character = target[i];
                if (char.IsControl(character) || character == '"' || character == '\u2028' ||
                    character == '\u2029' || CharUnicodeInfo.GetUnicodeCategory(target, i) == UnicodeCategory.Format)
                {
                    return false;
                }
            }

            return true;
        }

        /// <summary>
        /// Pass the confirmed text directly to the system association. Suppress
        /// Shell error dialogs while retaining the operating system's security prompts.
        /// </summary>
        private void OpenShellTarget(string target)
        {
            var startInfo = new ProcessStartInfo
            {
                FileName = target,
                UseShellExecute = true,
                ErrorDialog = false
            };

            Process process;
            try
            {
                process = Process.Start(startInfo);
            }
            catch (Win32Exception ex)
            {
                Debug.WriteLine("Failed to open the external target. " + ex.Message);
                return;
            }

            process?.Dispose();
        }

        private void ToolStripButtonPrevPage_Click(object sender, EventArgs e)
        {
            if (pdfViewer.Document != null)
            {
                if (pdfViewer.Renderer.Page > 0)
                {
                    pdfViewer.Renderer.Page = pdfViewer.Renderer.Page - 1;
                    toolStripLabelPage.Text = (pdfViewer.Renderer.Page + 1).ToString();
                }
            }
        }

        private void ToolStripButtonNextPage_Click(object sender, EventArgs e)
        {
            if (pdfViewer.Document != null)
            {
                if (pdfViewer.Renderer.Page < pdfViewer.Document.PageCount - 1)
                {
                    pdfViewer.Renderer.Page = pdfViewer.Renderer.Page + 1;
                    toolStripLabelPage.Text = (pdfViewer.Renderer.Page + 1).ToString();
                }
            }
        }

        /// <summary>
        /// Updates the displayed page number and button states without adding history entries for view changes alone.
        /// </summary>
        /// <remarks>
        /// During history restoration or a user's bookmark selection, prevent automatic selection from replacing the intended node.
        /// </remarks>
        private void Renderer_DisplayRectangleChanged(object sender, EventArgs e)
        {
            toolStripLabelPage.Text = (pdfViewer.Renderer.Page + 1).ToString();
            if (!_restoringHistory && _bookmarkJump == null)
            {
                pdfViewer.SelectBookmarkForPage(pdfViewer.Renderer.Page);
            }
            UpdateHistoryButtons();
        }

        private void Renderer_MouseDown(object sender, MouseEventArgs e)
        {
            if (pdfViewer.Renderer.CursorMode == PdfCursorMode.Bounds && e.Button == MouseButtons.Left)
            {
                _mouseDown = pdfViewer.Renderer.PointToPdf(e.Location);
                _mouseDrag = _mouseDown.IsValid;
                if (!_mouseDrag)
                {
                    return;
                }

                _mouseUp = _mouseDown;

                var bounds = new RectangleF(_mouseDown.Location, new SizeF(0, 0));
                pdfViewer.Renderer.SetRelativeCompareBounds(_mouseDown.Page, bounds);
            }
        }
        private void Renderer_MouseMove(object sender, MouseEventArgs e)
        {
            if (pdfViewer.Renderer.CursorMode == PdfCursorMode.Bounds)
            {
                if (_mouseDrag)
                {
                    UpdateCompareBoundsFromMouse(e.Location);
                }
            }
        }

        private void Renderer_MouseUp(object sender, MouseEventArgs e)
        {
            if (pdfViewer.Renderer.CursorMode == PdfCursorMode.Bounds && _mouseDrag && e.Button == MouseButtons.Left)
            {
                _mouseDrag = false;
                UpdateCompareBoundsFromMouse(e.Location);
                // A click clears Bounds; a nonzero selection clipped outside a page remains active.
                if (pdfViewer.Renderer.CompareBounds.IsEmpty)
                {
                    pdfViewer.Renderer.CompareBounds = RectangleF.Empty;
                }
            }
        }

        /// <summary>
        /// Keeps the drag in its source page's PDF coordinates; the renderer clips each page's result.
        /// </summary>
        private void UpdateCompareBoundsFromMouse(Point location)
        {
            _mouseUp = pdfViewer.Renderer.PointToPdfOnPage(_mouseDown.Page, location);
            if (!_mouseUp.IsValid)
            {
                return;
            }

            var bounds = new RectangleF(
                _mouseDown.Location.X,
                _mouseDown.Location.Y,
                _mouseUp.Location.X - _mouseDown.Location.X,
                _mouseUp.Location.Y - _mouseDown.Location.Y);
            pdfViewer.Renderer.SetRelativeCompareBounds(_mouseDown.Page, bounds);
        }

        private void ContextMenuStripPdf_Opening(object sender, CancelEventArgs e)
        {
            copyTextToolStripMenuItem.Enabled = pdfViewer.Renderer.IsTextSelected;
            selectAllToolStripMenuItem.Enabled = (pdfViewer.Document != null);
        }

        private void ClearMarkersToolStripMenuItem_Click(object sender, EventArgs e)
        {

            Point screenPosition = Control.MousePosition;
            Point controlPosition = pdfViewer.Renderer.PointToClient(screenPosition);
            _contextMenuPosition = pdfViewer.Renderer.PointToPdf(controlPosition);

            //Console.WriteLine(_contextMenuPosition.Page);
            //Console.WriteLine(_contextMenuPosition.Location);

            ClearDiffMarker(_contextMenuPosition.Page, true);
        }

        private void clearBookMarkerToolStripMenuItem_Click(object sender, EventArgs e)
        {
            // Clear PdfPanel’s page comparison data and MainForm’s PagePairList.
            ClearAllDiffMarker();
            var parentForm = FindForm() as FormMain;
            parentForm?.PagePairClearAll();
        }

        private void CopyTextToolStripMenuItem_Click(object sender, EventArgs e)
        {
            pdfViewer.Renderer.CopySelection();
        }

        private void SelectAllToolStripMenuItem_Click(object sender, EventArgs e)
        {
            pdfViewer.Renderer.SelectAll();
        }

        private void PdfPanel_Enter(object sender, EventArgs e)
        {
            Parent.Parent.Tag = this.Name;
            Console.WriteLine("Enter:{0}", this.Name);
        }

        public bool Search(string text, bool matchCase = false, bool matchWholeWord = false, bool highlight = false)
        {
            Cursor.Current = Cursors.WaitCursor;

            if (_searchManager == null)
            {
                _searchManager = new PdfSearchManager(pdfViewer.Renderer);
            }
            _searchManager.MatchCase = matchCase;
            _searchManager.MatchWholeWord = matchWholeWord;
            _searchManager.HighlightAllMatches = highlight;
            bool result = _searchManager.Search(text);

            Cursor.Current = Cursors.Default;

            return result;
        }

        public bool FindNext(bool forward)
        {
            Debug.Assert(_searchManager != null);

            return _searchManager.FindNext(forward);
        }

        private void timerPageData_Tick(object sender, EventArgs e)
        {
            // Read PageData in the Timer event because the search takes a long time.
            for (int i = _pageReading; i < pdfViewer.Document.PageCount; i++)
            {
                if (i == _pageReading + pagesPerTick)
                {
                    _pageReading = i;
                    return;
                }

                // dummy job
                pdfViewer.Renderer.Document.GetPdfText(new PdfTextSpan(i, 0, 1));
            }

            // PageData caching completed.
            _pageReading = -1;
            timerPageData.Enabled = false;
        }

        // Size the editor for the full page count using the current font and DPI.
        private void UpdatePageInputWidth()
        {
            int pageCount = pdfViewer.Document?.PageCount ?? 1;
            string digits = new string('8', pageCount.ToString(CultureInfo.InvariantCulture).Length);
            TextBox editor = toolStripTextBoxPageInput.TextBox;
            int width = TextRenderer.MeasureText(digits, editor.Font).Width + editor.LogicalToDeviceUnits(8);
            toolStripTextBoxPageInput.Size = new Size(width, toolStripTextBoxPageInput.Height);
        }

        private void toolStripLabelPage_Click(object sender, EventArgs e)
        {
            // Switch Label to TextBox.
            UpdatePageInputWidth();
            toolStripLabelPage.Visible = false;

            if (pdfViewer.Document != null)
            {
                toolStripTextBoxPageInput.Text = (pdfViewer.Renderer.Page + 1).ToString();
            }
            toolStripTextBoxPageInput.Visible = true;
            toolStripTextBoxPageInput.SelectAll();
            toolStripTextBoxPageInput.Focus();

        }

        /// <summary>
        /// Commits the page number on Enter or focus loss and records the views before and after navigation.
        /// </summary>
        /// <remarks>
        /// When a history button is used, check the previously set discard flag to avoid an extra jump from page input.
        /// Preserve existing input validation and correction rules; add no history if neither position nor bookmark selection changes.
        /// </remarks>
        private void toolStripTextBoxPageInput_Leave(object sender, EventArgs e)
        {
            StopHistoryInputFilter();
            // Switch TextBox to Label.
            toolStripTextBoxPageInput.Visible = false;
            toolStripLabelPage.Visible = true;

            if (_discardHistoryPageInput)
            {
                _discardHistoryPageInput = false;
                return;
            }

            if (pdfViewer.Document != null)
            {
                int newPage;
                if (int.TryParse(toolStripTextBoxPageInput.Text, out newPage))
                {
                    if (newPage <= pdfViewer.Document.PageCount)
                    {
                        newPage = (newPage > 0) ? newPage : 1;
                        NavigateWithHistory(() => pdfViewer.Renderer.Page = newPage - 1);
                        toolStripLabelPage.Text = newPage.ToString();
                    }
                }
            }
        }

        private void toolStripTextBoxPageInput_KeyDown(object sender, KeyEventArgs e)
        {
            // Confirm the input with the Enter key.
            if (e.KeyCode == Keys.Enter)
            {
                // Move the focus anywhere to generate a Leave event.
                toolStrip1.Focus();
                // Mute the beep sound.
                e.SuppressKeyPress = true;
            }
        }

        private void PanelBookmarkClosed(object sender, EventArgs e)
        {
            //Console.WriteLine("PanelBookmar has closed in PdfParent.");
            ((FormMain)FindForm()).PanelBookmarkClosed(this);
        }

        /// <summary>
        /// Retrieves the text appearance information for a specific character on a page.
        /// </summary>
        /// <param name="page">The page number.</param>
        /// <param name="index">The character index on the page.</param>
        /// <returns>A PdfTextStyle object containing style information.</returns>
        public PdfTextStyle GetTextStyle(int page, int index)
        {
            if (pdfViewer.Document == null)
            {
                throw new InvalidOperationException("No document loaded.");
            }

            return pdfViewer.Renderer.Document.GetTextStyle(page, index);
        }

        public PdfTextStyle GetTextStyle((int page, int index) pos)
        {
            return GetTextStyle(pos.page, pos.index);
        }

        /// <summary>
        /// Initializes a new TextStyle cache for comparison operations.
        /// Call this before starting a comparison to ensure a fresh cache.
        /// </summary>
        public void InitializeTextStyleCache()
        {
            _textStyleCache = new Dictionary<(int, int), PdfTextStyle>();
        }

        /// <summary>
        /// Clears the TextStyle cache.
        /// Call this after comparison is complete to free memory.
        /// </summary>
        public void ClearTextStyleCache()
        {
            if (_textStyleCache != null)
            {
                _textStyleCache.Clear();
                _textStyleCache = null;
            }
        }

        /// <summary>
        /// Gets the text style from cache if available, otherwise retrieves from document and caches it.
        /// </summary>
        /// <param name="page">The page number.</param>
        /// <param name="index">The character index on the page.</param>
        /// <returns>A PdfTextStyle object containing style information.</returns>
        public PdfTextStyle GetCachedTextStyle((int page, int index) pos)
        {
            if (_textStyleCache == null)
            {
                throw new InvalidOperationException("TextStyle cache has not been initialized. Call InitializeTextStyleCache() first.");
            }

            if (!_textStyleCache.ContainsKey(pos))
            {
                _textStyleCache[pos] = GetTextStyle(pos.page, pos.index);
            }

            return _textStyleCache[pos];
        }

    }
}
