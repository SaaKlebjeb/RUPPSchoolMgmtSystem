using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Printing;
using System.Linq;
using System.Windows.Forms;

namespace SchoolManagementSystem.Forms
{
    internal sealed class GridPrintHelper
    {
        private const int MinColumnWidth = 70;
        private const int MaxColumnWidth = 240;
        private const int HeaderHeight = 30;
        private const int RowHeight = 26;

        private readonly string _title;
        private readonly List<string> _headers = new List<string>();
        private readonly List<List<string>> _rows = new List<List<string>>();
        private readonly PrintDocument _document = new PrintDocument();

        private int[] _columnWidths = Array.Empty<int>();
        private int _rowIndex;
        private int _pageNumber;

        public GridPrintHelper(string title, DataGridView grid)
        {
            if (grid == null)
                throw new ArgumentNullException(nameof(grid));

            _title = string.IsNullOrWhiteSpace(title) ? "Report" : title.Trim();

            CaptureGrid(grid);
            ConfigureDocument();

            _document.BeginPrint += Document_BeginPrint;
            _document.PrintPage += Document_PrintPage;
        }

        public static bool HasPrintableContent(DataGridView grid)
        {
            if (grid == null) return false;

            bool hasPrintableColumns = grid.Columns
                .Cast<DataGridViewColumn>()
                .Any(IsPrintableColumn);

            bool hasPrintableRows = grid.Rows
                .Cast<DataGridViewRow>()
                .Any(r => !r.IsNewRow);

            return hasPrintableColumns && hasPrintableRows;
        }

        public void ShowPreview()
        {
            using (var preview = new PrintPreviewDialog())
            {
                preview.Document = _document;
                preview.Width = 1100;
                preview.Height = 750;
                preview.ShowIcon = false;
                preview.StartPosition = FormStartPosition.CenterParent;
                preview.ShowDialog();
            }
        }

        private void ConfigureDocument()
        {
            _document.DefaultPageSettings.Landscape = _headers.Count > 5;
            _document.DefaultPageSettings.Margins = new Margins(40, 40, 45, 45);
            _document.DocumentName = _title;
        }

        private void CaptureGrid(DataGridView grid)
        {
            var visibleColumns = grid.Columns
                .Cast<DataGridViewColumn>()
                .Where(IsPrintableColumn)
                .OrderBy(c => c.DisplayIndex)
                .ToList();

            foreach (DataGridViewColumn col in visibleColumns)
            {
                string header = string.IsNullOrWhiteSpace(col.HeaderText)
                    ? col.Name
                    : col.HeaderText.Trim();
                _headers.Add(header);
            }

            foreach (DataGridViewRow row in grid.Rows)
            {
                if (row.IsNewRow) continue;

                var values = new List<string>();
                foreach (DataGridViewColumn col in visibleColumns)
                    values.Add(GetCellText(row, col));

                _rows.Add(values);
            }
        }

        private static bool IsPrintableColumn(DataGridViewColumn col)
        {
            if (col == null || !col.Visible)
                return false;

            if (col is DataGridViewButtonColumn ||
                col is DataGridViewImageColumn)
                return false;

            return true;
        }

        private static string GetCellText(DataGridViewRow row, DataGridViewColumn col)
        {
            try
            {
                DataGridViewCell cell = row.Cells[col.Index];
                object formatted = cell.FormattedValue;
                if (formatted == null || formatted == DBNull.Value)
                    formatted = cell.Value;

                return NormalizeText(formatted?.ToString());
            }
            catch
            {
                return string.Empty;
            }
        }

        private static string NormalizeText(string value)
        {
            if (string.IsNullOrWhiteSpace(value))
                return string.Empty;

            return value
                .Replace("\r", " ")
                .Replace("\n", " ")
                .Trim();
        }

        private void Document_BeginPrint(object sender, PrintEventArgs e)
        {
            _rowIndex = 0;
            _pageNumber = 1;
            _columnWidths = Array.Empty<int>();
        }

        private void Document_PrintPage(object sender, PrintPageEventArgs e)
        {
            Rectangle bounds = e.MarginBounds;
            int y = bounds.Top;

            using (var titleFont = new Font("Segoe UI", 15, FontStyle.Bold))
            using (var metaFont = new Font("Segoe UI", 8.5f))
            using (var headerFont = new Font("Segoe UI", 9f, FontStyle.Bold))
            using (var bodyFont = new Font("Segoe UI", 8.5f))
            using (var borderPen = new Pen(Color.Gray))
            {
                DrawHeader(e.Graphics, bounds, ref y, titleFont, metaFont);

                if (_headers.Count == 0)
                {
                    e.Graphics.DrawString("No data available.", bodyFont, Brushes.Black, bounds.Left, y);
                    e.HasMorePages = false;
                    return;
                }

                if (_columnWidths.Length == 0)
                    _columnWidths = BuildColumnWidths(e.Graphics, bodyFont, bounds.Width);

                DrawTableHeader(e.Graphics, bounds.Left, y, headerFont, borderPen);
                y += HeaderHeight;

                while (_rowIndex < _rows.Count)
                {
                    if (y + RowHeight > bounds.Bottom)
                    {
                        e.HasMorePages = true;
                        _pageNumber++;
                        return;
                    }

                    DrawTableRow(e.Graphics, bounds.Left, y, _rows[_rowIndex], bodyFont, borderPen);
                    y += RowHeight;
                    _rowIndex++;
                }
            }

            e.HasMorePages = false;
        }

