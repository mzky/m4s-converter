using System;
using System.Runtime.InteropServices;
using System.Windows.Forms;

namespace M4SConverter
{
    internal static class FolderPicker
    {
        private const uint FosPickFolders = 0x00000020;
        private const uint FosForceFileSystem = 0x00000040;
        private const uint FosPathMustExist = 0x00000800;
        private const uint SigdnFileSysPath = 0x80058000;

        public static string Pick(IWin32Window owner, string title, string initialPath)
        {
            try
            {
                IFileOpenDialog dialog = (IFileOpenDialog)new FileOpenDialog();
                uint options;
                dialog.GetOptions(out options);
                dialog.SetOptions(options | FosPickFolders | FosForceFileSystem | FosPathMustExist);
                dialog.SetTitle(title);
                dialog.SetOkButtonLabel("选择此文件夹");

                if (!string.IsNullOrEmpty(initialPath) && System.IO.Directory.Exists(initialPath))
                {
                    IShellItem folder;
                    Guid shellItemGuid = typeof(IShellItem).GUID;
                    if (Shell32.SHCreateItemFromParsingName(initialPath, IntPtr.Zero,
                            ref shellItemGuid, out folder) == 0)
                    {
                        dialog.SetFolder(folder);
                        Marshal.ReleaseComObject(folder);
                    }
                }

                int result = dialog.Show(owner == null ? IntPtr.Zero : owner.Handle);
                if (result != 0)
                {
                    return null;
                }

                IShellItem item;
                dialog.GetResult(out item);
                IntPtr buffer;
                item.GetDisplayName(SigdnFileSysPath, out buffer);
                string path = Marshal.PtrToStringUni(buffer);
                Marshal.FreeCoTaskMem(buffer);
                Marshal.ReleaseComObject(item);
                Marshal.ReleaseComObject(dialog);
                return path;
            }
            catch
            {
                using (FolderBrowserDialog fallback = new FolderBrowserDialog())
                {
                    fallback.Description = title;
                    fallback.ShowNewFolderButton = true;
                    if (!string.IsNullOrEmpty(initialPath) && System.IO.Directory.Exists(initialPath))
                    {
                        fallback.SelectedPath = initialPath;
                    }
                    return fallback.ShowDialog(owner) == DialogResult.OK
                        ? fallback.SelectedPath
                        : null;
                }
            }
        }

        internal static bool SelfTest(string initialPath)
        {
            try
            {
                IFileOpenDialog dialog = (IFileOpenDialog)new FileOpenDialog();
                uint options;
                dialog.GetOptions(out options);
                dialog.SetOptions(options | FosPickFolders | FosForceFileSystem | FosPathMustExist);
                dialog.SetTitle("选择文件夹");
                dialog.SetOkButtonLabel("选择此文件夹");

                Guid shellItemGuid = typeof(IShellItem).GUID;
                IShellItem folder;
                int hr = Shell32.SHCreateItemFromParsingName(initialPath, IntPtr.Zero,
                    ref shellItemGuid, out folder);
                if (hr != 0 || folder == null)
                {
                    Marshal.ReleaseComObject(dialog);
                    return false;
                }
                dialog.SetFolder(folder);
                Marshal.ReleaseComObject(folder);
                Marshal.ReleaseComObject(dialog);
                return true;
            }
            catch
            {
                return false;
            }
        }

        [ComImport]
        [Guid("DC1C5A9C-E88A-4dde-A5A1-60F82A20AEF7")]
        private class FileOpenDialog
        {
        }

        [ComImport]
        [Guid("d57c7288-d4ad-4768-be02-9d969532d960")]
        [InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
        private interface IFileOpenDialog
        {
            [PreserveSig]
            int Show(IntPtr parent);

            void SetFileTypes(uint cFileTypes, IntPtr rgFilterSpec);
            void SetFileTypeIndex(uint iFileType);
            void GetFileTypeIndex(out uint piFileType);
            void Advise(IntPtr pfde, out uint pdwCookie);
            void Unadvise(uint dwCookie);
            void SetOptions(uint fos);
            void GetOptions(out uint pfos);
            void SetDefaultFolder(IShellItem psi);
            void SetFolder(IShellItem psi);
            void GetFolder(out IShellItem ppsi);
            void GetCurrentSelection(out IShellItem ppsi);
            void SetFileName([MarshalAs(UnmanagedType.LPWStr)] string pszName);
            void GetFileName([MarshalAs(UnmanagedType.LPWStr)] out string pszName);
            void SetTitle([MarshalAs(UnmanagedType.LPWStr)] string pszTitle);
            void SetOkButtonLabel([MarshalAs(UnmanagedType.LPWStr)] string pszText);
            void SetFileNameLabel([MarshalAs(UnmanagedType.LPWStr)] string pszLabel);
            void GetResult(out IShellItem ppsi);
            void AddPlace(IShellItem psi, int fdap);
            void SetDefaultExtension([MarshalAs(UnmanagedType.LPWStr)] string pszDefaultExtension);
            void Close(int hr);
            void SetClientGuid(ref Guid guid);
            void ClearClientData();
            void SetFilter(IntPtr pFilter);
            void GetResults(out IntPtr ppenum);
            void GetSelectedItems(out IntPtr ppenum);
        }

        [ComImport]
        [Guid("43826d1e-e718-42ee-bc55-a1e261c37bfe")]
        [InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
        private interface IShellItem
        {
            void BindToHandler(IntPtr pbc, ref Guid bhid, ref Guid riid, out IntPtr ppv);
            void GetParent(out IShellItem ppsi);
            void GetDisplayName(uint sigdnName, out IntPtr ppszName);
            void GetAttributes(uint sfgaoMask, out uint psfgaoAttribs);
            void Compare(IShellItem psi, uint hint, out int piOrder);
        }

        private static class Shell32
        {
            [DllImport("shell32.dll", CharSet = CharSet.Unicode, PreserveSig = true)]
            public static extern int SHCreateItemFromParsingName(
                [MarshalAs(UnmanagedType.LPWStr)] string pszPath,
                IntPtr pbc,
                ref Guid riid,
                out IShellItem ppv);
        }
    }
}
