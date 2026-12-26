using System.Net;
using System.Text.RegularExpressions;
using HospitalManagement.DataAccess.Context;
using HospitalManagement.Domain.Entities;
using HospitalManagement.Web.Infrastructure;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace HospitalManagement.Tests;

/// <summary>
/// End-to-end tests against a real PostgreSQL database.
/// Set HOSPITAL_TEST_DB to a connection string; the database is dropped and recreated.
/// </summary>
public sealed class HospitalFactory : WebApplicationFactory<Program>
{
    public const string Password = "Deneme-12345";

    public HospitalFactory()
    {
        var connection = Environment.GetEnvironmentVariable("HOSPITAL_TEST_DB")
            ?? "Host=localhost;Database=hospital_test;Username=postgres;Password=postgres";
        if (!connection.Contains("test", StringComparison.OrdinalIgnoreCase))
            throw new InvalidOperationException("HOSPITAL_TEST_DB must point to a test database.");

        AppContext.SetSwitch("Npgsql.EnableLegacyTimestampBehavior", true);
        using (var db = new ApplicationDbContext(new DbContextOptionsBuilder<ApplicationDbContext>().UseNpgsql(connection).Options))
            db.Database.EnsureDeleted();

        Environment.SetEnvironmentVariable("ConnectionStrings__DefaultConnection", connection);
        Environment.SetEnvironmentVariable("SeedAdmin__UserName", "admin");
        Environment.SetEnvironmentVariable("SeedAdmin__Password", Password);
        Environment.SetEnvironmentVariable("SeedDemoData", "true");
    }

    protected override void ConfigureWebHost(IWebHostBuilder builder) => builder.UseEnvironment("Testing");

    public T Read<T>(Func<ApplicationDbContext, T> query)
    {
        using var scope = Services.CreateScope();
        return query(scope.ServiceProvider.GetRequiredService<ApplicationDbContext>());
    }

    public Browser Open() => new(CreateClient(new WebApplicationFactoryClientOptions { BaseAddress = new Uri("https://localhost") }));

    public async Task<Browser> LoginAs(string userName)
    {
        var browser = Open();
        await browser.Post("/Account/Login", "/Account/Login", ("UserName", userName), ("Password", Password));
        return browser;
    }
}

public sealed class Browser(HttpClient client)
{
    public Uri Address { get; private set; }

    public async Task<string> Get(string url, HttpStatusCode expected = HttpStatusCode.OK)
    {
        var response = await client.GetAsync(url);
        var html = WebUtility.HtmlDecode(await response.Content.ReadAsStringAsync());
        Assert.True(response.StatusCode == expected, $"{url}: {(int)response.StatusCode}\n{html}");
        Address = response.RequestMessage.RequestUri;
        return html;
    }

    public async Task<string> Post(string formPage, string url, params (string Key, object Value)[] fields)
    {
        var token = Regex.Match(await Get(formPage), "__RequestVerificationToken\"[^>]*value=\"([^\"]+)\"").Groups[1].Value;
        var response = await client.PostAsync(url, new FormUrlEncodedContent(fields
            .Select(f => KeyValuePair.Create(f.Key, Convert.ToString(f.Value, System.Globalization.CultureInfo.InvariantCulture)))
            .Append(KeyValuePair.Create("__RequestVerificationToken", token))));
        var html = WebUtility.HtmlDecode(await response.Content.ReadAsStringAsync());
        Assert.True(response.IsSuccessStatusCode || response.StatusCode == HttpStatusCode.Forbidden, $"{url}: {(int)response.StatusCode}\n{html}");
        Address = response.RequestMessage.RequestUri;
        return html;
    }

    public Guid Id => Guid.Parse(Address.Segments[^1]);
}

public class HospitalTests(HospitalFactory factory) : IClassFixture<HospitalFactory>
{
    private static readonly DateTime Day = DatabaseInitializer.NextWorkday(DateTime.Today.AddDays(7));

    private Task<Guid> PatientId() => Task.FromResult(factory.Read(db => db.Patients.OrderBy(p => p.IdentityNumber).First().Id));
    private Guid DoctorId(string userName) => factory.Read(db => db.Doctors.Single(d => d.User.UserName == userName).Id);

    private async Task<(string Html, Guid Id)> Book(Browser browser, string doctor, DateTime day, string time)
    {
        var html = await browser.Post("/Appointment/Create", "/Appointment/Create", ("PatientId", await PatientId()), ("DoctorId", DoctorId(doctor)),
            ("AppointmentDate", Tr.Iso(day)), ("StartTime", time), ("Type", "Regular"));
        return (html, html.Contains("Randevu oluşturuldu.") ? browser.Id : Guid.Empty);
    }

