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
    [Authorize(Roles = AppRoles.Billing)]
    public class BillingController(IBillingService billing, IPatientService patients) : AppController
    {
        public async Task<IActionResult> Index(string status)
        {
            ViewBag.Status = status;
            var list = string.IsNullOrEmpty(status) ? await billing.GetAllInvoicesAsync() : await billing.GetInvoicesByStatusAsync(status);
            return View(list.OrderByDescending(i => i.InvoiceDate).ToList());
        }

        public async Task<IActionResult> Details(Guid id)
        {
            var invoice = await billing.GetInvoiceByIdAsync(id);
            return invoice == null ? NotFound() : View(invoice);
        }

        [HttpPost]
        public async Task<IActionResult> Create(Guid patientId)
        {
            if (await patients.GetPatientByIdAsync(patientId) == null)
                return NotFound();

            var invoice = new Invoice { PatientId = patientId, InvoiceDate = DateTime.Today, DueDate = DateTime.Today.AddDays(30), CreatedById = UserId };
            await billing.CreateInvoiceAsync(invoice);
            Report(true, "Fatura açıldı. Şimdi kalemleri ekleyin.", null);
            return RedirectToAction(nameof(Details), new { id = invoice.Id });
        }

        [HttpPost]
        public async Task<IActionResult> AddItem(InvoiceItemInput input)
        {
            if (ModelState.IsValid)
                Report(await billing.AddInvoiceItemAsync(new InvoiceItem
                {
                    InvoiceId = input.InvoiceId, Description = input.Description, ServiceType = input.ServiceType, Quantity = input.Quantity,
                    UnitPrice = input.UnitPrice, Discount = input.Discount, TaxRate = input.TaxRate
                }), "Kalem eklendi.", "Kalem eklenemedi. İptal edilmiş fatura değiştirilemez.");
            else
                Report(false, null, FirstError());
            return RedirectToAction(nameof(Details), new { id = input.InvoiceId });
        }

        [HttpPost]
        public async Task<IActionResult> RemoveItem(Guid id, Guid invoiceId)
        {
            Report(await billing.DeleteInvoiceItemAsync(id), "Kalem çıkarıldı.", "Kalem çıkarılamaz: toplam, alınmış ödemenin altına düşer.");
            return RedirectToAction(nameof(Details), new { id = invoiceId });
        }

        [HttpPost]
        public async Task<IActionResult> Pay(PaymentInput input)
        {
            if (ModelState.IsValid)
                Report(await billing.ProcessPaymentAsync(new Payment
                {
                    InvoiceId = input.InvoiceId, Amount = input.Amount, PaymentDate = DateTime.Now, PaymentMethod = input.PaymentMethod,
                    TransactionId = input.TransactionId, ReceivedById = UserId
                }), "Ödeme kaydedildi.", "Ödeme kaydedilemedi. Tutar kalan borçtan fazla olamaz.");
            else
                Report(false, null, FirstError());
            return RedirectToAction(nameof(Details), new { id = input.InvoiceId });
        }

        [HttpPost]
        public async Task<IActionResult> Cancel(Guid id)
        {
            Report(await billing.DeleteInvoiceAsync(id), "Fatura iptal edildi.", "Ödeme alınmış fatura iptal edilemez.");
            return RedirectToAction(nameof(Details), new { id });
        }

        public async Task<IActionResult> RevenueReport(DateTime? from, DateTime? to)
        {
            var start = from ?? new DateTime(DateTime.Today.Year, DateTime.Today.Month, 1);
            var end = to ?? DateTime.Today;
            ViewBag.From = start;
            ViewBag.To = end;
            ViewBag.Revenue = await billing.GetTotalRevenueAsync(start, end);
            return View((await billing.GetInvoicesByDateRangeAsync(start, end)).Where(i => i.Status != "Cancelled").ToList());
        }
    }
}
