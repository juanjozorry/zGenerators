using System;
using System.IO;
using System.Threading;
using zPdfGenerator.Html;
using zPdfGenerator.Tests.PostProcessors;

namespace zPdfGenerator.Tests.Html
{
    public class HtmlToPdfConverterTests
    {
        [Fact]
        public void ConvertHtmlToPDF_Throws_WhenHtmlIsNull()
        {
            var converter = new HtmlToPdfConverter();

            Assert.Throws<NullReferenceException>(() =>
                converter.ConvertHtmlToPDF(null!, Path.GetTempPath(), CancellationToken.None));
        }

        [Fact]
        public void ConvertHtmlToPDF_ReturnsPdfBytes()
        {
            var converter = new HtmlToPdfConverter();
            var html = "<html><body><p>Hello</p></body></html>";

            var bytes = converter.ConvertHtmlToPDF(html, Path.GetTempPath(), CancellationToken.None);

            Assert.NotNull(bytes);
            Assert.NotEmpty(bytes);
        }

        [Fact]
        public void ConvertHtmlToPDF_Throws_WhenCancelled()
        {
            var converter = new HtmlToPdfConverter();
            var html = "<html><body><p>Hello</p></body></html>";

            using var cts = new CancellationTokenSource();
            cts.Cancel();

            Assert.Throws<OperationCanceledException>(() =>
                converter.ConvertHtmlToPDF(html, Path.GetTempPath(), cts.Token));
        }

        [Theory]
        [InlineData("file", false)]
        [InlineData("https", true)]
        public void ConvertHtmlToPDF_AppliesResourcePolicyToExternalStylesheet(string allowedScheme, bool containsStyledText)
        {
            var stylesheetPath = Path.Combine(Path.GetTempPath(), $"zpdf-{Guid.NewGuid():N}.css");
            try
            {
                File.WriteAllText(stylesheetPath, ".hidden { display: none; }");
                var stylesheetUri = new Uri(stylesheetPath).AbsoluteUri;
                var html = $"<html><head><link rel='stylesheet' href='{stylesheetUri}'></head>" +
                           "<body><p>Visible paragraph</p><p class='hidden'>Styled paragraph</p></body></html>";
                var policy = new HtmlResourceAccessPolicy().AllowSchemes(allowedScheme);
                var converter = new HtmlToPdfConverter();

                var bytes = converter.ConvertHtmlToPDF(html, Path.GetTempPath(), policy, CancellationToken.None);
                var text = TestHelpers.ExtractPageText(bytes);

                Assert.Contains("Visible paragraph", text);
                Assert.Equal(containsStyledText, text.Contains("Styled paragraph", StringComparison.Ordinal));
            }
            finally
            {
                File.Delete(stylesheetPath);
            }
        }
    }
}