    /// <summary>Books an appointment for doktor1 and records its examination.</summary>
    private async Task<(Browser Doctor, Guid RecordId)> Examine(string time)
    {
        var (_, appointmentId) = await Book(await factory.LoginAs("resepsiyon"), "doktor1", Day, time);
        var doctor = await factory.LoginAs("doktor1");
        var html = await doctor.Post($"/MedicalRecord/Create?appointmentId={appointmentId}", "/MedicalRecord/Create",
            ("AppointmentId", appointmentId), ("ChiefComplaint", "Baş ağrısı"), ("Diagnosis", "Deneme tanısı"));
        Assert.Contains("Muayene kaydedildi.", html);
        return (doctor, doctor.Id);
    }

    [Fact]
    public async Task Pages_require_login()
    {
        var html = await factory.Open().Get("/Patient");
        Assert.Contains("Giriş yap", html);
        Assert.DoesNotContain("Deneme", html);
    }

    [Fact]
    public async Task Repeated_wrong_passwords_lock_the_account()
    {
        var browser = factory.Open();
        for (var i = 0; i < 5; i++)
            Assert.Contains("parola hatalı", await browser.Post("/Account/Login", "/Account/Login", ("UserName", "kimse"), ("Password", "yanlis")));
        Assert.Contains("Çok fazla hatalı deneme", await browser.Post("/Account/Login", "/Account/Login", ("UserName", "kimse"), ("Password", "yanlis")));
    }

    [Theory]
    [InlineData("admin", "/", "/Patient", "/Patient/Create", "/Doctor", "/Doctor/Create", "/Appointment", "/Appointment/Create", "/MedicalRecord", "/Prescription",
        "/Medication", "/Medication/Create", "/LabTest", "/LabTest/Create", "/LabTest/Requests", "/Billing", "/Billing/RevenueReport", "/User", "/User/Create", "/Definition", "/Account/Password")]
    [InlineData("doktor1", "/", "/Patient", "/Doctor", "/Appointment", "/MedicalRecord", "/Prescription", "/Medication", "/LabTest/Requests")]
    [InlineData("resepsiyon", "/", "/Patient/Create", "/Appointment/Create", "/Billing")]
    [InlineData("laborant", "/", "/LabTest", "/LabTest/Requests")]
    public async Task Pages_open(string userName, params string[] pages)
    {
        var browser = await factory.LoginAs(userName);
        foreach (var page in pages)
            await browser.Get(page);
    }

    [Theory]
    [InlineData("resepsiyon", "/MedicalRecord")]
    [InlineData("resepsiyon", "/User")]
    [InlineData("laborant", "/Billing")]
    [InlineData("doktor1", "/Billing")]
    [InlineData("hemsire", "/Definition")]
    public async Task Other_roles_are_turned_away(string userName, string page) =>
        await (await factory.LoginAs(userName)).Get(page, HttpStatusCode.Forbidden);

    [Fact]
    public async Task Patient_can_be_saved_found_and_edited()
    {
        var desk = await factory.LoginAs("resepsiyon");
        (string, object)[] fields = [("IdentityNumber", "00000000099"), ("FirstName", "Işıl"), ("LastName", "Çağrı"),
            ("DateOfBirth", "1990-05-01"), ("Gender", "Female"), ("PhoneNumber", "0500")];
        Assert.Contains("Hasta kaydedildi.", await desk.Post("/Patient/Create", "/Patient/Create", fields));
        var id = desk.Id;
        Assert.Contains("kayıtlı bir hasta var", await desk.Post("/Patient/Create", "/Patient/Create", fields));
        Assert.Contains("Işıl Çağrı", await desk.Get("/Patient?q=00000000099"));

        var edit = await desk.Get($"/Patient/Edit/{id}");
        Assert.Contains("1990-05-01", edit);
        Assert.Contains("0511", await desk.Post($"/Patient/Edit/{id}", $"/Patient/Edit/{id}",
            [.. fields.SkipLast(1), ("PhoneNumber", "0511"), ("Id", id)]));
    }

