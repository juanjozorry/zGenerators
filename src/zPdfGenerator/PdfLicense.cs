using iText.Licensing.Base;
using System;
using System.IO;

namespace zPdfGenerator
{
    /// <summary>
    /// Initializes the iText license shared by the PDF generators.
    /// </summary>
    public static class PdfLicense
    {
        private static readonly object SyncRoot = new();
        private static string? _loadedLicensePath;

        /// <summary>
        /// Loads the commercial iText license at application startup, before using iText.
        /// </summary>
        /// <remarks>Once loaded, repeated calls with the same resolved path have no effect.</remarks>
        /// <param name="licensePath">The path to the iText license file.</param>
        /// <exception cref="ArgumentException">The path is empty or invalid.</exception>
        /// <exception cref="FileNotFoundException">The license file does not exist.</exception>
        /// <exception cref="InvalidOperationException">A license has already been loaded from a different path.</exception>
        public static void Initialize(string licensePath)
        {
            if (string.IsNullOrWhiteSpace(licensePath))
                throw new ArgumentException("License path cannot be null or empty.", nameof(licensePath));

            var fullPath = Path.GetFullPath(licensePath);

            lock (SyncRoot)
            {
                if (_loadedLicensePath == fullPath)
                    return;

                if (_loadedLicensePath is not null)
                    throw new InvalidOperationException("The iText license has already been loaded from a different path.");

                using var licenseFile = File.OpenRead(fullPath);
                LicenseKey.LoadLicenseFile(licenseFile);
                _loadedLicensePath = fullPath;
            }
        }
    }
}
