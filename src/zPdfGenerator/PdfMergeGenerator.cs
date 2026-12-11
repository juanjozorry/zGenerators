using iText.Forms;
using iText.Kernel.Pdf;
using iText.Kernel.Utils;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading;

namespace zPdfGenerator
{
    /// <summary>
    /// Combines the pages of existing PDF documents into a single PDF.
    /// </summary>
    public sealed class PdfMergeGenerator
    {
        /// <summary>
        /// Merges all pages from each source in enumeration order.
        /// </summary>
        /// <remarks>Duplicate AcroForm field names are given an index to keep their values independent.</remarks>
        /// <param name="documents">One or more readable PDF documents supplied as byte arrays.</param>
        /// <param name="cancellationToken">A token checked before each document and before returning the result.</param>
        /// <returns>The merged PDF as a byte array.</returns>
        /// <exception cref="ArgumentNullException"><paramref name="documents"/> is null.</exception>
        /// <exception cref="ArgumentException">The collection is empty or contains a source without pages or data.</exception>
        public byte[] GeneratePdf(IEnumerable<byte[]> documents, CancellationToken cancellationToken = default)
        {
            if (documents is null) throw new ArgumentNullException(nameof(documents));

            cancellationToken.ThrowIfCancellationRequested();

            using var output = new MemoryStream();
            using var writer = new PdfWriter(output);
            using (var destination = new PdfDocument(writer))
            {
                var merger = new PdfMerger(destination, new PdfMergerProperties().SetMergeScripts(false));
                var formCopier = new PdfPageFormCopier();
                var documentNumber = 0;

                foreach (var document in documents)
                {
                    cancellationToken.ThrowIfCancellationRequested();
                    documentNumber++;

                    if (document is null || document.Length == 0)
                        throw new ArgumentException($"PDF document {documentNumber} is null or empty.", nameof(documents));

                    using var input = new MemoryStream(document, writable: false);
                    using var reader = new PdfReader(input);
                    using var source = new PdfDocument(reader);
                    var pageCount = source.GetNumberOfPages();

                    if (pageCount == 0)
                        throw new ArgumentException($"PDF document {documentNumber} has no pages.", nameof(documents));

                    var sourceForm = PdfAcroForm.GetAcroForm(source, false);
                    if (sourceForm is not null)
                    {
                        RenameConflictingFields(sourceForm, PdfAcroForm.GetAcroForm(destination, false));
                        merger.Merge(source, Enumerable.Range(1, pageCount).ToArray(), formCopier);
                    }
                    else
                    {
                        merger.Merge(source, 1, pageCount);
                    }
                }

                if (documentNumber == 0)
                    throw new ArgumentException("At least one PDF document is required.", nameof(documents));
            }

            cancellationToken.ThrowIfCancellationRequested();
            return output.ToArray();
        }

        private static void RenameConflictingFields(PdfAcroForm source, PdfAcroForm? destination)
        {
            if (destination is null) return;

            var destinationFields = destination.GetRootFormFields();
            var sourceNames = source.GetRootFormFields().Keys.ToArray();
            var reservedNames = new HashSet<string>(sourceNames, StringComparer.Ordinal);
            reservedNames.UnionWith(destinationFields.Keys);

            foreach (var name in sourceNames)
            {
                if (!destinationFields.ContainsKey(name)) continue;

                var index = 1;
                string uniqueName;
                do
                {
                    uniqueName = FormattableString.Invariant($"{name}_{index++}");
                }
                while (!reservedNames.Add(uniqueName));

                source.RenameField(name, uniqueName);
            }
        }
    }
}
