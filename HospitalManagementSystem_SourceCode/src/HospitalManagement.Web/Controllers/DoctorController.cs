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
    public class DoctorController(IDoctorService doctors, IUserService users, IGenericRepository<Department> departments, IGenericRepository<Specialty> specialties) : AppController
    {
        public async Task<IActionResult> Index(string q)
        {
            ViewBag.Query = q;
            var list = string.IsNullOrWhiteSpace(q) ? await doctors.GetAllDoctorsAsync() : await doctors.SearchDoctorsAsync(q.Trim());
            return View(list.OrderBy(d => d.Department.Name).ThenBy(d => d.User.FirstName).ToList());
        }

        public async Task<IActionResult> Details(Guid id)
        {
            var doctor = await doctors.GetDoctorByIdAsync(id);
            return doctor == null ? NotFound() : View(doctor);
        }

        [Authorize(Roles = AppRoles.Admin)]
        public async Task<IActionResult> Create(Guid? userId)
        {
            await FillListsAsync();
            return View("Form", new DoctorInput { UserId = userId ?? Guid.Empty });
        }

        [HttpPost, Authorize(Roles = AppRoles.Admin)]
        public async Task<IActionResult> Create(DoctorInput input)
        {
            await FillListsAsync();
            var candidates = (List<SelectListItem>)ViewBag.Users;
            if (candidates.All(u => u.Value != input.UserId.ToString()))
                ModelState.AddModelError(nameof(input.UserId), "Doktor görevi olan bir kullanıcı seçin.");
            await CheckListsAsync(input);
            if (!ModelState.IsValid)
                return View("Form", input);

            var doctor = ToEntity(input);
            DatabaseInitializer.AddDefaultSchedule(doctor);
            if (!await doctors.CreateDoctorAsync(doctor))
                return DuplicateLicense(input);

            Report(true, "Doktor eklendi. Çalışma saatleri hafta içi 09.00-17.00 olarak ayarlandı.", null);
            return RedirectToAction(nameof(Details), new { id = doctor.Id });
        }

        [Authorize(Roles = AppRoles.Admin)]
        public async Task<IActionResult> Edit(Guid id)
        {
            var d = await doctors.GetDoctorByIdAsync(id);
            if (d == null)
                return NotFound();

            await FillListsAsync();
            return View("Form", new DoctorInput
            {
                Id = d.Id, UserId = d.UserId, DepartmentId = d.DepartmentId, SpecialtyId = d.SpecialtyId, LicenseNumber = d.LicenseNumber,
                Education = d.Education, Biography = d.Biography, ConsultationFee = d.ConsultationFee, IsAvailableForAppointment = d.IsAvailableForAppointment
            });
        }

        [HttpPost, Authorize(Roles = AppRoles.Admin)]
        public async Task<IActionResult> Edit(DoctorInput input)
        {
            await FillListsAsync();
            await CheckListsAsync(input);
            if (!ModelState.IsValid)
                return View("Form", input);
            if (await doctors.GetDoctorByIdAsync(input.Id) == null)
                return NotFound();
            if (!await doctors.UpdateDoctorAsync(ToEntity(input)))
                return DuplicateLicense(input);

            Report(true, "Doktor bilgileri güncellendi.", null);
            return RedirectToAction(nameof(Details), new { id = input.Id });
        }

        [HttpPost, Authorize(Roles = AppRoles.Admin)]
        public async Task<IActionResult> SaveSchedule(ScheduleInput input)
        {
            if (input.EndTime <= input.StartTime)
                ModelState.AddModelError("", "Bitiş saati başlangıçtan sonra olmalıdır.");
            if (ModelState.IsValid)
                Report(await doctors.AddDoctorScheduleAsync(new DoctorSchedule
                {
                    DoctorId = input.DoctorId, DayOfWeek = input.DayOfWeek, StartTime = input.StartTime,
                    EndTime = input.EndTime, MaxAppointments = input.MaxAppointments
                }), "Çalışma saati kaydedildi.", "Doktor bulunamadı.");
            else
                Report(false, null, FirstError());
            return RedirectToAction(nameof(Details), new { id = input.DoctorId });
        }

        [HttpPost, Authorize(Roles = AppRoles.Admin)]
        public async Task<IActionResult> DeleteSchedule(Guid id, Guid doctorId)
        {
            Report(await doctors.DeleteDoctorScheduleAsync(id), "Çalışma günü kaldırıldı.", "Kayıt bulunamadı.");
            return RedirectToAction(nameof(Details), new { id = doctorId });
        }

        [HttpPost, Authorize(Roles = AppRoles.Admin + "," + AppRoles.Doctor)]
        public async Task<IActionResult> RequestLeave(LeaveInput input)
        {
            var doctor = await doctors.GetDoctorByIdAsync(input.DoctorId);
            if (doctor == null)
                return NotFound();
            if (doctor.UserId != UserId && !User.IsInRole(AppRoles.Admin))
                return Forbid();
            if (input.EndDate < input.StartDate || input.StartDate < DateTime.Today)
                ModelState.AddModelError("", "İzin bugünden önce başlayamaz ve bitişi başlangıcından önce olamaz.");

            if (ModelState.IsValid)
                Report(await doctors.RequestLeaveAsync(new DoctorLeave
                {
                    DoctorId = input.DoctorId, StartDate = input.StartDate.Date, EndDate = input.EndDate.Date, Reason = input.Reason
                }), "İzin isteği gönderildi.", "İzin isteği kaydedilemedi.");
            else
                Report(false, null, FirstError());
            return RedirectToAction(nameof(Details), new { id = input.DoctorId });
        }

        [HttpPost, Authorize(Roles = AppRoles.Admin)]
        public async Task<IActionResult> DecideLeave(Guid id, Guid doctorId, bool approve)
        {
            var done = approve ? await doctors.ApproveLeaveAsync(id, UserId) : await doctors.RejectLeaveAsync(id, UserId);
            Report(done, approve ? "İzin onaylandı. Bu tarihlerdeki mevcut randevuları kontrol edin." : "İzin reddedildi.", "Bu istek zaten sonuçlanmış.");
            return RedirectToAction(nameof(Details), new { id = doctorId });
        }

        private async Task FillListsAsync()
        {
            ViewBag.Departments = (await departments.FindAsync(d => d.IsActive)).OrderBy(d => d.Name).Select(d => new SelectListItem(d.Name, d.Id.ToString())).ToList();
            ViewBag.Specialties = (await specialties.GetAllAsync()).OrderBy(s => s.Name).Select(s => new SelectListItem(s.Name, s.Id.ToString())).ToList();
            ViewBag.Users = (await users.GetAllUsersAsync())
                .Where(u => u.IsActive && u.Doctor == null && u.UserRoles.Any(r => r.Role.Name == AppRoles.Doctor))
                .Select(u => new SelectListItem(Tr.Name(u), u.Id.ToString())).ToList();
        }

        private async Task CheckListsAsync(DoctorInput input)
        {
            if (!await departments.ExistsAsync(d => d.Id == input.DepartmentId))
                ModelState.AddModelError(nameof(input.DepartmentId), "Bir departman seçin.");
            if (!await specialties.ExistsAsync(s => s.Id == input.SpecialtyId))
                ModelState.AddModelError(nameof(input.SpecialtyId), "Bir uzmanlık seçin.");
        }

        private IActionResult DuplicateLicense(DoctorInput input)
        {
            ModelState.AddModelError(nameof(input.LicenseNumber), "Bu sicil numarası başka bir doktora ait.");
            return View("Form", input);
        }

        private static Doctor ToEntity(DoctorInput d)
        {
            var doctor = new Doctor
            {
                UserId = d.UserId, DepartmentId = d.DepartmentId, SpecialtyId = d.SpecialtyId, LicenseNumber = d.LicenseNumber.Trim(),
                Education = d.Education, Biography = d.Biography, ConsultationFee = d.ConsultationFee, IsAvailableForAppointment = d.IsAvailableForAppointment
            };
            if (d.Id != Guid.Empty)
                doctor.Id = d.Id;
            return doctor;
        }
    }
}
