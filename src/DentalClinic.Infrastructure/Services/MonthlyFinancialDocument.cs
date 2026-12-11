using System.Globalization;
using System.Net;
using System.Text;
using DentalClinic.Domain.Finance;

namespace DentalClinic.Infrastructure.Services;

internal static class MonthlyFinancialDocument
{
    private static readonly CultureInfo Arabic = CultureInfo.GetCultureInfo("ar-EG");
    private static readonly string[] Months =
    [
        "يناير", "فبراير", "مارس", "أبريل", "مايو", "يونيو",
        "يوليو", "أغسطس", "سبتمبر", "أكتوبر", "نوفمبر", "ديسمبر"
    ];

    public static string Render(string clinic, string? branch, string[] branches, DateOnly month,
        DateTimeOffset issued, TimeZoneInfo zone, string currency, MonthlyFinancialData data,
        MonthlyTotals? previous, string logo)
    {
        var title = $"التقرير المالي الشهري · {Months[month.Month - 1]} {month.Year}";
        var scope = branch ?? "جميع الفروع";
        var t = data.Totals;
        string Money(decimal? value) => value.HasValue ? $"{value.Value.ToString("N2", CultureInfo.InvariantCulture)} {currency}" : "غير متاح";
        string Date(DateTimeOffset date) => TimeZoneInfo.ConvertTime(date, zone).ToString("dd/MM/yyyy", Arabic);
        var html = new StringBuilder();
        html.Append(CultureInfo.InvariantCulture, $$"""
            <!doctype html><html lang="ar" dir="rtl"><head><meta charset="utf-8">
            <meta name="viewport" content="width=device-width,initial-scale=1">
            <meta http-equiv="Content-Security-Policy" content="default-src 'none'; style-src 'unsafe-inline'; img-src data:">
            <title>{{E(title)}}</title><style>{{Styles}}</style></head><body>
            """);

        void Page(string name, bool cover = false)
        {
            html.Append(CultureInfo.InvariantCulture, $"""<section class="sheet{(cover ? " cover" : "")}">""");
            html.Append(CultureInfo.InvariantCulture, $"""<header><div class="brand" dir="ltr"><img src="{logo}" alt=""><b>Planora</b></div><div><b>{E(clinic)}</b><small>{E(scope)} · {E(Months[month.Month - 1])} {month.Year}</small></div></header>""");
            html.Append(cover ? $"<h1>{E(name)}</h1>" : $"<h2>{E(name)}</h2>");
        }
        void End() => html.Append(CultureInfo.InvariantCulture, $"<footer>{E(title)} · {E(scope)}</footer></section>");
        void Cards(params (string Label, decimal? Amount)[] items)
        {
            html.Append("<div class=\"cards\">");
            foreach (var (label, amount) in items)
                html.Append(CultureInfo.InvariantCulture, $"<div><small>{E(label)}</small><strong>{E(Money(amount))}</strong></div>");
            html.Append("</div>");
        }

        Page("التقرير المالي الشهري", true);
        html.Append(CultureInfo.InvariantCulture, $"""
            <div class="cover-info"><p>{E(clinic)}</p><p>{E(scope)}</p>
            <strong>{E(Months[month.Month - 1])} {month.Year}</strong>
            <p>{E(string.Join("، ", branches))}</p><small>تاريخ الإصدار {E(Date(issued))}</small></div>
            """);
        End();

        Page("الملخص المالي العام");
        if (data.MixedBranchCurrencies) html.Append("<p class=\"note\">تختلف العملات بين الفروع. تظهر القيم بالعملة المحلية في تقرير كل فرع.</p>");
        if (data.OtherCurrencies) html.Append(CultureInfo.InvariantCulture, $"<p class=\"note\">يعرض التقرير المعاملات المسجلة بعملة {E(currency)}. توجد سجلات بعملات أخرى.</p>");
        Cards(("الإيرادات", t?.Revenue), ("إجمالي التحصيلات", t?.Collected), ("المصروفات المدفوعة", t?.Expenses),
            ("المستحق على المرضى عند نهاية الشهر", t?.PatientDue), ("مستحقات الأطباء خلال الشهر", t?.DoctorCost),
            ("صافي الربح", t?.Profit), ("إجمالي الداخل", t?.Inflow), ("إجمالي الخارج", t?.Outflow),
            ("الرصيد الختامي المسجل", t?.Closing));
        if (t?.SettlementOverlap > 0) html.Append(CultureInfo.InvariantCulture, $"<p>تسوية أتعاب الأطباء المحتسبة مرة واحدة في صافي الربح {E(Money(t.SettlementOverlap))}.</p>");
        html.Append("<h3>مؤشرات الأداء</h3>");
        Table(html, ["المؤشر", "الشهر الحالي", "الشهر السابق", "التغير"],
        [
            Metric("نسبة التحصيل من الإيرادات", Ratio(t?.Collected, t?.Revenue), Ratio(previous?.Collected, previous?.Revenue)),
            Metric("نسبة المصروفات من الإيرادات", Ratio(t?.Expenses, t?.Revenue), Ratio(previous?.Expenses, previous?.Revenue)),
            Metric("هامش صافي الربح", Ratio(t?.Profit, t?.Revenue), Ratio(previous?.Profit, previous?.Revenue))
        ], "");
        End();

        Page("تحليل الإيرادات");
        Cards(("إجمالي الإيرادات", t?.Revenue), ("إجمالي التحصيلات", t?.Collected), ("المستحق على المرضى", t?.PatientDue));
        html.Append("<h3>الإيرادات حسب التصنيف</h3>");
        if (previous is not null) Cards(("إيرادات الشهر السابق", previous.Revenue));
        Bars(html, data.Revenue.GroupBy(x => x.Category).Select(g => (g.Key, g.Sum(x => x.Amount))), Money);
        html.Append("<h3>تفاصيل الإيرادات</h3><p>التحصيل لكل بند يشمل المدفوعات المرتبطة به حتى نهاية الشهر.</p>");
        Table(html, ["التاريخ", "المريض", "العلاج أو الخدمة", "التصنيف", "الإيراد", "المحصل", "المستحق"],
            data.Revenue.Select(x => new[] { Date(x.Date), x.Patient ?? "—", x.Service, x.Category,
                Money(x.Amount), Money(x.Collected), Money(x.Due) }), t is null ? "البيانات غير متاحة" : "لا توجد إيرادات مسجلة");
        End();

        Page("تحليل المصروفات");
        Cards(("إجمالي المصروفات المدفوعة", t?.Expenses), ("مصروفات الشهر السابق", previous?.Expenses));
        html.Append("<h3>أكبر بنود الإنفاق حسب التصنيف</h3>");
        Bars(html, data.Expenses.GroupBy(x => x.Category).Select(g => (g.Key, g.Sum(x => x.Amount))), Money);
        html.Append("<h3>تفاصيل المصروفات</h3>");
        Table(html, ["التاريخ", "وصف المصروف", "التصنيف", "المبلغ", "طريقة الدفع"],
            data.Expenses.Select(x => new[] { Date(x.Date), x.Description, x.Category, Money(x.Amount), "غير مسجلة" }),
            t is null ? "البيانات غير متاحة" : "لا توجد مصروفات مسجلة");
        End();

        Page("المستحقات والالتزامات وحركة الخزنة");
        Cards(("المستحق على المرضى", t?.PatientDue), ("مستحقات الأطباء خلال الشهر", t?.DoctorCost),
            ("الموردون والالتزامات المسجلة", t?.SupplierDue), ("الرصيد الافتتاحي المسجل", t?.Opening),
            ("إجمالي الداخل", t?.Inflow), ("إجمالي الخارج", t?.Outflow), ("الرصيد الختامي المسجل", t?.Closing));
        html.Append("<p>أرصدة الخزنة محسوبة من صافي الحركات المسجلة في النظام. توزيع طرق الدفع متاح للتحصيلات.</p><h3>التحصيل حسب طريقة الدفع</h3>");
        Table(html, ["طريقة الدفع", "المبلغ"],
            data.PaymentMethods.Select(x => new[] { Method(x.Method), Money(x.Amount) }), t is null ? "البيانات غير متاحة" : "لا توجد تحصيلات مسجلة");
        html.Append("<h3>تفاصيل المستحقات والالتزامات</h3>");
        Table(html, ["النوع", "الاسم", "المبلغ", "تاريخ الاستحقاق"],
            data.Dues.Select(x => new[] { x.Type, x.Name ?? "غير متاح", Money(x.Amount), x.Date is { } date ? Date(date) : x.DueDay?.ToString("dd/MM/yyyy", Arabic) ?? "—" }),
            t is null ? "البيانات غير متاحة" : "لا توجد مستحقات مسجلة");
        End();

        Page("الرسوم البيانية والتحليل العام");
        html.Append("<h3>الإيرادات والمصروفات</h3>");
        if (t is not null)
        {
            var comparison = new List<(string, decimal)> { ("إيرادات الشهر الحالي", t.Revenue), ("مصروفات الشهر الحالي", t.Expenses) };
            if (previous is not null) comparison.AddRange([("إيرادات الشهر السابق", previous.Revenue), ("مصروفات الشهر السابق", previous.Expenses)]);
            Bars(html, comparison, Money, keepOrder: true);
        }
        else html.Append("<p>البيانات غير متاحة</p>");
        if (previous is null) html.Append("<p>المقارنة غير متاحة. يلزم تقرير مؤرشف للشهر السابق بنفس الفروع والعملة.</p>");
        html.Append("<h3>توزيع الإيرادات</h3>");
        Bars(html, data.Revenue.GroupBy(x => x.Category).Select(g => (g.Key, g.Sum(x => x.Amount))), Money);
        html.Append("<h3>توزيع المصروفات</h3>");
        Bars(html, data.Expenses.GroupBy(x => x.Category).Select(g => (g.Key, g.Sum(x => x.Amount))), Money);
        if (t is not null)
        {
            html.Append("<h3>ملاحظات وتوصيات</h3><ul>");
            if (previous is not null)
                html.Append(CultureInfo.InvariantCulture, $"<li>التغير في صافي الربح مقارنة بالشهر السابق {E(Money(t.Profit - previous.Profit))}.</li>");
            if (t.PatientDue > 0)
                html.Append(CultureInfo.InvariantCulture, $"<li>راجع أرصدة المرضى غير المحصلة التي بلغ إجماليها {E(Money(t.PatientDue))} عند إقفال الشهر.</li>");
            if (t.SupplierDue > 0)
                html.Append(CultureInfo.InvariantCulture, $"<li>راجع مواعيد سداد الالتزامات المسجلة البالغة {E(Money(t.SupplierDue))}.</li>");
            if (t.Profit < 0) html.Append("<li>راجع أكبر بنود المصروفات وتكاليف الأطباء لأن صافي ربح الشهر سالب.</li>");
            if (previous is null && t.PatientDue == 0 && !(t.SupplierDue > 0) && t.Profit >= 0)
                html.Append("<li>لا توجد توصيات مرتبطة بالمؤشرات المتاحة لهذا الشهر.</li>");
            html.Append("</ul>");
        }
        End();
        return html.Append("</body></html>").ToString();
    }

