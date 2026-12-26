using System.Globalization;
using HospitalManagement.Business.Interfaces;
using HospitalManagement.Business.Services;
using HospitalManagement.DataAccess.Context;
using HospitalManagement.DataAccess.Interfaces;
using HospitalManagement.DataAccess.Repositories;
using HospitalManagement.DataAccess.UnitOfWork;
using HospitalManagement.Web.Infrastructure;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

// Dates come from forms without a time zone; store them as they are
AppContext.SetSwitch("Npgsql.EnableLegacyTimestampBehavior", true);
// Browsers always send numbers as 12.5. Turkish formatting for display is in Infrastructure/Tr.cs
CultureInfo.DefaultThreadCurrentCulture = CultureInfo.DefaultThreadCurrentUICulture = CultureInfo.InvariantCulture;

var builder = WebApplication.CreateBuilder(args);
builder.Configuration.AddJsonFile("appsettings.Local.json", optional: true).AddEnvironmentVariables();

builder.Services.AddDbContext<ApplicationDbContext>(options => options
    .UseNpgsql(builder.Configuration.GetConnectionString("DefaultConnection"))
    .UseLazyLoadingProxies());

builder.Services.AddScoped(typeof(IGenericRepository<>), typeof(GenericRepository<>));
builder.Services.AddScoped<IUnitOfWork, UnitOfWork>();
builder.Services.AddScoped<IUserService, UserService>();
builder.Services.AddScoped<IPatientService, PatientService>();
builder.Services.AddScoped<IDoctorService, DoctorService>();
builder.Services.AddScoped<IAppointmentService, AppointmentService>();
builder.Services.AddScoped<IMedicalRecordService, MedicalRecordService>();
builder.Services.AddScoped<IPrescriptionService, PrescriptionService>();
builder.Services.AddScoped<ILabTestService, LabTestService>();
builder.Services.AddScoped<IBillingService, BillingService>();

builder.Services.AddMemoryCache();
builder.Services.AddAuthentication(CookieAuthenticationDefaults.AuthenticationScheme).AddCookie(options =>
{
    options.LoginPath = "/Account/Login";
    options.AccessDeniedPath = "/Account/Denied";
    options.ExpireTimeSpan = TimeSpan.FromHours(1);
    options.Events.OnValidatePrincipal = SessionValidator.ValidateAsync;
});
builder.Services.AddAuthorization(options =>
    options.FallbackPolicy = new AuthorizationPolicyBuilder().RequireAuthenticatedUser().Build());

builder.Services.AddControllersWithViews(options =>
{
    options.Filters.Add<ConcurrencyFilter>();
    options.Filters.Add(new AutoValidateAntiforgeryTokenAttribute());
    var messages = options.ModelBindingMessageProvider;
    messages.SetValueMustNotBeNullAccessor(_ => "Bu alan zorunludur.");
    messages.SetValueIsInvalidAccessor(_ => "Geçerli bir değer girin.");
    messages.SetAttemptedValueIsInvalidAccessor((_, _) => "Geçerli bir değer girin.");
    messages.SetValueMustBeANumberAccessor(_ => "Bir sayı girin.");
});

var app = builder.Build();
await DatabaseInitializer.InitializeAsync(app);

if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Home/Error");
    app.UseHsts();
    app.UseHttpsRedirection();
}
app.UseStaticFiles();
app.UseRouting();
app.UseAuthentication();
app.UseAuthorization();
app.MapControllerRoute("default", "{controller=Home}/{action=Index}/{id?}");
app.Run();

public partial class Program { }
