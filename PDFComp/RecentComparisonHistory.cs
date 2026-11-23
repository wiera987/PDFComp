using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Security;
using System.Threading;
using System.Xml;
using System.Xml.Linq;

namespace PDFComp
{
    internal sealed class RecentComparison
    {
        internal RecentComparison(string left, string right)
        {
            Left = left;
            Right = right;
        }

        internal string Left { get; }
        internal string Right { get; }

        internal bool Matches(RecentComparison other) => SameAddress(Left, other.Left) && SameAddress(Right, other.Right);

        private static bool SameAddress(string first, string second)
        {
            var comparison = new Uri(first).IsFile ? StringComparison.OrdinalIgnoreCase : StringComparison.Ordinal;
            return string.Equals(first, second, comparison);
        }
    }

    internal sealed class RecentComparisonHistory
    {
        internal const int Capacity = 5;
        private const int SharingViolationHResult = unchecked((int)0x80070020);
        private const int WriteLockTimeoutMilliseconds = 250;
        private static readonly char[] InvalidPathChars = Path.GetInvalidPathChars();
        private readonly string filePath;

        internal RecentComparisonHistory(string filePath)
        {
            this.filePath = filePath;
        }

        private string WriteLockPath => filePath + ".lock";

        internal IReadOnlyList<RecentComparison> Read()
        {
            try
            {
                return ReadFile(waitForWriter: true);
            }
            catch (Exception error) when (IsStorageFailure(error))
            {
                Trace.TraceWarning("Unable to read recent comparisons ({0}, 0x{1:X8}).", error.GetType().Name, error.HResult);
                return Array.Empty<RecentComparison>();
            }
        }

        internal void Record(string left, string right)
        {
            if (!IsSupportedAddress(left) || !IsSupportedAddress(right))
            {
                return;
            }

            var pair = new RecentComparison(left, right);
            TryUpdate(pairs =>
            {
                if (pairs.Count > 0 && pair.Matches(pairs[0]))
                {
                    return false;
                }

                pairs.RemoveAll(pair.Matches);
                pairs.Insert(0, pair);
                return true;
            });
        }

        internal bool TryRemove(RecentComparison pair) => TryUpdate(pairs => pairs.RemoveAll(pair.Matches) > 0);

        // Hold the write lock from reading the latest history through replacing the file.
        private bool TryUpdate(Func<List<RecentComparison>, bool> change)
        {
            try
            {
                Directory.CreateDirectory(Path.GetDirectoryName(filePath));
                using (var writeLock = TryOpenWriteLock())
                {
                    if (writeLock == null)
                    {
                        Trace.TraceWarning("Timed out waiting to save recent comparisons.");
                        return false;
                    }

                    var pairs = ReadFile();
                    if (change(pairs))
                    {
                        SaveFile(pairs.Take(Capacity));
                    }
                    return true;
                }
            }
            catch (Exception error) when (IsStorageFailure(error))
            {
                Trace.TraceWarning("Unable to save recent comparisons ({0}, 0x{1:X8}).", error.GetType().Name, error.HResult);
                return false;
            }
        }

        private List<RecentComparison> ReadFile(bool waitForWriter = false)
        {
            var pairs = new List<RecentComparison>();
            try
            {
                using (var stream = new FileStream(filePath, FileMode.Open, FileAccess.Read, FileShare.Read | FileShare.Delete))
                using (var reader = XmlReader.Create(stream))
                {
                    var root = XElement.Load(reader);
                    if (root.Name != "recentComparisons")
                    {
                        return pairs;
                    }

                    foreach (var element in root.Elements("pair"))
                    {
                        string left = ReadAddress(element, "left");
                        string right = ReadAddress(element, "right");
                        if (!IsSupportedAddress(left) || !IsSupportedAddress(right))
                        {
                            continue;
                        }

                        var pair = new RecentComparison(left, right);
                        if (!pairs.Any(pair.Matches))
                        {
                            pairs.Add(pair);
                        }
                        if (pairs.Count == Capacity)
                        {
                            break;
                        }
                    }
                }
            }
            catch (Exception error) when (waitForWriter && IsFileAccessFailure(error) && File.Exists(WriteLockPath))
            {
                // If replacement interrupts a read, wait briefly for the writer and try once more.
                using (TryOpenWriteLock())
                {
                    return ReadFile(waitForWriter: false);
                }
            }
            catch (Exception error) when (error is FileNotFoundException || error is DirectoryNotFoundException || error is XmlException)
            {
                // Start with an empty history when the file is absent or invalid XML.
            }
            return pairs;
        }

        private static string ReadAddress(XElement pair, string name) =>
            (string)pair.Attribute(name) ?? XmlConvert.DecodeName((string)pair.Attribute(name + "Encoded"));

        private static XAttribute WriteAddress(string name, string address)
        {
            try
            {
                return new XAttribute(name, XmlConvert.VerifyXmlChars(address));
            }
            catch (XmlException)
            {
                // Keep the original address when it contains a character XML cannot store directly.
                return new XAttribute(name + "Encoded", XmlConvert.EncodeName(address));
            }
        }

        // Write the complete history before publishing it under the final name.
        private void SaveFile(IEnumerable<RecentComparison> pairs)
        {
            string tempPath = filePath + ".tmp";
            try
            {
                new XElement("recentComparisons", pairs.Select(pair => new XElement("pair",
                    WriteAddress("left", pair.Left), WriteAddress("right", pair.Right)))).Save(tempPath);
                ReplaceHistoryFile(tempPath);
            }
            finally
            {
                File.Delete(tempPath);
            }
        }

        private void ReplaceHistoryFile(string tempPath)
        {
            // Use the same directory for both files and allow a reader to release a conflicting handle.
            for (int attempt = 0; ; attempt++)
            {
                try
                {
                    if (File.Exists(filePath))
                    {
                        File.Replace(tempPath, filePath, null);
                    }
                    else
                    {
                        File.Move(tempPath, filePath);
                    }
                    return;
                }
                catch (Exception error) when (attempt < 4 && IsFileAccessFailure(error))
                {
                    Thread.Sleep(20 * (attempt + 1));
                }
            }
        }

        // Writers across sessions share this file. Closing the handle frees the lock and keeps the file in place.
        private FileStream TryOpenWriteLock()
        {
            var timer = Stopwatch.StartNew();
            while (true)
            {
                try
                {
                    return new FileStream(WriteLockPath, FileMode.OpenOrCreate, FileAccess.ReadWrite, FileShare.None);
                }
                catch (IOException error) when (error.HResult == SharingViolationHResult)
                {
                    long remaining = WriteLockTimeoutMilliseconds - timer.ElapsedMilliseconds;
                    if (remaining <= 0)
                    {
                        return null;
                    }
                    Thread.Sleep((int)Math.Min(remaining, 20));
                }
            }
        }

        private static bool IsSupportedAddress(string address)
        {
            return Uri.TryCreate(address, UriKind.Absolute, out var uri) &&
                (uri.IsFile ? address.IndexOfAny(InvalidPathChars) < 0 :
                    uri.Scheme == Uri.UriSchemeHttp || uri.Scheme == Uri.UriSchemeHttps);
        }

        private static bool IsFileAccessFailure(Exception error) => error is IOException || error is UnauthorizedAccessException;

        private static bool IsStorageFailure(Exception error) => IsFileAccessFailure(error) || error is SecurityException;
    }
}