    private static string E(string value) => WebUtility.HtmlEncode(value);
    private static decimal? Ratio(decimal? value, decimal? basis) => basis is > 0 ? value / basis * 100 : null;
    private static string[] Metric(string label, decimal? now, decimal? previous) =>
        [label, Percent(now), Percent(previous), now.HasValue && previous.HasValue
            ? $"{now - previous:+0.0;-0.0;0.0} نقطة مئوية" : "غير متاح"];
    private static string Percent(decimal? value) => value.HasValue ? $"{value.Value.ToString("N1", CultureInfo.InvariantCulture)}٪" : "غير متاح";

    private static string Method(PaymentMethod method) => method switch
    {
        PaymentMethod.Cash => "نقدي",
        PaymentMethod.Card => "بطاقة",
        PaymentMethod.BankTransfer => "تحويل بنكي",
        PaymentMethod.Other => "أخرى",
        _ => "غير مسجلة"
    };

    private static void Table(StringBuilder html, string[] headings, IEnumerable<string[]> rows, string empty)
    {
        html.Append("<table><thead><tr>");
        foreach (var heading in headings) html.Append(CultureInfo.InvariantCulture, $"<th scope=\"col\">{E(heading)}</th>");
        html.Append("</tr></thead><tbody>");
        var hasRows = false;
        foreach (var row in rows)
        {
            hasRows = true;
            html.Append("<tr>");
            foreach (var cell in row) html.Append(CultureInfo.InvariantCulture, $"<td>{E(cell)}</td>");
            html.Append("</tr>");
        }
        if (!hasRows) html.Append(CultureInfo.InvariantCulture, $"<tr><td colspan=\"{headings.Length}\">{E(empty)}</td></tr>");
        html.Append("</tbody></table>");
    }

