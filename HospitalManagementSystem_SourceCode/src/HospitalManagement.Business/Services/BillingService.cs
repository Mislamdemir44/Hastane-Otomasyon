using HospitalManagement.Business.Interfaces;
using HospitalManagement.DataAccess.Interfaces;
using HospitalManagement.Domain.Entities;

namespace HospitalManagement.Business.Services
{
    public class BillingService : IBillingService
    {
        private readonly IGenericRepository<Invoice> _invoices;
        private readonly IGenericRepository<InvoiceItem> _items;
        private readonly IGenericRepository<Payment> _payments;
        private readonly IGenericRepository<Patient> _patients;
        private readonly IUnitOfWork _unitOfWork;

        public BillingService(
            IGenericRepository<Invoice> invoices,
            IGenericRepository<InvoiceItem> items,
            IGenericRepository<Payment> payments,
            IGenericRepository<Patient> patients,
            IUnitOfWork unitOfWork)
        {
            _invoices = invoices;
            _items = items;
            _payments = payments;
            _patients = patients;
            _unitOfWork = unitOfWork;
        }

        public Task<IEnumerable<Invoice>> GetAllInvoicesAsync() => _invoices.GetAllAsync();

        public Task<Invoice> GetInvoiceByIdAsync(Guid id) => _invoices.GetByIdAsync(id);

        public Task<Invoice> GetInvoiceByNumberAsync(string invoiceNumber) =>
            _invoices.GetSingleAsync(i => i.InvoiceNumber == invoiceNumber);

        public Task<IEnumerable<Invoice>> GetInvoicesByPatientAsync(Guid patientId) =>
            _invoices.FindAsync(i => i.PatientId == patientId);

        public Task<IEnumerable<Invoice>> GetInvoicesByStatusAsync(string status) =>
            _invoices.FindAsync(i => i.Status == status);

        public Task<IEnumerable<Invoice>> GetInvoicesByDateRangeAsync(DateTime startDate, DateTime endDate) =>
            _invoices.FindAsync(i => i.InvoiceDate.Date >= startDate.Date && i.InvoiceDate.Date <= endDate.Date);

        public async Task<bool> CreateInvoiceAsync(Invoice invoice)
        {
            if (invoice.DueDate.Date < invoice.InvoiceDate.Date || !await _patients.ExistsAsync(p => p.Id == invoice.PatientId))
            {
                return false;
            }

            invoice.InvoiceNumber = $"INV-{DateTime.Now:yyyyMMdd}-{Guid.NewGuid().ToString("N")[..8].ToUpperInvariant()}";
            invoice.Status = "Pending";
            invoice.TotalAmount = 0;
            invoice.PaidAmount = 0;
            await _invoices.AddAsync(invoice);
            await _unitOfWork.SaveChangesAsync();
            return true;
        }

        public async Task<bool> UpdateInvoiceAsync(Invoice invoice)
        {
            var existing = await GetOpenAsync(invoice.Id);
            if (existing == null || invoice.DueDate.Date < existing.InvoiceDate.Date)
            {
                return false;
            }

            existing.DueDate = invoice.DueDate;
            existing.Notes = invoice.Notes;
            existing.UpdatedAt = DateTime.UtcNow;
            await _unitOfWork.SaveChangesAsync();
            return true;
        }

        /// <summary>Invoices are never erased. An invoice without payments is cancelled.</summary>
        public async Task<bool> DeleteInvoiceAsync(Guid id)
        {
            var existing = await GetOpenAsync(id);
            if (existing == null || existing.PaidAmount > 0)
            {
                return false;
            }

            existing.Status = "Cancelled";
            existing.UpdatedAt = DateTime.UtcNow;
            await _unitOfWork.SaveChangesAsync();
            return true;
        }

        public async Task<bool> AddInvoiceItemAsync(InvoiceItem item)
        {
            var invoice = await GetOpenAsync(item.InvoiceId);
            if (invoice == null || !IsValid(item))
            {
                return false;
            }

            item.TotalPrice = CalculateTotal(item);
            invoice.TotalAmount += item.TotalPrice;
            UpdateStatus(invoice);
            await _items.AddAsync(item);
            await _unitOfWork.SaveChangesAsync();
            return true;
        }