    [Fact]
    public async Task Same_slot_cannot_be_booked_twice()
    {
        var desk = await factory.LoginAs("resepsiyon");
        var slots = $"/Appointment/Slots?doctorId={DoctorId("doktor2")}&date={Tr.Iso(Day)}";
        Assert.Contains("10:00", await desk.Get(slots));

        var (html, id) = await Book(desk, "doktor2", Day, "10:00");
        Assert.Contains("Randevu oluşturuldu.", html);
        Assert.DoesNotContain("10:00", await desk.Get(slots));
        Assert.Contains("uygun değil", (await Book(desk, "doktor2", Day, "10:00")).Html);
        Assert.Contains("uygun değil", (await Book(desk, "doktor2", Day, "20:00")).Html);
        Assert.Contains("Geçmiş", (await Book(desk, "doktor2", DateTime.Today.AddDays(-7), "10:00")).Html);

        Assert.Contains("iptal edildi", await desk.Post($"/Appointment/Details/{id}", "/Appointment/Cancel", ("id", id)));
        Assert.Contains("Randevu oluşturuldu.", (await Book(desk, "doktor2", Day, "10:00")).Html);
    }

    [Fact]
    public async Task Approved_leave_closes_the_day()
    {
        var day = DatabaseInitializer.NextWorkday(DateTime.Today.AddDays(30));
        var id = DoctorId("doktor2");
        var doctor = await factory.LoginAs("doktor2");
        Assert.Contains("İzin isteği gönderildi.", await doctor.Post($"/Doctor/Details/{id}", "/Doctor/RequestLeave",
            ("DoctorId", id), ("StartDate", Tr.Iso(day)), ("EndDate", Tr.Iso(day)), ("Reason", "Kongre")));

        var admin = await factory.LoginAs("admin");
        var leaveId = factory.Read(db => db.DoctorLeaves.Single(l => l.DoctorId == id).Id);
        await admin.Post($"/Doctor/Details/{id}", "/Doctor/DecideLeave", ("id", leaveId), ("doctorId", id), ("approve", "true"));
        Assert.Equal("[]", await admin.Get($"/Appointment/Slots?doctorId={id}&date={Tr.Iso(day)}"));
    }

    [Fact]
    public async Task Examination_belongs_to_the_doctor_of_the_appointment()
    {
        var (_, recordId) = await Examine("11:00");
        var appointment = factory.Read(db => db.MedicalRecords.Where(r => r.Id == recordId).Select(r => r.Appointment).Single());
        Assert.Equal("Completed", appointment.Status);

        await (await factory.LoginAs("doktor2")).Get($"/MedicalRecord/Edit/{recordId}", HttpStatusCode.Forbidden);
    }

    [Fact]
    public async Task Prescription_lowers_stock_only_when_there_is_enough()
    {
        var (doctor, recordId) = await Examine("12:00");
        var medicine = factory.Read(db => db.Medications.Single(m => m.StockQuantity == 5));
        await doctor.Post($"/MedicalRecord/Details/{recordId}", "/Prescription/Create", ("medicalRecordId", recordId));
        var id = doctor.Id;

        Task<string> Add(int quantity) => doctor.Post($"/Prescription/Details/{id}", "/Prescription/AddItem", ("PrescriptionId", id),
            ("MedicationId", medicine.Id), ("Dosage", "1 tablet"), ("Frequency", "Günde 1"), ("Quantity", quantity));
        await Add(3);
        await Add(3);

        var nurse = await factory.LoginAs("hemsire");
        Assert.Contains("stok yetersiz", await nurse.Post($"/Prescription/Details/{id}", "/Prescription/Fill", ("id", id)));

        var itemId = factory.Read(db => db.PrescriptionItems.First(i => i.PrescriptionId == id).Id);
        await doctor.Post($"/Prescription/Details/{id}", "/Prescription/RemoveItem", ("id", itemId), ("prescriptionId", id));
        Assert.Contains("teslim edildi", await nurse.Post($"/Prescription/Details/{id}", "/Prescription/Fill", ("id", id)));
        Assert.Equal(2, factory.Read(db => db.Medications.Single(m => m.Id == medicine.Id).StockQuantity));
        Assert.Contains("değiştirilemez", await doctor.Post("/Account/Password", "/Prescription/AddItem", ("PrescriptionId", id),
            ("MedicationId", medicine.Id), ("Dosage", "1"), ("Frequency", "1"), ("Quantity", 1)));
    }

