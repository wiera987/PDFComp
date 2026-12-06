using System;
using System.IO;
using System.Runtime.InteropServices;
using System.Windows.Forms;

namespace PDFComp
{
    /// <summary>
    /// Uses the Windows file picker while retaining the typed name separately from its result.
    /// Reports a typed URL separately so callers do not use the Shell's cache path.
    /// </summary>
    internal static class LocalPdfDialog
    {
        private const uint FosSupportStreamableItems = 0x80000000;

        internal static (string FileName, string Address) Show(IWin32Window owner, string lastLocalFile, string title = null)
        {
            var dialog = (IFileDialog)Activator.CreateInstance(Type.GetTypeFromCLSID(
                new Guid("DC1C5A9C-E88A-4DDE-A5A1-60F82A20AEF7")));
            uint cookie = 0;
            bool advised = false;
            try
            {
                // Require an existing file and keep shortcuts as files, rather than opening their targets.
                // Skip the Shell's download so the caller can open the original URL.
                dialog.SetOptions(0x8 | 0x40 | 0x800 | 0x1000 | 0x100000 | FosSupportStreamableItems);
                dialog.SetTitle(title ?? UiLanguages.Text("Panel.BrowseTitle", "Select a PDF file"));
                dialog.SetFileTypes(2, new[]
                {
                    new FilterSpec { Name = UiLanguages.Text("Panel.PdfFilter", "PDF files (*.pdf)"), Pattern = "*.pdf" },
                    new FilterSpec { Name = UiLanguages.Text("Common.AllFilesFilter", "All files (*.*)|*.*").Split('|')[0], Pattern = "*.*" }
                });
                dialog.SetDefaultExtension("pdf");
                if (!string.IsNullOrEmpty(lastLocalFile))
                {
                    string folder = Path.GetDirectoryName(lastLocalFile);
                    if (Directory.Exists(folder))
                    {
                        Guid iid = typeof(IShellItem).GUID;
                        if (SHCreateItemFromParsingName(folder, IntPtr.Zero, ref iid, out var item) >= 0)
                        {
                            try { dialog.SetFolder(item); }
                            finally { Marshal.ReleaseComObject(item); }
                        }
                    }
                    dialog.SetFileName(Path.GetFileName(lastLocalFile));
                }

                var events = new DialogEvents();
                dialog.Advise(events, out cookie);
                advised = true;
                int result = dialog.Show(owner?.Handle ?? IntPtr.Zero);
                if (events.Address != null)
                {
                    return (null, events.Address);
                }
                if (result == unchecked((int)0x800704C7))
                {
                    return (null, null);
                }
                Marshal.ThrowExceptionForHR(result);
                dialog.GetResult(out var selected);
                try
                {
                    selected.GetDisplayName(0x80058000, out string path); // SIGDN_FILESYSPATH
                    return (path, null);
                }
                finally
                {
                    Marshal.ReleaseComObject(selected);
                }
            }
            finally
            {
                if (advised)
                {
                    dialog.Unadvise(cookie);
                }
                Marshal.ReleaseComObject(dialog);
            }
        }

        private static bool IsRemoteAddress(string text)
        {
            text = PdfSource.NormalizeSource(text);
            return Uri.TryCreate(text, UriKind.Absolute, out var uri) && !uri.IsFile;
        }

        [ComVisible(true), ClassInterface(ClassInterfaceType.None)]
        private sealed class DialogEvents : IFileDialogEvents
        {
            internal string Address;

            public int OnFileOk(IFileDialog dialog)
            {
                dialog.GetFileName(out string text);
                if (IsRemoteAddress(text))
                {
                    Address = PdfSource.NormalizeSource(text);
                    // Close has no file result. The caller must use Address, never GetResult.
                    dialog.Close(0);
                }
                return 0;
            }

            public int OnFolderChanging(IFileDialog dialog, IShellItem folder)
            {
                try
                {
                    folder.GetDisplayName(0x80068000, out string address); // SIGDN_URL
                    if (IsRemoteAddress(address))
                    {
                        Address = address;
                        dialog.Close(0);
                        return 1;
                    }
                }
                catch (COMException)
                {
                    // Virtual folders such as This PC do not necessarily have a URL.
                }
                return 0;
            }

