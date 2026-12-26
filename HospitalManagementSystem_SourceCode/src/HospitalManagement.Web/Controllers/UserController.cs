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
    public class UserController(IUserService users) : AppController
    {
        public async Task<IActionResult> Index() => View((await users.GetAllUsersAsync()).OrderBy(u => u.FirstName).ToList());

        public IActionResult Create() => View(new UserInput());

        [HttpPost]
        public async Task<IActionResult> Create(UserInput input)
        {
            if (!AppRoles.All.Contains(input.Role))
                ModelState.AddModelError(nameof(input.Role), "Bir görev seçin.");
            if (!ModelState.IsValid)
                return View(input);

            var user = new User { UserName = input.UserName, Email = input.Email, FirstName = input.FirstName, LastName = input.LastName };
            if (!await users.CreateUserAsync(user, input.Password, new List<string> { input.Role }))
            {
                ModelState.AddModelError("", "Bu kullanıcı adı veya e-posta zaten kayıtlı.");
                return View(input);
            }

            Report(true, "Kullanıcı eklendi.", null);
            return input.Role == AppRoles.Doctor
                ? RedirectToAction("Create", "Doctor", new { userId = user.Id })
                : RedirectToAction(nameof(Index));
        }

        [HttpPost]
        public async Task<IActionResult> SetActive(Guid id, bool active)
        {
            var user = await users.GetUserByIdAsync(id);
            if (user == null)
                return NotFound();

            var allowed = id != UserId;
            if (allowed)
            {
                user.IsActive = active;
                await users.UpdateUserAsync(user);
            }
            Report(allowed, active ? "Hesap açıldı." : "Hesap kapatıldı.", "Kendi hesabınızı kapatamazsınız.");
            return RedirectToAction(nameof(Index));
        }

        [HttpPost]
        public async Task<IActionResult> ResetPassword(Guid id, string password)
        {
            var valid = password is { Length: >= 10 and <= 100 };
            Report(valid && await users.ResetPasswordAsync(id, password), "Yeni parola kaydedildi.", "Parola en az 10 karakter olmalıdır.");
            return RedirectToAction(nameof(Index));
        }
    }
}