        private void DrawHeader(Graphics graphics, Rectangle bounds, ref int y, Font titleFont, Font metaFont)
        {
            graphics.DrawString(_title, titleFont, Brushes.Black, bounds.Left, y);
            y += 30;

            graphics.DrawString($"Printed: {DateTime.Now:dd/MM/yyyy HH:mm}", metaFont, Brushes.Black, bounds.Left, y);
            graphics.DrawString($"Page: {_pageNumber}", metaFont, Brushes.Black, bounds.Right - 80, y);
            y += 24;
        }

        private void DrawTableHeader(Graphics graphics, int left, int top, Font headerFont, Pen borderPen)
        {
            int x = left;
            for (int i = 0; i < _headers.Count; i++)
            {
                Rectangle rect = new Rectangle(x, top, _columnWidths[i], HeaderHeight);
                graphics.FillRectangle(Brushes.LightGray, rect);
                graphics.DrawRectangle(borderPen, rect);
                DrawText(graphics, _headers[i], headerFont, rect, true);
                x += _columnWidths[i];
            }
        }

        private void DrawTableRow(Graphics graphics, int left, int top, List<string> row, Font bodyFont, Pen borderPen)
        {
            int x = left;
            for (int i = 0; i < row.Count; i++)
            {
                Rectangle rect = new Rectangle(x, top, _columnWidths[i], RowHeight);
                graphics.DrawRectangle(borderPen, rect);
                DrawText(graphics, row[i], bodyFont, rect, false);
                x += _columnWidths[i];
            }
        }

        private static void DrawText(Graphics graphics, string text, Font font, Rectangle rect, bool center)
        {
            using (var format = new StringFormat())
            {
                format.LineAlignment = StringAlignment.Center;
                format.Alignment = center ? StringAlignment.Center : StringAlignment.Near;
                format.Trimming = StringTrimming.EllipsisCharacter;
                format.FormatFlags = StringFormatFlags.NoWrap;

                RectangleF textRect = new RectangleF(rect.X + 4, rect.Y + 2, rect.Width - 8, rect.Height - 4);
                graphics.DrawString(text ?? string.Empty, font, Brushes.Black, textRect, format);
            }
        }

        private int[] BuildColumnWidths(Graphics graphics, Font font, int totalWidth)
        {
            if (_headers.Count == 0)
                return Array.Empty<int>();

            int[] widths = new int[_headers.Count];
            int used = 0;

            for (int i = 0; i < _headers.Count; i++)
            {
                int widest = MeasureWidth(graphics, font, _headers[i]);

                foreach (List<string> row in _rows)
                {
                    if (i < row.Count)
                        widest = Math.Max(widest, MeasureWidth(graphics, font, row[i]));
                }

                widths[i] = Math.Max(MinColumnWidth, Math.Min(MaxColumnWidth, widest + 14));
                used += widths[i];
            }

            if (used <= totalWidth)
            {
                int extra = totalWidth - used;
                int share = extra / widths.Length;
                int remainder = extra % widths.Length;

                for (int i = 0; i < widths.Length; i++)
                    widths[i] += share + (i < remainder ? 1 : 0);

                return widths;
            }

            decimal scale = (decimal)totalWidth / used;
            int scaledTotal = 0;
            for (int i = 0; i < widths.Length; i++)
            {
                widths[i] = Math.Max(MinColumnWidth, (int)Math.Floor(widths[i] * scale));
                scaledTotal += widths[i];
            }

            while (scaledTotal > totalWidth)
            {
                int index = Array.IndexOf(widths, widths.Max());
                if (index < 0 || widths[index] <= MinColumnWidth)
                    break;

                widths[index]--;
                scaledTotal--;
            }

            while (scaledTotal < totalWidth)
            {
                int index = Array.IndexOf(widths, widths.Min());
                if (index < 0) break;

                widths[index]++;
                scaledTotal++;
            }

            return widths;
        }

        private static int MeasureWidth(Graphics graphics, Font font, string text)
        {
            if (string.IsNullOrEmpty(text))
                return MinColumnWidth;

            SizeF size = graphics.MeasureString(text, font, 1000, StringFormat.GenericTypographic);
            return (int)Math.Ceiling(size.Width);
        }
    }
}
