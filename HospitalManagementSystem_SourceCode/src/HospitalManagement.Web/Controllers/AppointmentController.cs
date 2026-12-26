using HospitalManagement.Business.Interfaces;
using HospitalManagement.DataAccess.Interfaces;
using HospitalManagement.Domain.Entities;
using HospitalManagement.Web.Infrastructure;
using HospitalManagement.Web.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;

namespace HospitalManagement.Web.Controllers
{
    public class AppointmentController(IAppointmentService appointments, IDoctorService doctors, IPatientService patients) : AppController
    {
        private static readonly TimeSpan SlotLength = TimeSpan.FromMinutes(30);

        public async Task<IActionResult> Index(DateTime? date, Guid? doctorId)
        {
            var day = (date ?? DateTime.Today).Date;
            ViewBag.Date = day;
            ViewBag.DoctorId = doctorId;
            await FillListsAsync();
            return View((await appointments.GetAppointmentsByDateAsync(day))
                .Where(a => doctorId == null || a.DoctorId == doctorId)
                .OrderBy(a => a.StartTime).ToList());
        }

        public async Task<IActionResult> Details(Guid id)
        {
            var appointment = await appointments.GetAppointmentByIdAsync(id);
            return appointment == null ? NotFound() : View(appointment);
        }

        /// <summary>Free times of a doctor on a day; used by the form.</summary>
        public async Task<IActionResult> Slots(Guid doctorId, DateTime date)
        {
            var slots = date.Date < DateTime.Today ? Enumerable.Empty<TimeSpan>() : await appointments.GetAvailableTimeSlotsAsync(doctorId, date);
            return Json(slots.Where(s => date.Date.Add(s) > DateTime.Now).Select(Tr.Time));
        }

        [Authorize(Roles = AppRoles.FrontDesk)]
        public async Task<IActionResult> Create(Guid? patientId)
        {
            await FillListsAsync();
            return View("Form", new AppointmentInput { PatientId = patientId ?? Guid.Empty, AppointmentDate = DateTime.Today });
        }

        [HttpPost, Authorize(Roles = AppRoles.FrontDesk)]
        public Task<IActionResult> Create(AppointmentInput input) => SaveAsync(input, null);

        [Authorize(Roles = AppRoles.FrontDesk)]
        public async Task<IActionResult> Edit(Guid id)
        {
            var a = await appointments.GetAppointmentByIdAsync(id);
            if (a is not { Status: "Scheduled" })
                return NotFound();

            await FillListsAsync();
            return View("Form", new AppointmentInput
            {
                Id = a.Id, PatientId = a.PatientId, DoctorId = a.DoctorId, AppointmentDate = a.AppointmentDate,
                StartTime = a.StartTime, Type = a.Type, Notes = a.Notes
            });
        }

        [HttpPost, Authorize(Roles = AppRoles.FrontDesk)]
        public async Task<IActionResult> Edit(AppointmentInput input)
        {
            var existing = await appointments.GetAppointmentByIdAsync(input.Id);
            return existing is { Status: "Scheduled" } ? await SaveAsync(input, existing) : NotFound();
        }

        [HttpPost, Authorize(Roles = AppRoles.FrontDesk)]
        public async Task<IActionResult> Cancel(Guid id)
        {
            Report(await appointments.CancelAppointmentAsync(id), "Randevu iptal edildi.", "Bu randevu iptal edilemez.");
            return RedirectToAction(nameof(Details), new { id });
        }

        [HttpPost, Authorize(Roles = AppRoles.FrontDesk)]
        public async Task<IActionResult> NoShow(Guid id)
        {
            Report(await appointments.MarkNoShowAsync(id), "Hasta gelmedi olarak işaretlendi.", "Bu randevunun durumu değiştirilemez.");
            return RedirectToAction(nameof(Details), new { id });
        }

        private async Task<IActionResult> SaveAsync(AppointmentInput input, Appointment existing)
        {
            var doctor = await doctors.GetDoctorByIdAsync(input.DoctorId);
            if (doctor == null)
                ModelState.AddModelError(nameof(input.DoctorId), "Bir doktor seçin.");
            if (await patients.GetPatientByIdAsync(input.PatientId) == null)
                ModelState.AddModelError(nameof(input.PatientId), "Bir hasta seçin.");

            var moved = existing == null || existing.AppointmentDate != input.AppointmentDate.Date || existing.StartTime != input.StartTime;
            if (moved && input.AppointmentDate.Date.Add(input.StartTime) <= DateTime.Now)
                ModelState.AddModelError(nameof(input.AppointmentDate), "Geçmiş bir zamana randevu verilemez.");

            if (ModelState.IsValid)
            {
                var appointment = new Appointment
                {
                    PatientId = input.PatientId, DoctorId = doctor.Id, DepartmentId = doctor.DepartmentId,
                    AppointmentDate = input.AppointmentDate.Date, StartTime = input.StartTime, EndTime = input.StartTime.Add(SlotLength),
                    Status = "Scheduled", Type = input.Type, Notes = input.Notes, CreatedById = UserId
                };
                if (existing != null)
                    appointment.Id = existing.Id;

                if (existing == null ? await appointments.CreateAppointmentAsync(appointment) : await appointments.UpdateAppointmentAsync(appointment))
                {
                    Report(true, existing == null ? "Randevu oluşturuldu." : "Randevu güncellendi.", null);
                    return RedirectToAction(nameof(Details), new { id = appointment.Id });
                }
                ModelState.AddModelError(nameof(input.StartTime), "Doktor bu saatte uygun değil. Başka bir saat seçin.");
            }

            await FillListsAsync();
            return View("Form", input);
        }

        private async Task FillListsAsync()
        {
            ViewBag.Doctors = (await doctors.GetAllDoctorsAsync()).Where(d => d.IsAvailableForAppointment)
                .OrderBy(d => d.Department.Name).Select(d => new SelectListItem($"{Tr.Name(d)}, {d.Department.Name}", d.Id.ToString())).ToList();
            ViewBag.Patients = (await patients.GetAllPatientsAsync()).Where(p => p.IsActive)
                .OrderBy(p => p.FirstName).Select(p => new SelectListItem($"{Tr.Name(p)} ({p.IdentityNumber})", p.Id.ToString())).ToList();
        }
    }
}
