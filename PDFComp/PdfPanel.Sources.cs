using System;
using System.ComponentModel;
using System.IO;
using System.Net.Http;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading;
using System.Windows.Forms;
using PdfiumViewer;

namespace PDFComp
{
    [System.ComponentModel.DesignerCategory("Code")]
    internal class DesignerBlockerSources { }

    public partial class PdfPanel
    {
        // Use the displayed PDF's full path or original URL so it can be opened again.
        internal string OpenedPdfAddress => _documentUri?.IsFile == true ? _documentUri.LocalPath : _openedSource;

        private (CancellationTokenSource Cancellation, int EditVersion) BeginFileOpen(string source)
        {
            var previous = _openCancellation;
            var cancellation = new CancellationTokenSource(TimeSpan.FromSeconds(100));

            // Register the new request before cancelling the previous one.
            _openCancellation = cancellation;
            previous?.Cancel();

            return (cancellation, ShowFileOpenLoading(source));
        }

        private int ShowFileOpenLoading(string source)
        {
            SetSourceText(source);
            int editVersion = _sourceEditVersion;

            _sourceState = SourceState.Loading;
            _sourceError = null;
            UseWaitCursor = true;
            RefreshSourceUi();

            return editVersion;
        }

        private bool IsCurrentFileOpen(CancellationTokenSource cancellation)
        {
            return _openCancellation == cancellation && !IsDisposed && !Disposing;
        }

        private static bool IsFileOpenFailure(Exception error, CancellationTokenSource cancellation)
        {
            bool isFailure = cancellation.IsCancellationRequested ||
                error is IOException || error is UnauthorizedAccessException ||
                error is ArgumentException || error is NotSupportedException ||
                error is HttpRequestException || error is OperationCanceledException ||
                error is DllNotFoundException || error is EntryPointNotFoundException ||
                error is PdfException || error is Win32Exception || error is OutOfMemoryException;
            return isFailure;
        }

        private void ReportFileOpenFailure(string source, CancellationTokenSource cancellation, Exception error)
        {
            if (IsCurrentFileOpen(cancellation))
            {
                SetSourceFailure(source, GetFileOpenErrorText(error, cancellation));
            }
        }

        private static string GetFileOpenErrorText(Exception error, CancellationTokenSource cancellation)
        {
            return cancellation.IsCancellationRequested || error is OperationCanceledException
                ? UiLanguages.Text("Panel.OpenTimedOut", "The request timed out.")
                : error.Message;
        }

        private void FinishFileOpen(CancellationTokenSource cancellation, PdfDocument pendingDocument)
        {
            // The viewer may have accepted the document before a later display update failed.
            if (!ReferenceEquals(pdfViewer.Document, pendingDocument))
            {
                pendingDocument?.Dispose();
            }

            // Only the current request can clear its loading state.
            if (_openCancellation == cancellation)
            {
                _openCancellation = null;
                ClearFileOpenLoading();
            }

            cancellation.Dispose();
        }

        private void ClearFileOpenLoading()
        {
            if (IsDisposed || Disposing)
            {
                return;
            }

            UseWaitCursor = false;
            if (_sourceState == SourceState.Loading)
            {
                _sourceState = SourceState.Idle;
            }

            RefreshSourceUi();
        }

        private void SetSourceText(string source)
        {
            _updatingSourceText = true;
            try
            {
                toolStripTextBoxFile.Text = source ?? string.Empty;
                toolStripTextBoxFile.SelectionStart = toolStripTextBoxFile.Text.Length;
            }
            finally
            {
                _updatingSourceText = false;
            }
        }

        private void CancelFileOpen(bool restoreAddress = true)
        {
            var cancellation = _openCancellation;
            _openCancellation = null;
            cancellation?.Cancel();
            if (!IsDisposed && !Disposing)
            {
                UseWaitCursor = false;
                _sourceState = SourceState.Idle;
                _sourceError = null;
                if (restoreAddress)
                {
                    SetSourceText(_openedSource);
                }
                RefreshSourceUi();
            }
        }

        private void SetSourceFailure(string source, string detail)
        {
            _sourceState = SourceState.Failed;
            _sourceError = UiLanguages.Format("Panel.OpenFailed", "Unable to open the PDF:\n{0}\n\n{1}", source, detail);
            _sourceErrorDismissed = false;
            RefreshSourceUi();
        }

        private const uint EmSetCueBanner = 0x1501;

        [DllImport("user32.dll", CharSet = CharSet.Unicode, ExactSpelling = true)]
        private static extern IntPtr SendMessageW(IntPtr window, uint message, IntPtr wParam, string lParam);