            public int OnFolderChange(IFileDialog dialog) { return 0; }
            public int OnSelectionChange(IFileDialog dialog) { return 0; }
            public int OnShareViolation(IFileDialog dialog, IShellItem item, out uint response) { response = 0; return 0; }
            public int OnTypeChange(IFileDialog dialog) { return 0; }
            public int OnOverwrite(IFileDialog dialog, IShellItem item, out uint response) { response = 0; return 0; }
        }

        [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
        private struct FilterSpec
        {
            [MarshalAs(UnmanagedType.LPWStr)] public string Name;
            [MarshalAs(UnmanagedType.LPWStr)] public string Pattern;
        }

        // Native COM vtables include unused members to preserve the SDK method order.
        [ComImport, Guid("42F85136-DB7E-439C-85F1-E4075D135FC8"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
        private interface IFileDialog
        {
            [PreserveSig] int Show(IntPtr owner);
            void SetFileTypes(uint count, [MarshalAs(UnmanagedType.LPArray, SizeParamIndex = 0)] FilterSpec[] types);
            void SetFileTypeIndex(uint index);
            void GetFileTypeIndex(out uint index);
            void Advise(IFileDialogEvents events, out uint cookie);
            void Unadvise(uint cookie);
            void SetOptions(uint options);
            void GetOptions(out uint options);
            void SetDefaultFolder(IShellItem folder);
            void SetFolder(IShellItem folder);
            void GetFolder(out IShellItem folder);
            void GetCurrentSelection(out IShellItem item);
            void SetFileName([MarshalAs(UnmanagedType.LPWStr)] string name);
            void GetFileName([MarshalAs(UnmanagedType.LPWStr)] out string name);
            void SetTitle([MarshalAs(UnmanagedType.LPWStr)] string title);
            void SetOkButtonLabel([MarshalAs(UnmanagedType.LPWStr)] string label);
            void SetFileNameLabel([MarshalAs(UnmanagedType.LPWStr)] string label);
            void GetResult(out IShellItem item);
            void AddPlace(IShellItem item, uint placement);
            void SetDefaultExtension([MarshalAs(UnmanagedType.LPWStr)] string extension);
            void Close(int result);
            void SetClientGuid(ref Guid guid);
            void ClearClientData();
            void SetFilter(IntPtr filter);
        }

        [ComVisible(true), ComImport, Guid("973510DB-7D7F-452B-8975-74A85828D354"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
        private interface IFileDialogEvents
        {
            [PreserveSig] int OnFileOk(IFileDialog dialog);
            [PreserveSig] int OnFolderChanging(IFileDialog dialog, IShellItem folder);
            [PreserveSig] int OnFolderChange(IFileDialog dialog);
            [PreserveSig] int OnSelectionChange(IFileDialog dialog);
            [PreserveSig] int OnShareViolation(IFileDialog dialog, IShellItem item, out uint response);
            [PreserveSig] int OnTypeChange(IFileDialog dialog);
            [PreserveSig] int OnOverwrite(IFileDialog dialog, IShellItem item, out uint response);
        }

        [ComImport, Guid("43826D1E-E718-42EE-BC55-A1E261C37BFE"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
        private interface IShellItem
        {
            void BindToHandler(IntPtr context, ref Guid handler, ref Guid iid, out IntPtr result);
            void GetParent(out IShellItem parent);
            void GetDisplayName(uint kind, [MarshalAs(UnmanagedType.LPWStr)] out string name);
            void GetAttributes(uint mask, out uint attributes);
            void Compare(IShellItem item, uint hint, out int order);
        }

        [DllImport("shell32.dll", CharSet = CharSet.Unicode, PreserveSig = true)]
        private static extern int SHCreateItemFromParsingName(string path, IntPtr context, ref Guid iid, out IShellItem item);
    }
}
