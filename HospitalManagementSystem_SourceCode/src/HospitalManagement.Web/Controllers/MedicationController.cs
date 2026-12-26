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
    public class MedicationController(IGenericRepository<Medication> medications, IUnitOfWork unitOfWork) : AppController
    {
        public async Task<IActionResult> Index() => View((await medications.GetAllAsync()).OrderBy(m => m.Name).ToList());

        [Authorize(Roles = AppRoles.Pharmacy)]
        public IActionResult Create() => View("Form", new MedicationInput());

        [HttpPost, Authorize(Roles = AppRoles.Pharmacy)]
        public async Task<IActionResult> Create(MedicationInput input)
        {
            if (!ModelState.IsValid)
                return View("Form", input);

            await medications.AddAsync(Fill(new Medication(), input));
            await unitOfWork.SaveChangesAsync();
            Report(true, "İlaç eklendi.", null);
            return RedirectToAction(nameof(Index));
        }

        [Authorize(Roles = AppRoles.Pharmacy)]
        public async Task<IActionResult> Edit(Guid id)
        {
            var m = await medications.GetByIdAsync(id);
            return m == null ? NotFound() : View("Form", new MedicationInput
            {
                Id = m.Id, Name = m.Name, GenericName = m.GenericName, DosageForm = m.DosageForm, Strength = m.Strength,
                Manufacturer = m.Manufacturer, StockQuantity = m.StockQuantity, UnitPrice = m.UnitPrice, IsActive = m.IsActive
            });
        }

        [HttpPost, Authorize(Roles = AppRoles.Pharmacy)]
        public async Task<IActionResult> Edit(MedicationInput input)
        {
            if (!ModelState.IsValid)
                return View("Form", input);

            var medication = await medications.GetByIdAsync(input.Id);
            if (medication == null)
                return NotFound();

            Fill(medication, input).UpdatedAt = DateTime.UtcNow;
            await unitOfWork.SaveChangesAsync();
            Report(true, "İlaç güncellendi.", null);
            return RedirectToAction(nameof(Index));
        }

        private static Medication Fill(Medication m, MedicationInput input)
        {
            m.Name = input.Name;
            m.GenericName = input.GenericName;
            m.DosageForm = input.DosageForm;
            m.Strength = input.Strength;
            m.Manufacturer = input.Manufacturer;
            m.StockQuantity = input.StockQuantity;
            m.UnitPrice = input.UnitPrice;
            m.IsActive = input.IsActive;
            return m;
        }
    }
}
