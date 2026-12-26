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
    [Authorize(Roles = AppRoles.Laboratory)]
    public class LabTestController(ILabTestService lab, IMedicalRecordService records) : AppController
    {
        public async Task<IActionResult> Index() => View((await lab.GetAllLabTestsAsync()).OrderBy(t => t.Name).ToList());

        [Authorize(Roles = AppRoles.Admin)]
        public IActionResult Create() => View("Form", new LabTestInput());

        [HttpPost, Authorize(Roles = AppRoles.Admin)]
        public Task<IActionResult> Create(LabTestInput input) => SaveAsync(input, lab.CreateLabTestAsync);

        [Authorize(Roles = AppRoles.Admin)]
        public async Task<IActionResult> Edit(Guid id)
        {
            var t = await lab.GetLabTestByIdAsync(id);
            return t == null ? NotFound() : View("Form", new LabTestInput
            {
                Id = t.Id, Name = t.Name, Department = t.Department, Description = t.Description, Price = t.Price, IsActive = t.IsActive
            });
        }

        [HttpPost, Authorize(Roles = AppRoles.Admin)]
        public Task<IActionResult> Edit(LabTestInput input) => SaveAsync(input, lab.UpdateLabTestAsync);

        public async Task<IActionResult> Requests(string status)
        {
            ViewBag.Status = status;
            var list = string.IsNullOrEmpty(status) ? await lab.GetAllLabTestRequestsAsync() : await lab.GetLabTestRequestsByStatusAsync(status);
            return View(list.OrderByDescending(r => r.RequestDate).ToList());
        }

        public async Task<IActionResult> RequestDetails(Guid id)
        {
            var request = await lab.GetLabTestRequestByIdAsync(id);
            return request == null ? NotFound() : View(request);
        }

        [HttpPost, Authorize(Roles = AppRoles.Doctor)]
        public async Task<IActionResult> CreateRequest(Guid medicalRecordId, List<Guid> testIds, string priority, string notes)
        {
            var record = await records.GetMedicalRecordByIdAsync(medicalRecordId);
            if (record == null)
                return NotFound();
            if (record.Doctor.UserId != UserId)
                return Forbid();

            var request = new LabTestRequest { MedicalRecordId = medicalRecordId, RequestDate = DateTime.Now, Priority = priority ?? "Routine", Notes = notes };
            foreach (var testId in testIds.Distinct())
                request.LabTestRequestItems.Add(new LabTestRequestItem { LabTestId = testId });

            var created = await lab.CreateLabTestRequestAsync(request);
            Report(created, "Test isteği laboratuvara gönderildi.", "En az bir test seçin.");
            return created
                ? RedirectToAction(nameof(RequestDetails), new { id = request.Id })
                : RedirectToAction("Details", "MedicalRecord", new { id = medicalRecordId });
        }

        [HttpPost, Authorize(Roles = AppRoles.LabTechnician)]
        public async Task<IActionResult> EnterResult(Guid id, Guid requestId, string resultValue, string referenceRange, string remarks)
        {
            var saved = await lab.UpdateLabTestResultAsync(id, resultValue, remarks, UserId);
            if (saved)
                await lab.UpdateLabTestRequestItemAsync(new LabTestRequestItem { Id = id, ReferenceRange = referenceRange });
            Report(saved, "Sonuç kaydedildi.", "Sonuç kaydedilemedi. Değer boş olamaz; onaylanmış sonuç değiştirilemez.");
            return RedirectToAction(nameof(RequestDetails), new { id = requestId });
        }

        [HttpPost, Authorize(Roles = AppRoles.Doctor)]
        public async Task<IActionResult> Verify(Guid id, Guid requestId)
        {
            Report(await lab.VerifyLabTestResultAsync(id, UserId), "Sonuç onaylandı.", "Bu sonuç onaylanamaz.");
            return RedirectToAction(nameof(RequestDetails), new { id = requestId });
        }

        [HttpPost, Authorize(Roles = AppRoles.Doctor)]
        public async Task<IActionResult> CancelRequest(Guid id)
        {
            var request = await lab.GetLabTestRequestByIdAsync(id);
            if (request == null)
                return NotFound();
            if (request.Doctor.UserId != UserId)
                return Forbid();

            Report(await lab.CancelLabTestRequestAsync(id), "Test isteği iptal edildi.", "İşleme alınmış istek iptal edilemez.");
            return RedirectToAction(nameof(RequestDetails), new { id });
        }

        private async Task<IActionResult> SaveAsync(LabTestInput input, Func<LabTest, Task<bool>> save)
        {
            if (!ModelState.IsValid)
                return View("Form", input);

            var test = new LabTest
            {
                Name = input.Name.Trim(), Department = input.Department, Description = input.Description, Price = input.Price, IsActive = input.IsActive
            };
            if (input.Id != Guid.Empty)
                test.Id = input.Id;
            if (!await save(test))
            {
                ModelState.AddModelError(nameof(input.Name), "Bu adla kayıtlı bir test var.");
                return View("Form", input);
            }

            Report(true, "Test kaydedildi.", null);
            return RedirectToAction(nameof(Index));
        }
    }
}
