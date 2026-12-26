using HospitalManagement.Business.Interfaces;
using HospitalManagement.DataAccess.Interfaces;
using HospitalManagement.Domain.Entities;
using HospitalManagement.Web.Infrastructure;
using HospitalManagement.Web.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.AspNetCore.Authentication;
using Microsoft.Extensions.Caching.Memory;

namespace HospitalManagement.Web.Controllers
{
    public class AccountController(IUserService users, IMemoryCache cache) : AppController
    {
        private const int MaxAttempts = 5;

        [AllowAnonymous]
        public IActionResult Login(string returnUrl) => View(new LoginInput());

        [HttpPost, AllowAnonymous]
        public async Task<IActionResult> Login(LoginInput input, string returnUrl)
        {
            if (!ModelState.IsValid)
                return View(input);

            var userName = input.UserName.Trim().ToLowerInvariant();
            var key = "login:" + userName;
            if (cache.Get<int>(key) >= MaxAttempts)
            {
                ModelState.AddModelError("", "Çok fazla hatalı deneme yapıldı. 10 dakika sonra yeniden deneyin.");
                return View(input);
            }

            if (!await users.ValidateUserCredentialsAsync(userName, input.Password))
            {
                cache.Set(key, cache.Get<int>(key) + 1, TimeSpan.FromMinutes(10));
                ModelState.AddModelError("", "Kullanıcı adı veya parola hatalı.");
                return View(input);
            }

            cache.Remove(key);
            var user = await users.GetUserByUsernameAsync(userName);
            await SessionValidator.SignInAsync(HttpContext, user, await users.GetUserRolesAsync(user.Id));
            return Url.IsLocalUrl(returnUrl) ? LocalRedirect(returnUrl) : RedirectToAction("Index", "Home");
        }

        [HttpPost]
        public async Task<IActionResult> Logout()
        {
            await HttpContext.SignOutAsync();
            return RedirectToAction(nameof(Login));
        }

        public IActionResult Password() => View(new PasswordInput());

        [HttpPost]
        public async Task<IActionResult> Password(PasswordInput input)
        {
            if (!ModelState.IsValid)
                return View(input);

            if (!await users.ChangePasswordAsync(UserId, input.Current, input.New))
            {
                ModelState.AddModelError(nameof(input.Current), "Şu anki parola hatalı.");
                return View(input);
            }

            await SessionValidator.SignInAsync(HttpContext, await users.GetUserByIdAsync(UserId), await users.GetUserRolesAsync(UserId));
            Report(true, "Parolanız değişti.", null);
            return RedirectToAction("Index", "Home");
        }

        public IActionResult Denied()
        {
            Response.StatusCode = StatusCodes.Status403Forbidden;
            return View();
        }
    }
}
