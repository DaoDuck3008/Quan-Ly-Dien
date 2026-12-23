namespace QuanLyDien.Data.Repositories;

internal enum ReadingStatus { New = -1, Pending = 0, Confirmed = 1, Returned = 2 }
internal enum AdjustmentStatus { Pending, Approved, Rejected }

internal sealed record MeterReading(int? Id, int PeriodId, int MeterId, DateTime Month, Option Route,
    string Serial, string Customer, string Address, decimal Start, decimal? End, ReadingStatus Status,
    string? Note, string? ReturnReason, DateTime? RecordedOn, string? RecordedBy)
{
    internal decimal? Usage => End - Start;
}

internal sealed record InvoiceLine(int Level, decimal Usage, decimal Rate, decimal Amount);
internal sealed record InvoicePayment(DateTime Date, decimal Amount, string? Method);
internal sealed record BillingInvoice(int Id, DateTime Month, string Customer, string Contract, string Tariff,
    DateTime IssuedAt, decimal EndReading, decimal TaxRate, decimal Subtotal, decimal Tax, decimal Total,
    decimal Paid, bool PendingAdjustment, List<InvoiceLine> Lines, List<InvoicePayment> Payments)
{
    internal string Code => $"HD-{Id:0000}";
    internal decimal Balance => Total - Paid;
}

internal sealed record AdjustmentRequest(int Id, int InvoiceId, string Customer, DateTime Month, string Serial,
    decimal Original, decimal Proposed, string Reason, AdjustmentStatus Status, string? ReviewNote,
    DateTime RequestedAt, string RequestedBy, string? ReviewedBy)
{
    internal string InvoiceCode => $"HD-{InvoiceId:0000}";
}

internal sealed record PeriodReport(DateTime Month, DateTime Start, DateTime End, int Recorded, int Meters,
    int Invoices, decimal Usage, decimal Total, decimal Paid);

internal sealed record RevenuePeriod(DateTime Month, int Invoices, decimal Usage, decimal Subtotal, decimal Tax,
    decimal Total, decimal Paid, decimal Cash, decimal Transfer);

internal sealed record RevenueTier(DateTime Month, int Level, decimal Usage, decimal Amount);

internal sealed record RevenueRoute(DateTime Month, string Route, int Invoices, decimal Subtotal);

internal sealed record RouteReport(DateTime Month, string Route, int Recorded, int Meters, int Invoices,
    decimal Usage, decimal Total, decimal Paid);
