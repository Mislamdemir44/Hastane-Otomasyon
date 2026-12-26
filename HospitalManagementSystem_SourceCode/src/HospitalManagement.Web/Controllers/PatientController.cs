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
    public class PatientController(IPatientService patients) : AppController
    {
        public async Task<IActionResult> Index(string q)
        {
            ViewBag.Query = q;
            var list = string.IsNullOrWhiteSpace(q) ? await patients.GetAllPatientsAsync() : await patients.SearchPatientsAsync(q.Trim());
            return View(list.Where(p => p.IsActive).OrderBy(p => p.LastName).ThenBy(p => p.FirstName).ToList());
        }

        public async Task<IActionResult> Details(Guid id)
        {
            var patient = await patients.GetPatientByIdAsync(id);
            return patient == null ? NotFound() : View(patient);
        }

        [Authorize(Roles = AppRoles.FrontDesk)]
        public IActionResult Create() => View("Form", new PatientInput());

        [HttpPost, Authorize(Roles = AppRoles.FrontDesk)]
        public async Task<IActionResult> Create(PatientInput input)
        {
            var patient = Validate(input) ? ToEntity(input) : null;
            if (patient == null)
                return View("Form", input);

            if (!await patients.CreatePatientAsync(patient))
                return DuplicateIdentity(input);

            Report(true, "Hasta kaydedildi.", null);
            return RedirectToAction(nameof(Details), new { id = patient.Id });
        }

        [Authorize(Roles = AppRoles.FrontDesk)]
        public async Task<IActionResult> Edit(Guid id)
        {
            var p = await patients.GetPatientByIdAsync(id);
            if (p == null)
                return NotFound();

            return View("Form", new PatientInput
            {
                Id = p.Id, IdentityNumber = p.IdentityNumber, FirstName = p.FirstName, LastName = p.LastName, DateOfBirth = p.DateOfBirth,
                Gender = p.Gender, BloodType = p.BloodType, PhoneNumber = p.PhoneNumber, Email = p.Email, Address = p.Address, City = p.City,
                EmergencyContactName = p.EmergencyContactName, EmergencyContactPhone = p.EmergencyContactPhone,
                InsuranceProvider = p.InsuranceProvider, InsuranceNumber = p.InsuranceNumber
            });
        }

        [HttpPost, Authorize(Roles = AppRoles.FrontDesk)]
        public async Task<IActionResult> Edit(PatientInput input)
        {
            if (!Validate(input))
                return View("Form", input);

            if (await patients.GetPatientByIdAsync(input.Id) == null)
                return NotFound();
            if (!await patients.UpdatePatientAsync(ToEntity(input)))
                return DuplicateIdentity(input);

            Report(true, "Hasta bilgileri güncellendi.", null);
            return RedirectToAction(nameof(Details), new { id = input.Id });
        }

        [HttpPost, Authorize(Roles = AppRoles.Admin)]
        public async Task<IActionResult> Deactivate(Guid id)
        {
            Report(await patients.DeletePatientAsync(id), "Hasta pasife alındı. Geçmiş kayıtları duruyor.", "Hasta bulunamadı.");
            return RedirectToAction(nameof(Index));
        }

        private bool Validate(PatientInput input)
        {
            if (input.DateOfBirth > DateTime.Today || input.DateOfBirth < new DateTime(1900, 1, 1))
                ModelState.AddModelError(nameof(input.DateOfBirth), "Geçerli bir doğum tarihi seçin.");
            return ModelState.IsValid;
        }

        private IActionResult DuplicateIdentity(PatientInput input)
        {
            ModelState.AddModelError(nameof(input.IdentityNumber), "Bu kimlik numarasıyla kayıtlı bir hasta var.");
            return View("Form", input);
        }

        private static Patient ToEntity(PatientInput p)
        {
            var patient = new Patient
            {
                IdentityNumber = p.IdentityNumber, FirstName = p.FirstName, LastName = p.LastName, DateOfBirth = p.DateOfBirth.Value,
                Gender = p.Gender, BloodType = p.BloodType, PhoneNumber = p.PhoneNumber, Email = p.Email, Address = p.Address, City = p.City,
                Country = "Türkiye", EmergencyContactName = p.EmergencyContactName, EmergencyContactPhone = p.EmergencyContactPhone,
                InsuranceProvider = p.InsuranceProvider, InsuranceNumber = p.InsuranceNumber
            };
            if (p.Id != Guid.Empty)
                patient.Id = p.Id;
            return patient;
        }
    }
}
