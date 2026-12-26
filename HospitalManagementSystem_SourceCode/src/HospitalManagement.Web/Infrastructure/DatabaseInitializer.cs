using HospitalManagement.Business.Interfaces;
using HospitalManagement.DataAccess.Context;
using HospitalManagement.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace HospitalManagement.Web.Infrastructure
{
    /// <summary>Creates the database, the roles, the first administrator and (optionally) sample data.</summary>
    public static class DatabaseInitializer
    {
        public static async Task InitializeAsync(WebApplication app)
        {
            using var scope = app.Services.CreateScope();
            var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
            var users = scope.ServiceProvider.GetRequiredService<IUserService>();

            // The schema is created from the model until a first migration is added
            if (db.Database.GetMigrations().Any())
                await db.Database.MigrateAsync();
            else
                await db.Database.EnsureCreatedAsync();

            foreach (var name in AppRoles.All)
            {
                if (!await db.Roles.AnyAsync(r => r.Name == name))
                    db.Roles.Add(new Role { Name = name, Description = Tr.Text(name) });
            }
            await db.SaveChangesAsync();

            var userName = app.Configuration["SeedAdmin:UserName"];
            var password = app.Configuration["SeedAdmin:Password"];
            if (string.IsNullOrWhiteSpace(userName) || string.IsNullOrWhiteSpace(password))
                return;

            if (await users.GetUserByUsernameAsync(userName) == null)
                await users.CreateUserAsync(NewUser(userName, "Sistem", "Yöneticisi"), password, new List<string> { AppRoles.Admin });

            if (app.Configuration.GetValue<bool>("SeedDemoData") && !await db.Patients.AnyAsync())
                await AddDemoDataAsync(db, users, userName, password);
        }

        private static User NewUser(string userName, string firstName, string lastName) =>
            new() { UserName = userName, Email = userName + "@example.com", FirstName = firstName, LastName = lastName };

        private static async Task AddDemoDataAsync(ApplicationDbContext db, IUserService users, string adminName, string password)
        {
            var departments = new[] { "Dahiliye", "Kardiyoloji" }.Select(n => new Department { Name = n }).ToArray();
            var specialties = new[] { "İç Hastalıkları", "Kardiyoloji" }.Select(n => new Specialty { Name = n }).ToArray();
            db.AddRange(departments);
            db.AddRange(specialties);
            db.LabTests.AddRange(
                new LabTest { Name = "Tam kan sayımı", Department = "Hematoloji", Price = 250 },
                new LabTest { Name = "Açlık kan şekeri", Department = "Biyokimya", Price = 120 },
                new LabTest { Name = "TSH", Department = "Hormon", Price = 180 });
            db.Medications.AddRange(
                new Medication { Name = "Örnek Ağrı Kesici", DosageForm = "Tablet", Strength = "500 mg", StockQuantity = 200, UnitPrice = 45 },
                new Medication { Name = "Örnek Tansiyon İlacı", DosageForm = "Tablet", Strength = "10 mg", StockQuantity = 5, UnitPrice = 90 });
            await db.SaveChangesAsync();

            // Every sample account uses the administrator's password
            var people = new[] { ("doktor1", "Derya", "Örnek", AppRoles.Doctor), ("doktor2", "Kaan", "Örnek", AppRoles.Doctor),
                ("hemsire", "Selin", "Örnek", AppRoles.Nurse), ("resepsiyon", "Emre", "Örnek", AppRoles.Receptionist),
                ("laborant", "Naz", "Örnek", AppRoles.LabTechnician) };
            foreach (var (userName, first, last, role) in people)
                await users.CreateUserAsync(NewUser(userName, first, last), password, new List<string> { role });

            var doctors = new List<Doctor>();
            for (var i = 0; i < 2; i++)
            {
                var user = await users.GetUserByUsernameAsync("doktor" + (i + 1));
                var doctor = new Doctor
                {
                    UserId = user.Id, DepartmentId = departments[i].Id, SpecialtyId = specialties[i].Id,
                    LicenseNumber = "ORNEK-" + (i + 1), ConsultationFee = 800 + 200 * i
                };
                AddDefaultSchedule(doctor);
                doctors.Add(doctor);
            }
            db.Doctors.AddRange(doctors);

            var names = new[] { ("Ayla", "Deneme", "Female"), ("Bora", "Deneme", "Male"), ("Ceren", "Deneme", "Female"), ("Doruk", "Deneme", "Male") };
            var patients = names.Select((n, i) => new Patient
            {
                // Real identity numbers never start with zero
                IdentityNumber = $"0000000000{i + 1}", FirstName = n.Item1, LastName = n.Item2, Gender = n.Item3,
                DateOfBirth = new DateTime(1970 + i * 9, 3 + i, 12), PhoneNumber = $"0500 000 00 0{i + 1}", City = "İstanbul", Country = "Türkiye"
            }).ToArray();
            db.Patients.AddRange(patients);

            var admin = await users.GetUserByUsernameAsync(adminName);
            var day = NextWorkday(DateTime.Today);
            for (var i = 0; i < patients.Length; i++)
            {
                var start = TimeSpan.FromMinutes(9 * 60 + 30 * i);
                db.Appointments.Add(new Appointment
                {
                    PatientId = patients[i].Id, DoctorId = doctors[i % 2].Id, DepartmentId = doctors[i % 2].DepartmentId,
                    AppointmentDate = day, StartTime = start, EndTime = start.Add(TimeSpan.FromMinutes(30)),
                    Status = "Scheduled", Type = i == 3 ? "Follow-up" : "Regular", CreatedById = admin.Id
                });
            }
            await db.SaveChangesAsync();
        }

        public static void AddDefaultSchedule(Doctor doctor)
        {
            for (var day = 1; day <= 5; day++)
                doctor.DoctorSchedules.Add(new DoctorSchedule
                {
                    DayOfWeek = day, StartTime = TimeSpan.FromHours(9), EndTime = TimeSpan.FromHours(17), MaxAppointments = 16
                });
        }

        public static DateTime NextWorkday(DateTime date)
        {
            while (date.DayOfWeek is DayOfWeek.Saturday or DayOfWeek.Sunday)
                date = date.AddDays(1);
            return date;
        }
    }
}
