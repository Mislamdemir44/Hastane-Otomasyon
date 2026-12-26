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
    [Authorize(Roles = AppRoles.Admin)]
    public class DefinitionController(IGenericRepository<Department> departments, IGenericRepository<Specialty> specialties, IUnitOfWork unitOfWork) : AppController
    {
        public async Task<IActionResult> Index()
        {
            ViewBag.Specialties = (await specialties.GetAllAsync()).OrderBy(s => s.Name).ToList();
            return View((await departments.GetAllAsync()).OrderBy(d => d.Name).ToList());
        }

        [HttpPost]
        public async Task<IActionResult> AddDepartment(string name)
        {
            name = name?.Trim();
            var valid = name is { Length: > 0 and <= 100 } && !await departments.ExistsAsync(d => d.Name == name);
            if (valid)
            {
                await departments.AddAsync(new Department { Name = name });
                await unitOfWork.SaveChangesAsync();
            }
            Report(valid, "Departman eklendi.", "Ad boş, çok uzun veya zaten kayıtlı.");
            return RedirectToAction(nameof(Index));
        }

        [HttpPost]
        public async Task<IActionResult> AddSpecialty(string name)
        {
            name = name?.Trim();
            var valid = name is { Length: > 0 and <= 100 } && !await specialties.ExistsAsync(s => s.Name == name);
            if (valid)
            {
                await specialties.AddAsync(new Specialty { Name = name });
                await unitOfWork.SaveChangesAsync();
            }
            Report(valid, "Uzmanlık eklendi.", "Ad boş, çok uzun veya zaten kayıtlı.");
            return RedirectToAction(nameof(Index));
        }
    }
}
