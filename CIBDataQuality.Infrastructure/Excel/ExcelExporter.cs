using CIBDataQuality.Application.DTOs;
using CIBDataQuality.Application.Interfaces;
using ClosedXML.Excel;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace CIBDataQuality.Infrastructure.Excel
{
    /// <summary>One workbook per run: Run Info, Columns, Inferred Types, Top Values.</summary>
    public class ExcelExporter : IExcelExporter
    {
        public byte[] ExportRun(ProfileRunDto run, IReadOnlyList<ColumnDetailDto> columns)
        {
            using var workbook = new XLWorkbook();

            AddRunInfo(workbook, run);
            AddColumns(workbook, columns);
            AddInferredTypes(workbook, columns);
            AddTopValues(workbook, columns);

            using var stream = new MemoryStream();
            workbook.SaveAs(stream);
            return stream.ToArray();
        }

        private static void AddRunInfo(XLWorkbook workbook, ProfileRunDto run)
        {
            var sheet = workbook.Worksheets.Add("Run Info");
            var rows = new (string Label, object? Value)[]
            {
            ("Run ID", run.Id),
            ("Connection", run.ConnectionName),
            ("Database", run.DatabaseName),
            ("Table", run.TableName),
            ("Sample rows", run.SampleRows?.ToString() ?? "Full table"),
            ("CDE ID", run.CdeId),
            ("Status", run.Status.ToString()),
            ("Trigger", run.TriggerType.ToString()),
            ("Schedule ID", run.ScheduleId),
            ("Requested by", run.RequestedBy),
            ("Queued at (UTC)", run.QueuedAt),
            ("Started at (UTC)", run.StartedAt),
            ("Finished at (UTC)", run.FinishedAt),
            ("Columns", run.TotalColumns),
            ("Completed columns", run.CompletedColumns),
            ("Failed columns", run.FailedColumns),
            ("Error", run.ErrorMessage)
            };

            for (var i = 0; i < rows.Length; i++)
            {
                sheet.Cell(i + 1, 1).Value = rows[i].Label;
                sheet.Cell(i + 1, 1).Style.Font.Bold = true;
                SetValue(sheet.Cell(i + 1, 2), rows[i].Value);
            }

            sheet.Columns().AdjustToContents();
        }

        private static void AddColumns(XLWorkbook workbook, IReadOnlyList<ColumnDetailDto> columns)
        {
            var sheet = workbook.Worksheets.Add("Columns");
            string[] headers =
            [
                "Column", "Declared type", "Character set", "Primary index", "Unique index",
            "Row count", "Null count", "Null %", "Distinct count", "Non-distinct count",
            "Min value", "Max value", "Min length", "Max length",
            "Uniqueness %", "Fixed length", "Dominant value", "Dominant value %",
            "Case/space variants", "Variant groups", "Mixed types", "Status", "Error"
            ];
            WriteHeader(sheet, headers);

            var row = 2;
            foreach (var c in columns.Select(c => c.Summary))
            {
                object?[] values =
                [
                    c.ColumnName, c.DeclaredType, c.CharacterSet, c.IsPrimaryIndex, c.IsUniqueIndex,
                c.RowCount, c.NullCount, c.NullPct, c.DistinctCount, c.NonDistinctCount,
                c.MinValue, c.MaxValue, c.MinLength, c.MaxLength,
                c.UniquenessPct, c.IsFixedLength, c.DominantValue, c.DominantValuePct,
                c.HasCaseOrSpaceVariants, c.CaseOrSpaceVariants, c.HasMixedTypes, c.Status.ToString(), c.ErrorMessage
                ];
                WriteRow(sheet, row++, values);
            }

            Finish(sheet, headers.Length, row - 1);
        }

        private static void AddInferredTypes(XLWorkbook workbook, IReadOnlyList<ColumnDetailDto> columns)
        {
            var sheet = workbook.Worksheets.Add("Inferred Types");
            string[] headers = ["Column", "Inferred type", "Record count", "Percentage"];
            WriteHeader(sheet, headers);

            var row = 2;
            foreach (var column in columns)
                foreach (var t in column.InferredTypes)
                    WriteRow(sheet, row++, [column.Summary.ColumnName, t.InferredType, t.RecordCount, t.Percentage]);

            Finish(sheet, headers.Length, row - 1);
        }

        private static void AddTopValues(XLWorkbook workbook, IReadOnlyList<ColumnDetailDto> columns)
        {
            var sheet = workbook.Worksheets.Add("Top Values");
            string[] headers = ["Column", "Rank", "Value", "Frequency", "% of total"];
            WriteHeader(sheet, headers);

            var row = 2;
            foreach (var column in columns)
                foreach (var v in column.TopValues)
                    WriteRow(sheet, row++, [column.Summary.ColumnName, v.Rank, v.Value, v.Frequency, v.PctOfTotal]);

            Finish(sheet, headers.Length, row - 1);
        }

        private static void WriteHeader(IXLWorksheet sheet, string[] headers)
        {
            for (var i = 0; i < headers.Length; i++)
                sheet.Cell(1, i + 1).Value = headers[i];

            var header = sheet.Range(1, 1, 1, headers.Length);
            header.Style.Font.Bold = true;
            header.Style.Fill.BackgroundColor = XLColor.FromHtml("#D9E1F2");
        }

        private static void WriteRow(IXLWorksheet sheet, int row, object?[] values)
        {
            for (var i = 0; i < values.Length; i++)
                SetValue(sheet.Cell(row, i + 1), values[i]);
        }

        private static void SetValue(IXLCell cell, object? value)
        {
            switch (value)
            {
                case null:
                    cell.Value = Blank.Value;
                    break;
                case string s:
                    // Keep values as text so IDs like 05913239 keep their leading zeros.
                    cell.Value = s;
                    cell.Style.NumberFormat.Format = "@";
                    break;
                case bool b:
                    cell.Value = b ? "Yes" : "No";
                    break;
                case DateTime d:
                    cell.Value = d;
                    cell.Style.DateFormat.Format = "yyyy-mm-dd hh:mm:ss";
                    break;
                case int i:
                    cell.Value = i;
                    break;
                case long l:
                    cell.Value = l;
                    break;
                case decimal m:
                    cell.Value = m;
                    break;
                default:
                    cell.Value = value.ToString();
                    break;
            }
        }

        private static void Finish(IXLWorksheet sheet, int columnCount, int lastRow)
        {
            sheet.SheetView.FreezeRows(1);
            if (lastRow >= 1) sheet.Range(1, 1, Math.Max(lastRow, 1), columnCount).SetAutoFilter();
            sheet.Columns(1, columnCount).AdjustToContents(1, Math.Min(Math.Max(lastRow, 1), 500));
        }
    }
}
