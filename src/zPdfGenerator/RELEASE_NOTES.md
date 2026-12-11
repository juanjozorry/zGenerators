# Release Notes (zPdfGenerator)

## 0.2.2

- Added `PdfMergeGenerator` to combine PDFs in the supplied order. When two or more source PDFs contain AcroForms with the same field name, the first field keeps its name and later fields receive a numeric suffix, such as `CustomerName_1`. Each field keeps its own value and remains editable in the merged PDF.
- Added tests for page order, conflicting form field names, empty inputs, and cancellation.
- Fixed the TemplatePreview release package to include its `zPdfGenerator` assembly.
- Reorganized the README with a table of contents, a single section for all three generators, and a complete PDF merge example. The post-processing guide follows the generator documentation.

## 0.2.1

- Updated iText Core and its Bouncy Castle adapter to `9.8.1.1`, pdfHTML to `6.3.4`, and the iText licensing library to `4.2.9`.
- Updated `System.Text.Json` to `10.0.16` to address two security advisories. Updated `Microsoft.Extensions.DependencyModel` and `Microsoft.Extensions.Logging.Abstractions` to `10.0.16`.
- Moved the samples, TemplatePreview, and tests to .NET 10 and set the repository SDK to `10.0.405`. The PDF libraries continue to target .NET Standard 2.1.
- Moved commercial iText license loading to `PdfLicense.Initialize(path)` at application startup. Removed `LicensePath` and `UseLicenseFile` from both builders and the `licensePath` parameter from the HTML generator overloads. The PDF sample and TemplatePreview accept `ITEXT_LICENSE_PATH` at startup.
- Updated GitHub Actions to use Node.js 24 and migrated NuGet publication to Trusted Publishing with OIDC.

## 0.2.0

- Fixed release workflows to derive NuGet, assembly, and file versions from the release tag for zPdfGenerator, Charts, and TemplatePreview.
- Corrected the TemplatePreview command to `zpg-templates` in the documentation and added the iText licensing note to the zPdfGenerator README.
- Added release notes and removed the unused User Secrets configuration from the library project.

## 0.1.9
- Adds a lot of tests.
- Fixes README.md.

## 0.1.8
- Added a post processor directive for PDF builders and a few post processors: DocumentClassifierPostProcessor, PasswordProtectPostProcessor, PfxDigitalSignaturePostProcessor.

## 0.1.6
- Created skeleton for zPdfGenerator.Charts. Fixed nuget vulnerable dependencies. Fixed some null warnings.

## 0.1.4
- Fixed nuget properties.

## 0.1.2
- Added a tool to help designing templates.

## 0.1.1
- Deleted unneeded reference.

## 0.1.0
- First version.
- First commit.
