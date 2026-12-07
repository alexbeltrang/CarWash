using System;
using System.Drawing;
using System.Drawing.Printing;
using System.Windows.Forms;

namespace CarWash.Utilidades
{
    public static class ReportTextPrinter
    {
        public static void Print(IWin32Window owner, string documentName, string text)
        {
            if (string.IsNullOrWhiteSpace(text)) throw new ArgumentException("El reporte no tiene contenido.", nameof(text));

            using (var document = new PrintDocument())
            using (var font = new Font("Consolas", 9))
            {
                var offset = 0;
                document.DocumentName = documentName;
                document.DefaultPageSettings.Margins = new Margins(45, 45, 45, 45);
                document.BeginPrint += (_, __) => offset = 0;
                document.PrintPage += (_, args) =>
                {
                    var remaining = text.Substring(offset);
                    using (var format = new StringFormat(StringFormat.GenericTypographic))
                    {
                        int characters;
                        int lines;
                        args.Graphics.MeasureString(remaining, font, args.MarginBounds.Size, format, out characters, out lines);
                        if (characters <= 0) throw new InvalidOperationException("La pagina no tiene espacio para imprimir el reporte.");
                        args.Graphics.DrawString(remaining.Substring(0, characters), font, Brushes.Black, args.MarginBounds, format);
                        offset += characters;
                    }
                    args.HasMorePages = offset < text.Length;
                };

                using (var dialog = new PrintDialog { Document = document, UseEXDialog = true })
                {
                    if (dialog.ShowDialog(owner) == DialogResult.OK) document.Print();
                }
            }
        }
    }
}
