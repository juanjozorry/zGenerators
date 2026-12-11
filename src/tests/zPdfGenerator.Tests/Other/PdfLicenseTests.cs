using System;
using System.IO;
using Xunit;

namespace zPdfGenerator.Tests.Other
{
    public class PdfLicenseTests
    {
        [Theory]
        [InlineData("")]
        [InlineData(" ")]
        public void Initialize_RejectsBlankPath(string licensePath)
        {
            Assert.Throws<ArgumentException>("licensePath", () => PdfLicense.Initialize(licensePath));
        }

        [Fact]
        public void Initialize_CanRetryAfterMissingFile()
        {
            var missingPath = Path.Combine(Path.GetTempPath(), $"{Guid.NewGuid():N}.json");

            Assert.Throws<FileNotFoundException>(() => PdfLicense.Initialize(missingPath));
            Assert.Throws<FileNotFoundException>(() => PdfLicense.Initialize(missingPath));
        }
    }
}