    [Fact]
    public async Task Laboratory_result_is_entered_and_then_verified_by_a_doctor()
    {
        var (doctor, recordId) = await Examine("13:00");
        var tests = factory.Read(db => db.LabTests.Take(2).Select(t => t.Id).ToList());
        Assert.Contains("laboratuvara gönderildi", await doctor.Post($"/MedicalRecord/Details/{recordId}", "/LabTest/CreateRequest",
            ("medicalRecordId", recordId), ("testIds", tests[0]), ("testIds", tests[1]), ("priority", "Urgent")));
        var id = doctor.Id;
        var items = factory.Read(db => db.LabTestRequestItems.Where(i => i.LabTestRequestId == id).Select(i => i.Id).ToList());

        var technician = await factory.LoginAs("laborant");
        Assert.Contains("Sürüyor", await technician.Post($"/LabTest/RequestDetails/{id}", "/LabTest/EnterResult",
            ("id", items[0]), ("requestId", id), ("resultValue", "13,8 g/dL"), ("referenceRange", "12-16")));
        await technician.Post($"/LabTest/RequestDetails/{id}", "/LabTest/EnterResult", ("id", items[1]), ("requestId", id), ("resultValue", "92"));
        Assert.Equal("Completed", factory.Read(db => db.LabTestRequests.Single(r => r.Id == id).Status));

        Assert.Contains("Sonuç onaylandı.", await doctor.Post($"/LabTest/RequestDetails/{id}", "/LabTest/Verify", ("id", items[0]), ("requestId", id)));
        Assert.Contains("değiştirilemez", await technician.Post($"/LabTest/RequestDetails/{id}", "/LabTest/EnterResult",
            ("id", items[0]), ("requestId", id), ("resultValue", "1")));
    }

    [Fact]
    public async Task Invoice_totals_and_payments_add_up()
    {
        var desk = await factory.LoginAs("resepsiyon");
        var patientId = await PatientId();
        await desk.Post($"/Patient/Details/{patientId}", "/Billing/Create", ("patientId", patientId));
        var id = desk.Id;
        var page = $"/Billing/Details/{id}";

        // 2 x 100.50 = 201; 10% discount = 180.90; 20% tax = 217.08
        Assert.Contains("217,08 TL", await desk.Post(page, "/Billing/AddItem", ("InvoiceId", id), ("Description", "Muayene"),
            ("ServiceType", "Consultation"), ("Quantity", 2), ("UnitPrice", "100.50"), ("Discount", 10), ("TaxRate", 20)));
        Assert.Contains("fazla olamaz", await desk.Post(page, "/Billing/Pay", ("InvoiceId", id), ("Amount", "217.09"), ("PaymentMethod", "Cash")));
        Assert.Contains("Kısmen ödendi", await desk.Post(page, "/Billing/Pay", ("InvoiceId", id), ("Amount", "17.08"), ("PaymentMethod", "Cash")));
        Assert.Contains("iptal edilemez", await desk.Post(page, "/Billing/Cancel", ("id", id)));
        await desk.Post(page, "/Billing/Pay", ("InvoiceId", id), ("Amount", "200"), ("PaymentMethod", "Credit Card"));
        Assert.Equal("Paid", factory.Read(db => db.Invoices.Single(i => i.Id == id).Status));
        Assert.Contains("217,08 TL", await desk.Get("/Billing/RevenueReport"));
    }

    [Fact]
    public async Task New_doctor_gets_an_account_and_working_hours()
    {
        var admin = await factory.LoginAs("admin");
        var html = await admin.Post("/User/Create", "/User/Create", ("FirstName", "Yeni"), ("LastName", "Hekim"), ("UserName", "yenihekim"),
            ("Email", "yenihekim@example.com"), ("Role", "Doctor"), ("Password", HospitalFactory.Password));
        Assert.Contains("Yeni Hekim", html);

        var (userId, departmentId, specialtyId) = factory.Read(db =>
            (db.Users.Single(u => u.UserName == "yenihekim").Id, db.Departments.First().Id, db.Specialties.First().Id));
        Assert.Contains("Doktor eklendi.", await admin.Post("/Doctor/Create", "/Doctor/Create", ("UserId", userId), ("DepartmentId", departmentId),
            ("SpecialtyId", specialtyId), ("LicenseNumber", "YENI-1"), ("ConsultationFee", "950.50"), ("IsAvailableForAppointment", "true")));
        Assert.Contains("950,50 TL", await admin.Get($"/Doctor/Details/{admin.Id}"));
    }

    [Fact]
    public async Task Closing_an_account_ends_its_session()
    {
        var admin = await factory.LoginAs("admin");
        await admin.Post("/User/Create", "/User/Create", ("FirstName", "Geçici"), ("LastName", "Çalışan"), ("UserName", "gecici"),
            ("Email", "gecici@example.com"), ("Role", "Nurse"), ("Password", HospitalFactory.Password));
        var nurse = await factory.LoginAs("gecici");
        Assert.Contains("Hastalar", await nurse.Get("/Patient"));

        var id = factory.Read(db => db.Users.Single(u => u.UserName == "gecici").Id);
        await admin.Post("/User", "/User/SetActive", ("id", id), ("active", "false"));
        Assert.Contains("Giriş yap", await nurse.Get("/Patient"));
    }
}
