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
    [Authorize(Roles = AppRoles.Medical)]
    public class MedicalRecordController(IMedicalRecordService records, IAppointmentService appointments, IGenericRepository<LabTest> labTests) : AppController
    {
        public async Task<IActionResult> Index() =>
            View((await records.GetAllMedicalRecordsAsync()).OrderByDescending(r => r.VisitDate).ToList());

        public async Task<IActionResult> Details(Guid id)
        {
            var record = await records.GetMedicalRecordByIdAsync(id);
            ViewBag.LabTests = (await labTests.FindAsync(t => t.IsActive)).OrderBy(t => t.Name).ToList();
            return record == null ? NotFound() : View(record);
        }

        [Authorize(Roles = AppRoles.Doctor)]
        public async Task<IActionResult> Create(Guid appointmentId)
        {
            var appointment = await appointments.GetAppointmentByIdAsync(appointmentId);
            if (appointment is not { Status: "Scheduled" })
                return NotFound();
            if (appointment.Doctor.UserId != UserId)
                return Forbid();

            ViewBag.Patient = appointment.Patient;
            return View("Form", new RecordInput { AppointmentId = appointmentId });
        }

        [HttpPost, Authorize(Roles = AppRoles.Doctor)]
        public async Task<IActionResult> Create(RecordInput input)
        {
            var appointment = await appointments.GetAppointmentByIdAsync(input.AppointmentId);
            if (appointment == null)
                return NotFound();
            if (appointment.Doctor.UserId != UserId)
                return Forbid();

            if (Validate(input))
            {
                var record = ToEntity(input);
                record.AppointmentId = appointment.Id;
                record.VisitDate = DateTime.Now;
                if (await records.CreateMedicalRecordAsync(record))
                {
                    Report(true, "Muayene kaydedildi.", null);
                    return RedirectToAction(nameof(Details), new { id = record.Id });
                }
                ModelState.AddModelError("", "Bu randevunun muayenesi zaten kaydedilmiş veya randevu iptal edilmiş.");
            }

            ViewBag.Patient = appointment.Patient;
            return View("Form", input);
        }

        [Authorize(Roles = AppRoles.Doctor)]
        public async Task<IActionResult> Edit(Guid id)
        {
            var r = await records.GetMedicalRecordByIdAsync(id);
            if (r == null)
                return NotFound();
            if (r.Doctor.UserId != UserId)
                return Forbid();

            ViewBag.Patient = r.Patient;
            return View("Form", new RecordInput
            {
                Id = r.Id, AppointmentId = r.AppointmentId, ChiefComplaint = r.ChiefComplaint, Diagnosis = r.Diagnosis,
                Treatment = r.Treatment, Notes = r.Notes, FollowUpDate = r.FollowUpDate
            });
        }

        [HttpPost, Authorize(Roles = AppRoles.Doctor)]
        public async Task<IActionResult> Edit(RecordInput input)
        {
            var existing = await records.GetMedicalRecordByIdAsync(input.Id);
            if (existing == null)
                return NotFound();
            if (existing.Doctor.UserId != UserId)
                return Forbid();

            ViewBag.Patient = existing.Patient;
            if (!ModelState.IsValid)
                return View("Form", input);

            await records.UpdateMedicalRecordAsync(ToEntity(input));
            Report(true, "Muayene kaydı güncellendi.", null);
            return RedirectToAction(nameof(Details), new { id = input.Id });
        }

        private bool Validate(RecordInput input)
        {
            if (input.FollowUpDate < DateTime.Today)
                ModelState.AddModelError(nameof(input.FollowUpDate), "Kontrol tarihi geçmişte olamaz.");
            return ModelState.IsValid;
        }

        private static MedicalRecord ToEntity(RecordInput r)
        {
            var record = new MedicalRecord
            {
                ChiefComplaint = r.ChiefComplaint, Diagnosis = r.Diagnosis, Treatment = r.Treatment, Notes = r.Notes, FollowUpDate = r.FollowUpDate
            };
            if (r.Id != Guid.Empty)
                record.Id = r.Id;
            return record;
        }
    }
}