    private static void Bars(StringBuilder html, IEnumerable<(string Label, decimal Value)> source,
        Func<decimal?, string> money, bool keepOrder = false)
    {
        var items = (keepOrder ? source : source.OrderByDescending(x => x.Value)).ToArray();
        if (items.Length == 0) { html.Append("<p>لا توجد بيانات للرسم</p>"); return; }
        var max = items.Max(x => x.Value);
        var total = items.Sum(x => x.Value);
        html.Append("<div class=\"bars\">");
        foreach (var (label, value) in items)
        {
            var width = (max == 0 ? 0 : value / max * 100).ToString("0.##", CultureInfo.InvariantCulture);
            var share = keepOrder ? "" : $" ({Percent(Ratio(value, total))})";
            html.Append(CultureInfo.InvariantCulture, $"""<div class="bar"><span>{E(label)}</span><div class="track"><i style="width:{width}%"></i></div><b>{E(money(value) + share)}</b></div>""");
        }
        html.Append("</div>");
    }

    private const string Styles = """
        @page { size:A4; margin:13mm 14mm 15mm; @bottom-left { content:counter(page) " / " counter(pages); direction:ltr; color:#216864; font-size:9pt; } }
        * { box-sizing:border-box; }
        body { margin:0; color:#103c39; background:#eaf5f2; font:14px/1.55 "Cairo","Noto Sans Arabic",Tahoma,Arial,sans-serif; }
        .sheet { background:#fff; max-width:210mm; min-height:270mm; margin:20px auto; padding:13mm 14mm; display:flow-root; }
        header { display:flex; align-items:center; justify-content:space-between; gap:16px; border-bottom:2px solid #b3e6db; padding-bottom:8px; }
        .brand { display:flex; align-items:center; gap:2px; color:#08665f; font-size:18px; }
        .brand img { width:40px; height:40px; object-fit:contain; }
        header small { display:block; }
        h1,h2,h3 { color:#08665f; line-height:1.4; }
        h1 { font-size:40px; }
        h2 { font-size:24px; margin:18px 0 14px; }
        h3 { font-size:16px; margin:17px 0 7px; break-after:avoid; }
        p { margin:6px 0 10px; }
        small { font-size:.88em; color:#27625d; }
        .cover { text-align:center; border-top:12px solid #0a887b; }
        .cover h1 { margin:40mm 0 10mm; }
        .cover-info { border:1px solid #b3e6db; background:#e6f8f1; padding:20px; }
        .cover-info strong { display:block; font-size:24px; color:#08665f; margin:12px; }
        .cards { display:grid; grid-template-columns:repeat(3,minmax(0,1fr)); gap:8px; margin-bottom:12px; }
        .cards div { background:#e6f8f1; border:1px solid #c3ebe2; padding:8px 10px; border-radius:6px; break-inside:avoid; overflow-wrap:anywhere; }
        .cards strong { display:block; color:#085c57; font-size:16px; }
        .note { background:#e6f8f1; padding:8px; }
        table { border-collapse:collapse; width:100%; margin:5px 0 9px; font-size:12px; }
        th,td { text-align:right; padding:5px 6px; border:1px solid #d2eae4; overflow-wrap:anywhere; }
        th { background:#d9f4ec; color:#075e58; }
        tbody tr:nth-child(even) { background:#f1faf7; }
        tr { break-inside:avoid; }
        .bars { background:#f1faf7; padding:8px 10px; break-inside:auto; }
        .bar { display:grid; grid-template-columns:minmax(0,1fr) minmax(0,1fr) minmax(0,1fr); gap:9px; align-items:center; margin:4px 0; break-inside:avoid; }
        .track { height:9px; background:#c9ede4; border-radius:8px; overflow:hidden; }
        .track i { display:block; height:100%; background:#16897d; }
        footer { margin-top:18px; border-top:1px solid #b3e6db; padding-top:6px; color:#27625d; font-size:11px; }
        @media screen and (max-width:650px) { .sheet { padding:16px; min-height:auto; margin:0 0 12px; } .cards { grid-template-columns:repeat(2,minmax(0,1fr)); } }
        @media print {
            html,body { background:#fff; print-color-adjust:exact; -webkit-print-color-adjust:exact; }
            .sheet { margin:0; padding:0; min-height:0; max-width:none; }
            .sheet + .sheet { break-before:page; }
            .cover { min-height:255mm; padding-top:6mm; }
            thead { display:table-header-group; }
        }
        """;
}