        /// <summary>
        /// Sets the localized prompt for the empty address field, including while it has focus.
        /// </summary>
        private void RefreshSourcePlaceholder()
        {
            var addressBox = toolStripTextBoxFile.TextBox;
            if (addressBox.IsHandleCreated)
            {
                string prompt = UiLanguages.Text("Panel.SourcePlaceholder", "Enter a PDF path or URL");
                SendMessageW(addressBox.Handle, EmSetCueBanner, new IntPtr(1), prompt);
            }
        }

        private void RefreshSourceUi()
        {
            toolStripTextBoxFile.AccessibleName = UiLanguages.Text("PdfPanel.toolStripTextBoxFile.AccessibleName", "PDF path or URL");
            toolStripTextBoxFile.ToolTipText = _openedSource ?? string.Empty;

            // Keep failures below the address so their message cannot reduce its input width.
            labelSourceError.Text = pdfViewer.Document == null
                ? UiLanguages.Text("Panel.LoadFailed", "Unable to load the PDF.")
                : UiLanguages.Text("Panel.LoadFailedPrevious", "Unable to load the PDF. The previous PDF is still displayed.");
            linkLabelSourceErrorDetails.Text = UiLanguages.Text("Panel.ErrorDetails", "Details");
            buttonSourceErrorClose.AccessibleName = UiLanguages.Text("Panel.CloseError", "Close error notification");
            sourceErrorBar.Visible = _sourceState == SourceState.Failed && !_sourceErrorDismissed;

            toolStripLabelSourceStatus.Visible = _sourceState == SourceState.Loading;
            if (_sourceState == SourceState.Loading)
            {
                toolStripLabelSourceStatus.Text = UiLanguages.Text("Panel.Loading", "Loading...");
                toolStripLabelSourceStatus.ToolTipText = toolStripLabelSourceStatus.Text;
            }
        }

        /// <summary>
        /// Displays a prepared PDF and resets the state tied to the previous document.
        /// </summary>
        private void ShowDocument(PdfDocument document, string source, Uri documentUri, bool updateAddress)
        {
            var previousDocument = pdfViewer.Document;

            // Clear view history and suspend recording during the document switch.
            BeginHistoryDocumentChange();
            try
            {
                // Keep the previous document available in case the viewer cannot initialize the new one.
                try
                {
                    pdfViewer.Document = document;
                }
                catch
                {
                    // The viewer assigns Document before initializing rendering and bookmarks.
                    pdfViewer.Document = previousDocument;
                    throw;
                }
                previousDocument?.Dispose();

                // Record the address and the base URI for relative links. Browse remembers the last local file.
                _documentUri = documentUri;
                _openedSource = source;
                if (documentUri.IsFile)
                {
                    _lastLocalFile = documentUri.LocalPath;
                }

                // Restore the panel's zoom and rotation and initialize the page indicators.
                pdfViewer.Renderer.Zoom = _zoom;
                pdfViewer.Renderer.Rotation = _rotation;
                toolStripLabelPage.Text = "1";
                toolStripLabelPages.Text = document.PageCount.ToString();

                // Preserve any address edit made while this document was loading.
                if (updateAddress)
                {
                    SetSourceText(source);
                }

                // Initialize the first page's bookmark selection and clear document-specific comparison state.
                pdfViewer.Renderer.Markers.Clear();
                pdfViewer.SelectBookmarkForPage(0);
                (FindForm() as FormMain)?.PagePairClearAll();

                // Restart page data caching from the first page, one batch per timer tick.
                _pageReading = 0;
                timerPageData.Enabled = true;
            }
            finally
            {
                EndHistoryDocumentChange();
            }
        }

        // Browser drags can contain both a URL and a temporary .url file; prefer the URL.
        private static string[] GetDropSources(IDataObject data)
        {
            if (data == null)
            {
                return null;
            }
            foreach (string format in new[] { "UniformResourceLocatorW", "UniformResourceLocator", DataFormats.UnicodeText, DataFormats.Text })
            {
                if (!data.GetDataPresent(format))
                {
                    continue;
                }
                object value = data.GetData(format);
                string text = value as string;
                if (value is MemoryStream stream)
                {
                    text = (format == "UniformResourceLocatorW" ? Encoding.Unicode : Encoding.Default)
                        .GetString(stream.ToArray());
                }
                text = text?.TrimEnd('\0').Trim();
                if (Uri.TryCreate(text, UriKind.Absolute, out var uri) &&
                    (uri.Scheme == Uri.UriSchemeHttp || uri.Scheme == Uri.UriSchemeHttps || uri.IsFile))
                {
                    return new[] { text };
                }
            }
            return data.GetDataPresent(DataFormats.FileDrop) ? data.GetData(DataFormats.FileDrop) as string[] : null;
        }
    }
}
