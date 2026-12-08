using PdfiumViewer;
using System;
using System.IO;
using System.Net;
using System.Net.Http;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace PDFComp
{
    internal static class PdfSource
    {
        private static readonly HttpClient Client = new HttpClient(new HttpClientHandler
        {
            AutomaticDecompression = DecompressionMethods.GZip | DecompressionMethods.Deflate
        });

        /// <summary>
        /// Opens a local PDF or downloads an HTTP/HTTPS PDF entirely into memory.
        /// The caller owns the returned document; it keeps its source stream until disposed.
        /// Resume on the caller's UI context so password prompts retain their owner.
        /// </summary>
        internal static async Task<(PdfDocument Document, Uri DocumentUri)> OpenAsync(
            IWin32Window owner, string source, CancellationToken cancellationToken)
        {
            source = NormalizeSource(source);
            cancellationToken.ThrowIfCancellationRequested();
            if (Uri.TryCreate(source, UriKind.Absolute, out var uri) && !uri.IsFile)
            {
                if (uri.Scheme != Uri.UriSchemeHttp && uri.Scheme != Uri.UriSchemeHttps)
                {
                    throw new NotSupportedException("Only local files and HTTP/HTTPS URLs are supported.");
                }

                return await DownloadAsync(owner, uri, cancellationToken);
            }

            string fullPath = Path.GetFullPath(uri != null && uri.IsFile ? uri.LocalPath : source);
            var fileUri = new Uri(fullPath);
            var document = PdfDocument.Load(owner, fullPath, PdfAutoActions.Disabled);
            var documentUri = new Uri(fileUri.AbsoluteUri);
            return (document, documentUri);
        }

        internal static string NormalizeSource(string source)
        {
            source = source?.Trim();
            return source != null && source.Length >= 2 && source[0] == '"' && source[source.Length - 1] == '"'
                ? source.Substring(1, source.Length - 2) : source;
        }

        private static async Task<(PdfDocument Document, Uri DocumentUri)> DownloadAsync(
            IWin32Window owner, Uri uri, CancellationToken cancellationToken)
        {
            using (var response = await Client.GetAsync(uri, HttpCompletionOption.ResponseHeadersRead, cancellationToken))
            {
                response.EnsureSuccessStatusCode();

                // Abort a stalled body read as well as the initial request when cancelled.
                using (cancellationToken.Register(response.Dispose))
                using (var input = await response.Content.ReadAsStreamAsync())
                {
                    long? length = response.Content.Headers.ContentLength;
                    var memory = length.HasValue && length.Value <= int.MaxValue
                        ? new MemoryStream((int)length.Value)
                        : new MemoryStream();
                    try
                    {
                        // Copy directly to the retained stream, without an intermediate byte array.
                        await input.CopyToAsync(memory, 81920, cancellationToken);
                        cancellationToken.ThrowIfCancellationRequested();
                        memory.Position = 0;
                        var document = PdfDocument.Load(owner, memory, PdfAutoActions.Disabled);
                        Uri documentUri = response.RequestMessage.RequestUri;
                        return (document, documentUri);
                    }
                    catch
                    {
                        memory.Dispose();
                        throw;
                    }
                }
            }
        }
    }
}
