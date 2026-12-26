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
    public class PrescriptionController(IPrescriptionService prescriptions, IMedicalRecordService records, IGenericRepository<Medication> medications) : AppController
    {
        public async Task<IActionResult> Index() =>
            View((await prescriptions.GetAllPrescriptionsAsync()).OrderByDescending(p => p.PrescriptionDate).ToList());

        public async Task<IActionResult> Details(Guid id)
        {
            var prescription = await prescriptions.GetPrescriptionByIdAsync(id);
            ViewBag.Medications = (await medications.FindAsync(m => m.IsActive)).OrderBy(m => m.Name)
                .Select(m => new SelectListItem($"{m.Name} {m.Strength} (stok {m.StockQuantity})", m.Id.ToString())).ToList();
            return prescription == null ? NotFound() : View(prescription);
        }

        [HttpPost, Authorize(Roles = AppRoles.Doctor)]
        public async Task<IActionResult> Create(Guid medicalRecordId, string notes)
        {
            var record = await records.GetMedicalRecordByIdAsync(medicalRecordId);
            if (record == null)
                return NotFound();
            if (record.Doctor.UserId != UserId)
                return Forbid();

            var prescription = new Prescription { MedicalRecordId = medicalRecordId, PrescriptionDate = DateTime.Now, Notes = notes };
            await prescriptions.CreatePrescriptionAsync(prescription);
            Report(true, "Reçete açıldı. Şimdi ilaçları ekleyin.", null);
            return RedirectToAction(nameof(Details), new { id = prescription.Id });
        }

        [HttpPost, Authorize(Roles = AppRoles.Doctor)]
        public async Task<IActionResult> AddItem(PrescriptionItemInput input)
        {
            if (!await IsOwnAsync(input.PrescriptionId))
                return Forbid();

            if (ModelState.IsValid)
                Report(await prescriptions.AddPrescriptionItemAsync(new PrescriptionItem
                {
                    PrescriptionId = input.PrescriptionId, MedicationId = input.MedicationId, Dosage = input.Dosage, Frequency = input.Frequency,
                    Duration = input.Duration, Quantity = input.Quantity, Instructions = input.Instructions
                }), "İlaç eklendi.", "İlaç eklenemedi. Bir ilaç seçin; teslim edilmiş reçete değiştirilemez.");
            else
                Report(false, null, FirstError());
            return RedirectToAction(nameof(Details), new { id = input.PrescriptionId });
        }

        [HttpPost, Authorize(Roles = AppRoles.Doctor)]
        public async Task<IActionResult> RemoveItem(Guid id, Guid prescriptionId)
        {
            var prescription = await prescriptions.GetPrescriptionByIdAsync(prescriptionId);
            if (prescription == null || prescription.PrescriptionItems.All(i => i.Id != id))
                return NotFound();
            if (!await IsOwnAsync(prescriptionId))
                return Forbid();

            Report(await prescriptions.DeletePrescriptionItemAsync(id), "İlaç reçeteden çıkarıldı.", "Teslim edilmiş reçete değiştirilemez.");
            return RedirectToAction(nameof(Details), new { id = prescriptionId });
        }

        [HttpPost, Authorize(Roles = AppRoles.Pharmacy)]
        public async Task<IActionResult> Fill(Guid id)
        {
            Report(await prescriptions.MarkPrescriptionAsFilledAsync(id), "İlaçlar teslim edildi ve stoktan düşüldü.",
                "Teslim edilemedi: reçete boş, daha önce teslim edilmiş veya stok yetersiz.");
            return RedirectToAction(nameof(Details), new { id });
        }

        private async Task<bool> IsOwnAsync(Guid id) =>
            (await prescriptions.GetPrescriptionByIdAsync(id))?.Doctor.UserId == UserId;
    }
}
