using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;
using Microsoft.AspNetCore.Mvc.ViewFeatures;
using Microsoft.EntityFrameworkCore;

namespace HospitalManagement.Web.Infrastructure
{
    /// <summary>Someone else changed the same record at the same moment: explain it instead of showing an error page.</summary>
    public class ConcurrencyFilter(ITempDataDictionaryFactory tempData) : IExceptionFilter
    {
        public void OnException(ExceptionContext context)
        {
            if (context.Exception is not DbUpdateConcurrencyException)
            {
                return;
            }

            tempData.GetTempData(context.HttpContext)["Error"] = "Bu kayıt aynı anda başka biri tarafından değiştirildi. Güncel haline bakıp yeniden deneyin.";
            context.Result = new RedirectToActionResult("Index", context.RouteData.Values["controller"]?.ToString(), null);
            context.ExceptionHandled = true;
        }
    }
}