        public async Task<bool> UpdateInvoiceItemAsync(InvoiceItem item)
        {
            var existing = await _items.GetByIdAsync(item.Id);
            var invoice = existing == null ? null : await GetOpenAsync(existing.InvoiceId);
            if (invoice == null || !IsValid(item) ||
                invoice.TotalAmount - existing.TotalPrice + CalculateTotal(item) < invoice.PaidAmount)
            {
                return false;
            }

            invoice.TotalAmount -= existing.TotalPrice;
            existing.Description = item.Description;
            existing.Quantity = item.Quantity;
            existing.UnitPrice = item.UnitPrice;
            existing.Discount = item.Discount;
            existing.TaxRate = item.TaxRate;
            existing.ServiceType = item.ServiceType;
            existing.TotalPrice = CalculateTotal(existing);
            existing.UpdatedAt = DateTime.UtcNow;
            invoice.TotalAmount += existing.TotalPrice;
            UpdateStatus(invoice);
            await _unitOfWork.SaveChangesAsync();
            return true;
        }

        public async Task<bool> DeleteInvoiceItemAsync(Guid itemId)
        {
            var existing = await _items.GetByIdAsync(itemId);
            var invoice = existing == null ? null : await GetOpenAsync(existing.InvoiceId);
            if (invoice == null || invoice.TotalAmount - existing.TotalPrice < invoice.PaidAmount)
            {
                return false;
            }

            invoice.TotalAmount -= existing.TotalPrice;
            UpdateStatus(invoice);
            _items.Delete(existing);
            await _unitOfWork.SaveChangesAsync();
            return true;
        }

        /// <summary>Records a payment. A payment larger than the remaining amount is refused.</summary>
        public async Task<bool> ProcessPaymentAsync(Payment payment)
        {
            var invoice = await GetOpenAsync(payment.InvoiceId);
            payment.Amount = decimal.Round(payment.Amount, 2);
            if (invoice == null || payment.Amount <= 0 || payment.Amount > invoice.TotalAmount - invoice.PaidAmount)
            {
                return false;
            }

            payment.Status = "Completed";
            invoice.PaidAmount += payment.Amount;
            invoice.PaymentMethod = payment.PaymentMethod;
            UpdateStatus(invoice);
            await _payments.AddAsync(payment);
            await _unitOfWork.SaveChangesAsync();
            return true;
        }

        public Task<IEnumerable<Payment>> GetPaymentsByInvoiceAsync(Guid invoiceId) =>
            _payments.FindAsync(p => p.InvoiceId == invoiceId);

        public async Task<decimal> GetTotalRevenueAsync(DateTime startDate, DateTime endDate) =>
            (await _payments.FindAsync(p => p.Status == "Completed" &&
                p.PaymentDate.Date >= startDate.Date && p.PaymentDate.Date <= endDate.Date)).Sum(p => p.Amount);

        public async Task<decimal> GetOutstandingBalanceAsync(Guid patientId) =>
            (await _invoices.FindAsync(i => i.PatientId == patientId && i.Status != "Cancelled")).Sum(i => i.TotalAmount - i.PaidAmount);

        private Task<Invoice> GetOpenAsync(Guid id) =>
            _invoices.GetSingleAsync(i => i.Id == id && i.Status != "Cancelled");

        private static bool IsValid(InvoiceItem item) =>
            item.Quantity > 0 && item.UnitPrice >= 0 && item.Discount is >= 0 and <= 100 && item.TaxRate is >= 0 and <= 100;

        // Discount and tax are percentages; tax applies after the discount
        private static decimal CalculateTotal(InvoiceItem item) =>
            decimal.Round(item.Quantity * item.UnitPrice * (1 - item.Discount / 100) * (1 + item.TaxRate / 100), 2, MidpointRounding.AwayFromZero);

        private static void UpdateStatus(Invoice invoice)
        {
            invoice.Status = invoice.PaidAmount == 0 ? "Pending"
                : invoice.PaidAmount < invoice.TotalAmount ? "Partially Paid" : "Paid";
            invoice.UpdatedAt = DateTime.UtcNow;
        }
    }
}
