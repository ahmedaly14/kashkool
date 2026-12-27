using Kashkool.Application.Reports;
using QuestPDF.Drawing;
using QuestPDF.Fluent;
using QuestPDF.Helpers;
using QuestPDF.Infrastructure;

namespace Kashkool.Api.Reports;

/// <summary>
/// Monthly reports as PDF. Arabic shaping comes from the embedded Amiri font, so the
/// documents render correctly without any client-side work.
/// </summary>
public sealed class PdfReportService
{
    private const string Font = "Amiri";
    private static readonly object Gate = new();
    private static bool _ready;

    public PdfReportService()
    {
        lock (Gate)
        {
            if (_ready) return;
            QuestPDF.Settings.License = LicenseType.Community;

            var path = Path.Combine(AppContext.BaseDirectory, "Assets", "Fonts", "Amiri-Regular.ttf");
            if (File.Exists(path))
            {
                using var stream = File.OpenRead(path);
                FontManager.RegisterFont(stream);
            }

            _ready = true;
        }
    }

    public byte[] BuildStudentReport(StudentReportDto report)
        => Document.Create(document =>
        {
            document.Page(page =>
            {
                page.Size(PageSizes.A4);
                page.Margin(32);
                page.DefaultTextStyle(style => style.FontFamily(Font).FontSize(12));

                page.Header().Element(container => Header(container, "تقرير طالب", $"{report.StudentName} — {report.GroupName}", report.Year, report.Month));

                page.Content().PaddingVertical(12).Column(column =>
                {
                    column.Spacing(14);

                    column.Item().Row(row =>
                    {
                        row.RelativeItem().Element(box => Stat(box, "المصاريف", $"{report.Fee:0.##}"));
                        row.RelativeItem().Element(box => Stat(box, "اتدفع", $"{report.Paid:0.##}"));
                        row.RelativeItem().Element(box => Stat(box, "الباقي", $"{report.Owed:0.##}"));
                        row.RelativeItem().Element(box => Stat(box, "حضور / غياب", $"{report.Present} / {report.Absent}"));
                        row.RelativeItem().Element(box => Stat(box, "تعويض", $"{report.MakeUps}"));
                    });

                    column.Item().Element(container => Section(container, "الحضور", table =>
                    {
                        table.ColumnsDefinition(columns =>
                        {
                            columns.RelativeColumn();
                            columns.RelativeColumn();
                        });
                        table.Header(header =>
                        {
                            header.Cell().Element(CellHeader).Text("التاريخ");
                            header.Cell().Element(CellHeader).Text("الحالة");
                        });
                        foreach (var row in report.Attendance)
                        {
                            table.Cell().Element(Cell).Text(row.Date.ToString("yyyy-MM-dd"));
                            table.Cell().Element(Cell).Text(row.Present ? "حاضر" : "غايب");
                        }
                        if (report.Attendance.Count == 0)
                        {
                            table.Cell().Element(Cell).Text("مفيش حصص مسجلة");
                            table.Cell().Element(Cell).Text("—");
                        }
                    }));

                    column.Item().Element(container => Section(container, "الدرجات", table =>
                    {
                        table.ColumnsDefinition(columns =>
                        {
                            columns.RelativeColumn(2);
                            columns.RelativeColumn();
                            columns.RelativeColumn();
                        });
                        table.Header(header =>
                        {
                            header.Cell().Element(CellHeader).Text("الامتحان");
                            header.Cell().Element(CellHeader).Text("التاريخ");
                            header.Cell().Element(CellHeader).Text("الدرجة");
                        });
                        foreach (var grade in report.Grades)
                        {
                            table.Cell().Element(Cell).Text(grade.Title);
                            table.Cell().Element(Cell).Text(grade.Date.ToString("yyyy-MM-dd"));
                            table.Cell().Element(Cell).Text($"{grade.Score:0.##} / {grade.MaxScore:0.##}");
                        }
                        if (report.Grades.Count == 0)
                        {
                            table.Cell().Element(Cell).Text("مفيش درجات مسجلة");
                            table.Cell().Element(Cell).Text("—");
                            table.Cell().Element(Cell).Text("—");
                        }
                    }));
                });

                page.Footer().AlignCenter().Text(text =>
                {
                    text.DefaultTextStyle(style => style.FontSize(9).FontColor(Colors.Grey.Medium));
                    text.Span("كشكول · اتولد في ");
                    text.Span(DateTime.UtcNow.ToString("yyyy-MM-dd"));
                });
            });
        }).GeneratePdf();

