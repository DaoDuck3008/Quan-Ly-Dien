using System.Globalization;
using System.Reflection;
using Microsoft.Data.SqlClient;
using QuanLyDien.Data;
using QuanLyDien.Data.Repositories;
using QuanLyDien.DemoData;
using QuanLyDien.Domain;
using QuanLyDien.Features;
using QuanLyDien.Features.DangNhap;
using QuanLyDien.Forms;
using QuanLyDien.Ui;

internal static class BusinessSmoke
{
    static void Check(bool ok, string name)
    {
        if (!ok) throw new Exception(name);
        Console.WriteLine("PASS " + name);
    }
    static void Rejected(Action action, int number, string name)
    {
        try { action(); }
        catch (SqlException e) when (e.Number == number) { Check(true, name); return; }
        throw new Exception("Expected rejection: " + name);
    }
    [STAThread]
    static void Main()
    {
        CultureInfo.CurrentCulture = CultureInfo.GetCultureInfo("vi-VN");
        ApplicationConfiguration.Initialize();
        var cs = Environment.GetEnvironmentVariable("QUANLYDIEN_CONNECTION_STRING") ?? "";
        if (!new SqlConnectionStringBuilder(cs).InitialCatalog.StartsWith("QuanLyDien_Smoke_"))
            throw new Exception("Tests require a disposable QuanLyDien_Smoke_* database.");
        var factory = new SqlConnectionFactory();
        var repo = new OperationsRepository(factory);
        var auth = new AuthenticationService(factory);
        OperationsService Service(string login) => new(repo,
            auth.SignInAsync(login, "123456", CancellationToken.None).GetAwaiter().GetResult()
            ?? throw new Exception("Cannot sign in: " + login));
        var manager = Service("quanly");
        var clerk = Service("nghiepvu");
        var reader = Service("ghidien");
        var cashier = Service("thungan");
        var route = clerk.Routes().First();
        Check(true, "Login with all four roles");
        Check(clerk.Invoices().All(i => i.Paid == 0 || i.Paid == i.Total), "Fresh sample data has only unpaid or fully paid invoices");

        foreach (var role in new[] { Role.Manager, Role.Reader, Role.Clerk, Role.Cashier, Role.Admin })
        {
            var login = "smoke_" + role.ToString().ToLowerInvariant();
            manager.CreateAccount(login, "Nhân viên mẫu " + role, role, "123456");
            var account = manager.Accounts().Single(a => a.Login == login);
            Check(account.Active && account.RoleCode == OperationsService.RoleCode(role), "Create account with role " + role);
            Check(auth.SignInAsync(login, "123456", CancellationToken.None).GetAwaiter().GetResult()?.Role == role,
                "New account can log in as " + role);
        }
        var testAccount = manager.Accounts().Single(a => a.Login == "smoke_reader");
        Rejected(() => manager.CreateAccount(testAccount.Login, "Duplicate", Role.Reader, "123456"), 51301, "Duplicate account gives a business error");
        manager.UpdateAccount(testAccount, "Đã đổi tên", Role.Clerk, false);
        var editedAccount = manager.Accounts().Single(a => a.Id == testAccount.Id);
        Check(editedAccount.Name == "Đã đổi tên" && editedAccount.RoleCode == 3 && !editedAccount.Active,
            "Update account name, role and active state");
        Check(auth.SignInAsync(testAccount.Login, "123456", CancellationToken.None).GetAwaiter().GetResult() is null,
            "Locked account cannot log in");
        manager.UpdateAccount(editedAccount, editedAccount.Name, Role.Reader, true);
        manager.ResetPassword(editedAccount, "654321");
        Check(auth.SignInAsync(testAccount.Login, "123456", CancellationToken.None).GetAwaiter().GetResult() is null
            && auth.SignInAsync(testAccount.Login, "654321", CancellationToken.None).GetAwaiter().GetResult()?.Role == Role.Reader,
            "Reset password replaces old password and preserves account role");
        Check(FeaturePages.SqlSaveError(229).Contains("quyền") && FeaturePages.SqlSaveError(208).Contains("Cấu trúc")
            && FeaturePages.SqlSaveError(2628).Contains("độ dài") && FeaturePages.SqlSaveError(12345).Contains("12345"),
            "SQL save messages distinguish permissions, schema, length and unexpected errors");

        // Exercise the real profile dialog and verify an explicit route is required.
        using (var owner = new MainForm())
        using (var timer = new System.Windows.Forms.Timer { Interval = 100 })
        {
            Exception? failure = null;
            timer.Tick += (_, _) =>
            {
                if (Application.OpenForms.OfType<EditDialog>().FirstOrDefault() is not { } dialog) return;
                timer.Stop();
                try
                {
                    var fields = (FlowLayoutPanel)typeof(EditDialog).GetField("fields", BindingFlags.Instance | BindingFlags.NonPublic)!.GetValue(dialog)!;
                    var combo = fields.Controls.OfType<ComboBox>().Single(c => c.AccessibleName == "Tuyến ghi điện");
                    Check(combo.Items.Count > 0 && combo.SelectedIndex == -1, "Profile dialog exposes route choices without silently choosing the first route");
                    Check(combo.Bounds.IntersectsWith(fields.ClientRectangle), "Route selector is inside the initial visible form area");
                    var save = (Button)typeof(EditDialog).GetField("saveButton", BindingFlags.Instance | BindingFlags.NonPublic)!.GetValue(dialog)!;
                    save.PerformClick();
                    var message = (Label)typeof(EditDialog).GetField("message", BindingFlags.Instance | BindingFlags.NonPublic)!.GetValue(dialog)!;
                    Check(message.Text.Contains("tuyến ghi điện") && dialog.DialogResult == DialogResult.None, "Saving without a route gives a route validation message");
                    combo.SelectedIndex = 0;
                    Check(combo.Text == route.Label, "Route selection returns the expected label");
                }
                catch (Exception e) { failure = e; }
                finally { dialog.Close(); }
            };
            timer.Start();
            var pages = new FeaturePages(owner, Role.Clerk, clerk);
            typeof(FeaturePages).GetMethod("EditCustomer", BindingFlags.Instance | BindingFlags.NonPublic)!.Invoke(pages, [null]);
            if (failure is not null) throw failure;
        }

        clerk.SaveProfile(null, "Smoke Customer", "Smoke Address", null, route.Id, "SMOKE-CONTRACT",
            TariffGroup.SinhHoat, "SMOKE-METER", 100, new DateTime(2026, 12, 9));
        var profile = clerk.Profiles().Single(p => p.Meter == "SMOKE-METER");
        Check(profile.RouteId == route.Id && profile.InitialReading == 100, "Create profile preserves selected route and initial reading");
        Check(!reader.Readings().Any(r => r.Serial == "SMOKE-METER"), "New meter does not leak into periods before installation");
        manager.CreatePeriod(new(2026, 12, 1), new(2026, 12, 31));
        manager.CreatePeriod(new(2027, 1, 1), new(2027, 1, 31));
        var december = manager.Periods().Single(p => p.Month == new DateTime(2026, 12, 1));
        var january = manager.Periods().Single(p => p.Month == new DateTime(2027, 1, 1));
        Check(!reader.Readings().Any(r => r.Serial == "SMOKE-METER"), "Reader cannot see unassigned new period");
        manager.Assign(december.Id, route.Id, reader.CurrentUserId);
        manager.Assign(january.Id, route.Id, reader.CurrentUserId);
        MeterReading Reading(int period) => reader.Readings().Single(r => r.Serial == "SMOKE-METER" && r.PeriodId == period);
        Check(Reading(december.Id).Status == ReadingStatus.New && Reading(december.Id).Start == 100,
            "Assigned new profile appears as unrecorded with initial reading");
        Rejected(() => reader.RecordReading(Reading(december.Id), 99, ""), 51204, "Reject end reading below initial reading");
        reader.RecordReading(Reading(december.Id), 145, "test");
        Check(Reading(december.Id).Status == ReadingStatus.Pending, "Recorded reading awaits review");
        Rejected(() => reader.RecordReading(Reading(january.Id), 200, ""), 51203, "Block next period until previous reading is confirmed");
        clerk.ReviewReading(Reading(december.Id), false, "Check meter");
        Check(Reading(december.Id).Status == ReadingStatus.Returned, "Clerk can return reading");
        reader.RecordReading(Reading(december.Id), 150, "corrected");
        clerk.ReviewReading(Reading(december.Id), true);
        BillingInvoice Invoice() => clerk.Invoices().Single(i => i.Contract == "SMOKE-CONTRACT");
        Check(Invoice().Lines.Sum(l => l.Usage) == 50 && Invoice().Total == Invoice().Subtotal + Invoice().Tax,
            "Approval creates invoice with correct usage and totals");
        Check(Reading(january.Id).Start == 150, "Next period starts from confirmed previous end reading");
        clerk.RequestAdjustment(Invoice(), 140, "Wrong recorded number");
        Rejected(() => reader.RecordReading(Reading(january.Id), 200, ""), 51224,
            "Pending previous adjustment cannot be stranded by recording next period");
        Rejected(() => cashier.TakePayment(Invoice(), "Tiền mặt"), 51213, "Block payment while adjustment is pending");
        var request = manager.Adjustments().Single(a => a.InvoiceId == Invoice().Id && a.Status == AdjustmentStatus.Pending);
        manager.ReviewAdjustment(request, true);
        Check(Invoice().Lines.Sum(l => l.Usage) == 40 && Reading(january.Id).Start == 140,
            "Approved adjustment recalculates invoice and next initial reading");
        var amount = Invoice().Total;
        var unpaidSnapshot = Invoice();
        using (var paymentOwner = new MainForm())
        using (var paymentTimer = new System.Windows.Forms.Timer { Interval = 100 })
        {
            Exception? failure = null;
            paymentTimer.Tick += (_, _) =>
            {
                if (Application.OpenForms.OfType<EditDialog>().FirstOrDefault() is not { } dialog) return;
                paymentTimer.Stop();
                try
                {
                    var fields = (FlowLayoutPanel)typeof(EditDialog).GetField("fields", BindingFlags.Instance | BindingFlags.NonPublic)!.GetValue(dialog)!;
                    Check(fields.Controls.OfType<ComboBox>().Count() == 1 && !fields.Controls.OfType<TextBox>().Any()
                        && fields.Controls.OfType<Label>().Single().Text.Contains($"{amount:N0}"),
                        "Payment dialog displays full amount and only allows choosing payment method");
                }
                catch (Exception e) { failure = e; }
                finally { dialog.Close(); }
            };
            paymentTimer.Start();
            var pages = new FeaturePages(paymentOwner, Role.Cashier, cashier);
            typeof(FeaturePages).GetMethod("TakePaymentDialog", BindingFlags.Instance | BindingFlags.NonPublic)!.Invoke(pages, [unpaidSnapshot]);
            if (failure is not null) throw failure;
        }
        Rejected(() => repo.TakePayment(cashier.CurrentUserId, unpaidSnapshot.Id, amount / 2, "Tiền mặt"), 51214,
            "SQL rejects payment below the full invoice amount");
        Rejected(() => repo.TakePayment(cashier.CurrentUserId, unpaidSnapshot.Id, amount + 1, "Tiền mặt"), 51214,
            "SQL rejects overpayment");
        Rejected(() => repo.TakePayment(cashier.CurrentUserId, unpaidSnapshot.Id, 0, "Tiền mặt"), 51214,
            "SQL rejects zero payment");
        Check(Invoice().Paid == 0 && Invoice().Payments.Count == 0, "Rejected payments leave invoice unpaid");
        cashier.TakePayment(unpaidSnapshot, "Chuyển khoản");
        Check(Invoice().Balance == 0 && Invoice().Payments.Count == 1 && Invoice().Payments.Single().Amount == amount,
            "One payment settles the full invoice amount");
        Rejected(() => cashier.TakePayment(unpaidSnapshot, "Chuyển khoản"), 51214, "Stale invoice cannot be paid twice");
        Rejected(() => clerk.RequestAdjustment(Invoice(), 130, "Already paid"), 51215, "Reject adjustment after payment");
        reader.RecordReading(Reading(january.Id), 140, "No usage");
        clerk.ReviewReading(Reading(january.Id), true);
        var zero = clerk.Invoices().Single(i => i.Contract == "SMOKE-CONTRACT" && i.Month.Month == 1);
        Check(zero.Total == 0 && zero.Lines.Count == 0, "Zero consumption produces a zero invoice");
        Check(manager.Reports().Any(r => r.Month == new DateTime(2026, 12, 1) && r.Paid >= amount), "Report reflects payment");
        var summaries = manager.Reports().ToDictionary(r => r.Month);
        var revenue = manager.Revenue();
        var tiers = manager.RevenueByTier();
        var routes = manager.RevenueByRoute();
        Check(revenue.Count > 0 && revenue.All(p => p.Total == p.Subtotal + p.Tax
                && p.Total == summaries[p.Month].Total && p.Paid == summaries[p.Month].Paid
                && p.Usage == summaries[p.Month].Usage && p.Cash + p.Transfer <= p.Paid
                && p.Subtotal == tiers.Where(t => t.Month == p.Month).Sum(t => t.Amount)
                && p.Subtotal == routes.Where(r => r.Month == p.Month).Sum(r => r.Subtotal)),
            "Revenue report matches invoices, tiers, routes and the summary report");

        clerk.SaveProfile(null, "Smoke Five Tiers", "Smoke Address", null, route.Id, "SMOKE-TIERS",
            TariffGroup.SinhHoat, "SMOKE-TIERS-METER", 0, new DateTime(2026, 12, 9));
        var tiersReading = reader.Readings().Single(r => r.Serial == "SMOKE-TIERS-METER" && r.PeriodId == december.Id);
        reader.RecordReading(tiersReading, 900, "All five tiers");
        clerk.ReviewReading(reader.Readings().Single(r => r.Serial == "SMOKE-TIERS-METER" && r.PeriodId == december.Id), true);
        var tiersInvoice = clerk.Invoices().Single(i => i.Contract == "SMOKE-TIERS");
        Check(tiersInvoice.Lines.OrderBy(l => l.Level).Select(l => l.Usage).SequenceEqual(new decimal[] { 100, 100, 200, 300, 200 }),
            "900 kWh splits correctly across all five tariff tiers");
        Check(tiersInvoice.Subtotal == tiersInvoice.Lines.Sum(l => decimal.Round(l.Usage * l.Rate, 0, MidpointRounding.AwayFromZero))
            && tiersInvoice.Tax == decimal.Round(tiersInvoice.Subtotal * tiersInvoice.TaxRate / 100, 0, MidpointRounding.AwayFromZero),
            "Tier amounts and VAT round to whole dong correctly");
        var admin = Service("admin");
        Check(admin.CanEditProfiles && admin.Accounts().Count > 0 && admin.Readers().Count > 0
            && admin.Meters().Count > 0 && admin.Contracts().Count > 0 && admin.RouteReports().Count > 0,
            "Seeded admin can access management and operational data");
        admin.CreatePeriod(new(2027, 2, 1), new(2027, 2, 28));
        admin.SaveTariff(null, "Admin test tariff", TariffGroup.SinhHoat, new(2027, 2, 1), null, 8,
            [1000, 2000, 3000, 4000, 5000]);
        Check(admin.Tariffs().Any(t => t.Name == "Admin test tariff"), "Admin can manage tariffs and periods");
        admin.SaveProfile(null, "Admin flow", "Admin test address", null, route.Id, "ADMIN-CONTRACT",
            TariffGroup.SinhHoat, "ADMIN-METER", 10, new(2027, 2, 1));
        MeterReading AdminReading() => admin.Readings().Single(r => r.Serial == "ADMIN-METER");
        admin.RecordReading(AdminReading(), 60, "Admin without route assignment");
        admin.ReviewReading(AdminReading(), false, "Admin review");
        Check(AdminReading().Status == ReadingStatus.Returned, "Admin can record without assignment and return readings");
        admin.RecordReading(AdminReading(), 70, "Corrected");
        admin.ReviewReading(AdminReading(), true);
        BillingInvoice AdminInvoice() => admin.Invoices().Single(i => i.Contract == "ADMIN-CONTRACT");
        admin.RequestAdjustment(AdminInvoice(), 65, "Admin adjustment");
        var adminRequest = admin.Adjustments().Single(a => a.InvoiceId == AdminInvoice().Id);
        admin.ReviewAdjustment(adminRequest, true);
        Check(AdminInvoice().EndReading == 65 && AdminInvoice().Lines.Sum(l => l.Usage) == 55,
            "Admin can confirm readings, request and approve invoice adjustment");
        admin.TakePayment(AdminInvoice(), "Tiền mặt");
        Check(AdminInvoice().Balance == 0 && admin.InvoiceForPrint(AdminInvoice().Id).Invoice.Id == AdminInvoice().Id
            && admin.Reports().Any(r => r.Month == new DateTime(2027, 2, 1)),
            "Admin can collect payment, retrieve invoice for print and view reports");
        var adminSession = auth.SignInAsync("admin", "123456", CancellationToken.None).GetAwaiter().GetResult()!;
        using (var adminForm = new MainForm(adminSession, admin))
        {
            var menu = (FlowLayoutPanel)typeof(MainForm).GetField("menu", BindingFlags.Instance | BindingFlags.NonPublic)!.GetValue(adminForm)!;
            Check(menu.Controls.Cast<Control>().Select(c => c.Text).Order().SequenceEqual(
                new[] { "Hồ sơ", "Công tơ", "Hợp đồng", "Biểu giá", "Kỳ ghi điện", "Chỉ số", "Hóa đơn", "Điều chỉnh", "Báo cáo", "Doanh thu", "Tài khoản" }.Order()),
                "Admin sees all eleven navigation pages");
            var adminPages = new FeaturePages(adminForm, Role.Admin, admin);
            var actions = (GridAction[])typeof(FeaturePages).GetMethod("InvoiceActions", BindingFlags.Instance | BindingFlags.NonPublic)!
                .Invoke(adminPages, [tiersInvoice])!;
            Check(actions.Select(a => a.Label).Order().SequenceEqual(new[] { "Thu tiền", "In hóa đơn", "Yêu cầu điều chỉnh" }.Order()),
                "Admin invoice UI exposes payment, printing and adjustment together");
        }
        Console.WriteLine("ALL BUSINESS SMOKE TESTS PASSED");
    }
}
