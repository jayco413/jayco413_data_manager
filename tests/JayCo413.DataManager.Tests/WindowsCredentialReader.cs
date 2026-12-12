using System;
using System.Runtime.InteropServices;

namespace JayCo413.DataManager.Tests
{
    /// <summary>
    /// Reads a generic credential's secret from Windows Credential Manager through <c>CredRead</c>.
    /// </summary>
    /// <remarks>
    /// The secret is returned to the caller only; nothing here prints, logs or caches it.
    /// </remarks>
    internal static class WindowsCredentialReader
    {
        private const int CredentialTypeGeneric = 1;
        private const int ErrorNotFound = 1168;

        /// <summary>
        /// Returns the secret stored for a generic credential target, or <c>null</c> when the target does not exist
        /// or the platform is not Windows.
        /// </summary>
        /// <param name="targetName">The generic credential target name.</param>
        /// <returns>The secret, or <c>null</c>.</returns>
        /// <exception cref="InvalidOperationException">Thrown when the credential store returns an unexpected error.</exception>
        public static string? ReadGenericSecret(string targetName)
        {
            if (!OperatingSystem.IsWindows())
            {
                return null;
            }

            if (!CredRead(targetName, CredentialTypeGeneric, 0, out var credentialPointer))
            {
                var error = Marshal.GetLastWin32Error();
                if (error == ErrorNotFound)
                {
                    return null;
                }

                throw new InvalidOperationException(
                    $"Windows Credential Manager could not read target '{targetName}' (Win32 error {error}).");
            }

            try
            {
                var credential = Marshal.PtrToStructure<NativeCredential>(credentialPointer);
                if (credential.CredentialBlob == IntPtr.Zero || credential.CredentialBlobSize == 0)
                {
                    return null;
                }

                // Generic credentials written by cmdkey and the Credential Manager UI hold UTF-16 text.
                return Marshal.PtrToStringUni(credential.CredentialBlob, credential.CredentialBlobSize / 2);
            }
            finally
            {
                CredFree(credentialPointer);
            }
        }

        [DllImport("advapi32.dll", EntryPoint = "CredReadW", CharSet = CharSet.Unicode, SetLastError = true)]
        private static extern bool CredRead(string target, int type, int reservedFlag, out IntPtr credentialPointer);

        [DllImport("advapi32.dll", SetLastError = false)]
        private static extern void CredFree(IntPtr buffer);

        [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
        private struct NativeCredential
        {
            public int Flags;
            public int Type;
            public IntPtr TargetName;
            public IntPtr Comment;
            public System.Runtime.InteropServices.ComTypes.FILETIME LastWritten;
            public int CredentialBlobSize;
            public IntPtr CredentialBlob;
            public int Persist;
            public int AttributeCount;
            public IntPtr Attributes;
            public IntPtr TargetAlias;
            public IntPtr UserName;
        }
    }
}
