using iText.Forms;
using iText.Forms.Fields;
using iText.Kernel.Geom;
using iText.Kernel.Pdf;
using iText.Layout;
using iText.Layout.Element;
using zPdfGenerator.Tests.PostProcessors;

namespace zPdfGenerator.Tests.Generators
{
    public class PdfMergeGeneratorTests
    {
        [Fact]
        public void GeneratePdf_PreservesPageOrderAcrossDocuments()
        {
            using var output = new MemoryStream();
            using (var first = new Document(new PdfDocument(new PdfWriter(output))))
            {
                first.Add(new Paragraph("First page"));
                first.Add(new AreaBreak());
                first.Add(new Paragraph("Second page"));
            }

            var result = new PdfMergeGenerator().GeneratePdf(
                new[] { output.ToArray(), TestHelpers.CreateMinimalPdf("Third page") });

            using var merged = new PdfDocument(new PdfReader(new MemoryStream(result)));
            Assert.Equal(3, merged.GetNumberOfPages());
            Assert.Equal("First page", TestHelpers.ExtractPageText(result, 1));
            Assert.Equal("Second page", TestHelpers.ExtractPageText(result, 2));
            Assert.Equal("Third page", TestHelpers.ExtractPageText(result, 3));
        }

        [Fact]
        public void GeneratePdf_KeepsDuplicateFormFieldsIndependent()
        {
            var result = new PdfMergeGenerator().GeneratePdf(
                new[] { CreateForm("Alice"), CreateForm("Carol", "Name_1"), CreateForm("Bob") });

            using var merged = new PdfDocument(new PdfReader(new MemoryStream(result)));
            var fields = PdfAcroForm.GetAcroForm(merged, false).GetAllFormFields();

            Assert.Equal(3, fields.Count);
            Assert.Equal("Alice", fields["Name"].GetValueAsString());
            Assert.Equal("Carol", fields["Name_1"].GetValueAsString());
            Assert.Equal("Bob", fields["Name_2"].GetValueAsString());
        }

        [Fact]
        public void GeneratePdf_RejectsEmptyInputs()
        {
            var generator = new PdfMergeGenerator();

            Assert.Throws<ArgumentException>("documents", () => generator.GeneratePdf(Array.Empty<byte[]>()));
            Assert.Throws<ArgumentException>("documents", () => generator.GeneratePdf(new[] { Array.Empty<byte>() }));
        }

        [Fact]
        public void GeneratePdf_RejectsPreCanceledOperation()
        {
            using var cancellation = new CancellationTokenSource();
            cancellation.Cancel();

            Assert.Throws<OperationCanceledException>(() =>
                new PdfMergeGenerator().GeneratePdf(Array.Empty<byte[]>(), cancellation.Token));
        }

        private static byte[] CreateForm(string value, string name = "Name")
        {
            using var output = new MemoryStream();
            using (var pdf = new PdfDocument(new PdfWriter(output)))
            {
                var page = pdf.AddNewPage();
                var field = new TextFormFieldBuilder(pdf, name)
                    .SetWidgetRectangle(new Rectangle(50, 700, 150, 25))
                    .CreateText();

                PdfAcroForm.GetAcroForm(pdf, true).AddField(field, page);
                field.SetValue(value);
            }

            return output.ToArray();
        }
    }
}