    public byte[] BuildGroupReport(GroupReportDto report)
        => Document.Create(document =>
        {
            document.Page(page =>
            {
                page.Size(PageSizes.A4.Landscape());
                page.Margin(28);
                page.DefaultTextStyle(style => style.FontFamily(Font).FontSize(11));

                page.Header().Element(container => Header(container, "تقرير مجموعة", report.GroupName, report.Year, report.Month));

                page.Content().PaddingVertical(12).Column(column =>
                {
                    column.Spacing(14);

                    column.Item().Row(row =>
                    {
                        row.RelativeItem().Element(box => Stat(box, "المتوقع", $"{report.Expected:0.##}"));
                        row.RelativeItem().Element(box => Stat(box, "اتحصّل", $"{report.Collected:0.##}"));
                        row.RelativeItem().Element(box => Stat(box, "الباقي", $"{report.Expected - report.Collected:0.##}"));
                        row.RelativeItem().Element(box => Stat(box, "عدد الطلبة", $"{report.Rows.Count}"));
                    });

                    column.Item().Element(container => Section(container, "الطلبة", table =>
                    {
                        table.ColumnsDefinition(columns =>
                        {
                            columns.RelativeColumn(2);
                            columns.RelativeColumn();
                            columns.RelativeColumn();
                            columns.RelativeColumn();
                            columns.RelativeColumn();
                            columns.RelativeColumn();
                            columns.RelativeColumn();
                        });
                        table.Header(header =>
                        {
                            header.Cell().Element(CellHeader).Text("الطالب");
                            header.Cell().Element(CellHeader).Text("حضور");
                            header.Cell().Element(CellHeader).Text("غياب");
                            header.Cell().Element(CellHeader).Text("تعويض");
                            header.Cell().Element(CellHeader).Text("متوسط الدرجات");
                            header.Cell().Element(CellHeader).Text("المصاريف");
                            header.Cell().Element(CellHeader).Text("اتدفع");
                        });
                        foreach (var row in report.Rows)
                        {
                            table.Cell().Element(Cell).Text(row.Name);
                            table.Cell().Element(Cell).Text(row.Present.ToString());
                            table.Cell().Element(Cell).Text(row.Absent.ToString());
                            table.Cell().Element(Cell).Text(row.MakeUps.ToString());
                            table.Cell().Element(Cell).Text($"{row.AveragePercent:0.#}%");
                            table.Cell().Element(Cell).Text($"{row.Fee:0.##}");
                            table.Cell().Element(Cell).Text($"{row.Paid:0.##}");
                        }
                        if (report.Rows.Count == 0)
                        {
                            table.Cell().Element(Cell).Text("مفيش طلبة في المجموعة");
                        }
                    }));
                });

                page.Footer().AlignCenter().Text(text =>
                {
                    text.DefaultTextStyle(style => style.FontSize(9).FontColor(Colors.Grey.Medium));
                    text.Span("كشكول · ");
                    text.Span(DateTime.UtcNow.ToString("yyyy-MM-dd"));
                });
            });
        }).GeneratePdf();

    private static void Header(IContainer container, string kind, string title, int year, int month)
    {
        container.ContentFromRightToLeft().Column(column =>
        {
            column.Item().Row(row =>
            {
                row.RelativeItem().Column(left =>
                {
                    left.Item().Text("كشكول").FontSize(20).Bold().FontColor("#0f766e");
                    left.Item().Text(kind).FontSize(13).FontColor(Colors.Grey.Darken2);
                });
                row.ConstantItem(160).AlignLeft().Column(right =>
                {
                    right.Item().AlignLeft().Text($"{month:00} / {year}").FontSize(13).Bold();
                    right.Item().AlignLeft().Text(title).FontSize(11).FontColor(Colors.Grey.Darken2);
                });
            });
            column.Item().PaddingTop(8).LineHorizontal(1).LineColor("#0f766e");
        });
    }

    private static void Stat(IContainer container, string label, string value)
    {
        container
            .ContentFromRightToLeft()
            .Background("#f2f5f7")
            .Padding(8)
            .Column(column =>
            {
                column.Item().Text(value).FontSize(15).Bold();
                column.Item().Text(label).FontSize(9).FontColor(Colors.Grey.Darken1);
            });
    }

    private static void Section(IContainer container, string title, Action<TableDescriptor> build)
    {
        container.ContentFromRightToLeft().Column(column =>
        {
            column.Item().PaddingBottom(6).Text(title).FontSize(13).Bold().FontColor("#0f766e");
            column.Item().Table(build);
        });
    }

    private static IContainer CellHeader(IContainer container)
        => container.Background("#e6f4f1").Padding(6).DefaultTextStyle(style => style.Bold().FontSize(10));

    private static IContainer Cell(IContainer container)
        => container.BorderBottom(1).BorderColor(Colors.Grey.Lighten2).Padding(6);
}
