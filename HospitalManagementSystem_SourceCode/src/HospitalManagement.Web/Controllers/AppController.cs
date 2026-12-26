using System.Security.Claims;
using Microsoft.AspNetCore.Mvc;

namespace HospitalManagement.Web.Controllers
{
    public abstract class AppController : Controller
    {
        protected Guid UserId => Guid.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier));

        /// <summary>Shows the result of an action on the next page.</summary>
        protected void Report(bool succeeded, string done, string failed) =>
            TempData[succeeded ? "Message" : "Error"] = succeeded ? done : failed;

        protected string FirstError() =>
            ModelState.Values.SelectMany(v => v.Errors).Select(e => e.ErrorMessage).FirstOrDefault(m => m != "") ?? "Bilgileri kontrol edin.";
    }
}
