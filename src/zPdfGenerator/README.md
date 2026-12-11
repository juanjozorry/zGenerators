# zPdfGenerator

![License: MIT](https://img.shields.io/badge/License-MIT-blue.svg)
![NuGet](https://img.shields.io/nuget/v/zPdfGenerator?color=blue)
![NuGet (pre)](https://img.shields.io/nuget/vpre/zPdfGenerator?label=nuget-pre&color=orange)


A lightweight, fluent, and extensible PDF generation toolkit for .NET.
It provides template-based PDF generation, PDF merging, and an extensible post-processing pipeline.

## Table of Contents

- [Features](#features)
- [Installation](#installation)
- [Generators](#generators)
  - [FormPdfGenerator](#formpdfgenerator)
  - [FluidHtmlPdfGenerator](#fluidhtmlpdfgenerator)
  - [PdfMergeGenerator](#pdfmergegenerator)
- [Post-Processing Pipeline](#post-processing-pipeline)
  - [Available Post-Processors](#available-post-processors)
- [Requirements](#requirements)
- [Security Notes](#security-notes)
- [Testing](#testing)
- [Troubleshooting](#troubleshooting)
- [License](#license)
- [Contributing](#contributing)
- [Support](#support)

---

## Features

### Shared features of the template generators

* Fluent API with strongly-typed placeholders
* Automatic culture-aware formatting (dates, numbers, currencies)
* Extensible architecture with post-processing pipeline
* Built-in logging via ILogger<T>
* Supports cancellation tokens
* Fully testable and mockable

---

## Installation

```bash
dotnet add package zPdfGenerator
```

### Licensing note (iText)

zPdfGenerator depends on iText packages, which are dual-licensed (AGPL/commercial).
Ensure your usage complies with iText's license terms.

For commercial use, initialize the license at application startup before calling any iText API. The form and HTML generators share this license.

```csharp
using zPdfGenerator;

PdfLicense.Initialize("/path/to/itextkey.json");
```

Move existing calls to `UseLicenseFile` and any `licensePath` arguments passed to `GeneratePdf` to this startup call. A configured file that cannot be loaded raises an error at startup. For AGPL use, omit the initialization call.

The PDF sample app and TemplatePreview read the optional `ITEXT_LICENSE_PATH` environment variable at startup.

### Required for FormPdfGenerator

```bash
dotnet add package itext
dotnet add package itext.forms
dotnet add package itext.bouncy-castle-adapter
```

### Required for FluidHtmlPdfGenerator

```bash
dotnet add package itext.pdfhtml
dotnet add package FluidCore
```

---

## Generators

### FormPdfGenerator

Fills existing PDF form templates (AcroForms) with strongly typed data models using a fluent builder and placeholder mapping.

#### Example Model

```csharp
public class CustomerInfo
{
    public string Name { get; set; }
    public DateTime? BirthDate { get; set; }
    public decimal? Balance { get; set; }
    public decimal? Total { get; set; }
    public string Currency { get; set; }
}
```

#### Simple Example

```csharp
var pdf = new FormPdfGenerator(logger);

byte[] bytes = pdf.GeneratePdf<CustomerInfo>(builder =>
{
    builder
        .UseTemplatePath("templates/Contract.pdf")
        .UseCulture(new CultureInfo("es-ES"))
        .SetData(customer)

        .AddText("Name", c => c.Name)
        .AddDate("BirthDate", c => c.BirthDate, "dd/MM/yyyy")
        .AddNumeric("Balance", c => c.Balance, "N2")
        .AddNumericAndText(
            "TotalWithCurrency",
            c => new NumericAndTextValue(c.Total, c.Currency))

        .AddFormElementsToRemove("OptionalSignature");
});
```

### FluidHtmlPdfGenerator

Generates PDF documents from Fluid HTML templates and a strongly typed model.

#### Example

The examples use an `Invoice` model with `Name` and `Total` properties.

```csharp
var pdf = new FluidHtmlTemplatePdfGenerator(logger, new HtmlToPdfConverter());

byte[] output = pdf.GeneratePdf<Invoice>(builder =>
{
    builder
        .UseTemplatePath("templates/Invoice.html")
        .SetData(model)
        .AddText("CustomerName", m => m.Name)
        .AddNumeric("Total", m => m.Total);
});
```

#### Logging and Resource Access Options

You can control rendered HTML logging and restrict external resource loading (images, CSS, etc.) during HTML → PDF conversion.

```csharp
var resourcePolicy = new HtmlResourceAccessPolicy()
    .AllowSchemes("file", "https")
    .AllowHosts("cdn.example.com");

byte[] output = pdf.GeneratePdf<Invoice>(builder =>
{
    builder
        .UseTemplatePath("templates/Invoice.html")
        .SetData(model)
        .UseRenderedHtmlLogging(false)
        .UseRenderedHtmlLogMaxLength(2000)
        .UseResourceAccessPolicy(resourcePolicy)
        .AddText("CustomerName", m => m.Name)
        .AddNumeric("Total", m => m.Total);
});
```

Notes:
- `LogRenderedHtml` defaults to true (debug level). Disable it in production if templates contain sensitive data.
- Resource allowlists are optional; if not set, the converter keeps the default iText behavior.

### PdfMergeGenerator

Combines existing PDF documents into a single PDF. `GeneratePdf` copies every page from each source in the order you supply the documents. Use it to assemble a report with a cover and appendices or to combine PDFs generated by `FormPdfGenerator` and `FluidHtmlTemplatePdfGenerator`.

- Pass one or more readable PDFs as `IEnumerable<byte[]>`. The method returns the merged PDF as a `byte[]` that you can save or return from an application.
- AcroForm fields remain editable. When names conflict across documents, fields from the later document receive a numeric suffix so their values stay independent.
- Pass a `CancellationToken` to cancel between documents. The method rejects an empty collection and any source without data or pages.

Apply digital signatures to the final document after merging.

#### Example

```csharp
using System.IO;
using zPdfGenerator;

var documents = new[]
{
    File.ReadAllBytes("cover.pdf"),
    File.ReadAllBytes("report.pdf"),
    File.ReadAllBytes("appendix.pdf")
};

var generator = new PdfMergeGenerator();
byte[] mergedPdf = generator.GeneratePdf(documents);

File.WriteAllBytes("complete-report.pdf", mergedPdf);
```

The output starts with the cover, followed by every page of the report and the appendix.

---

## Post-Processing Pipeline

zPdfGenerator supports a composable post-processing pipeline that operates on the generated PDF bytes.
Each post-processor implements the following interface:

```csharp
public interface IPostProcessor
{
    bool LastPostProcessor { get; }
    byte[] Process(byte[] pdfData, CancellationToken cancellationToken);
}
```

Post-processors can be chained and executed in order. A single post-processor can be marked as `LastPostProcessor` (typically the digital signature), which is always executed at the end.

---

### Available Post-Processors

#### 1. DocumentClassifierPostProcessor

Adds document classification information using PDF metadata only (no visual changes).

**Use cases**:

* Allow users to see classification in Acrobat Reader (File → Properties)
* Enable downstream systems (DLP, indexing, compliance) to detect sensitivity

**Metadata written**:

* Subject (e.g. `Classification: Confidential`)
* Keywords (e.g. `classification=confidential`)
* Custom fields: `Classification`, `SI_DATA`

**Using the builder API**:

```csharp
var pdfBytes = pdf.GeneratePdf<Invoice>(builder =>
{
    builder
        .UseTemplatePath("templates/Invoice.html")
        .SetData(model)
        .AddText("CustomerName", m => m.Name)
        .AddNumeric("Total", m => m.Total)

        // Post-processing
        .AddPostDocumentClassifier(
            ClassificationEnum.Internal,
            new Dictionary<string, string>
            {
                ["Department"] = "Finance",
                ["System"] = "ERP"
            });
});
```

Reserved keys such as `Classification` and `SI_DATA` cannot be overridden.

---

#### 2. PasswordProtectPostProcessor

Encrypts the PDF using a user password and an owner (master) password.

**Behavior**:

* The document cannot be opened without a password
* User password allows reading
* Owner password allows full control

**Using the builder API**:

```csharp
var pdfBytes = pdf.GeneratePdf<Invoice>(builder =>
{
    builder
        .UseTemplatePath("templates/Invoice.html")
        .SetData(model)
        .AddText("CustomerName", m => m.Name)
        .AddNumeric("Total", m => m.Total)

        // Post-processing
        .AddPostPasswordProtect(
            masterPassword: "owner-secret",
            userPassword: "user-secret");
});
```

This post-processor must be executed before digital signing.

---

#### 3. PfxDigitalSignaturePostProcessor

Applies a digital signature to the PDF using a PFX (PKCS#12) certificate.

**Key points**:

* Must be the last post-processor in the pipeline
* Uses append mode to preserve previous changes
* Supports visible and invisible signatures

**Using the builder API**:

```csharp
var signatureOptions = new PdfSignatureOptions(
    pfxPassword: "secret",
    fieldName: "Signature1",
    visible: false
);

var pfxBytes = File.ReadAllBytes("certificate.pfx");
var pdfBytes = pdf.GeneratePdf<Invoice>(builder =>
{
    builder
        .UseTemplatePath("templates/Invoice.html")
        .SetData(model)
        .AddText("CustomerName", m => m.Name)
        .AddNumeric("Total", m => m.Total)

        // Classification
        .AddPostDocumentClassifier(
            ClassificationEnum.Confidential,
            new Dictionary<string, string> { ["Department"] = "Finance" })

        // Digital signature (always last)
        .AddPostPfxDigitalSignature(pfxBytes, signatureOptions);
});
```

The resulting PDF can be validated in Acrobat Reader (Signature Panel).

---

## Requirements

* netstandard2.1 or higher
* iText 9.x
* BouncyCastle adapter
* A fillable PDF AcroForm template (FormPdfGenerator)
* A Fluid HTML template and CSS (FluidHtmlPdfGenerator)

---

## Security Notes

- Do not render untrusted HTML or template paths without a resource allowlist.
- Disable rendered HTML logging in production if templates contain sensitive data.
- When using password protection and signatures together, apply protection before signing.

---

## Testing

```bash
dotnet test tests/zPdfGenerator.Tests/zPdfGenerator.Tests.csproj
```

Generate coverage:

```bash
dotnet test tests/zPdfGenerator.Tests/zPdfGenerator.Tests.csproj --collect:"XPlat Code Coverage"
```

---

## Troubleshooting

- Missing fields in AcroForm templates are skipped with a warning; check field names and casing.
- HTML resources not loading: verify `basePath` and allowed schemes/hosts.
- Unexpected number/date formatting: set `UseCulture` explicitly and avoid mixing cultures in templates.

---

## License

MIT License for this library.

iText itself is AGPL unless you have a commercial license.

---

## Contributing

1. Fork the repository
2. Create a feature branch
3. Add tests
4. Submit a PR

---

## Support

Open an issue if you need help with:

* Custom placeholders
* HTML template rendering
* Post-processing pipelines
* Digital signatures
* PDF security and compliance
