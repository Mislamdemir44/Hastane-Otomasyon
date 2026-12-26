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
    public class HomeController(IAppointmentService appointments, IDoctorService doctors, IPatientService patients) : AppController
    {
        public async Task<IActionResult> Index()
        {
            var today = (await appointments.GetAppointmentsByDateAsync(DateTime.Today)).ToList();
            var doctor = await doctors.GetDoctorByUserIdAsync(UserId);
            if (doctor != null)
                today = today.Where(a => a.DoctorId == doctor.Id).ToList();

            ViewBag.Patients = (await patients.GetAllPatientsAsync()).Count(p => p.IsActive);
            ViewBag.Doctors = (await doctors.GetAllDoctorsAsync()).Count(d => d.IsAvailableForAppointment);
            return View(today.OrderBy(a => a.StartTime).ToList());
        }

        [AllowAnonymous]
        public IActionResult Error() => View();
    }
}
