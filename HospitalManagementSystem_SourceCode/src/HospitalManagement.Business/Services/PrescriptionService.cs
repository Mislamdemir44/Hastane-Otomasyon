using HospitalManagement.Business.Interfaces;
using HospitalManagement.DataAccess.Interfaces;
using HospitalManagement.Domain.Entities;

namespace HospitalManagement.Business.Services
{
    public class PrescriptionService : IPrescriptionService
    {
        private readonly IGenericRepository<Prescription> _prescriptions;
        private readonly IGenericRepository<PrescriptionItem> _items;
        private readonly IGenericRepository<Medication> _medications;
        private readonly IGenericRepository<MedicalRecord> _records;
        private readonly IUnitOfWork _unitOfWork;

        public PrescriptionService(
            IGenericRepository<Prescription> prescriptions,
            IGenericRepository<PrescriptionItem> items,
            IGenericRepository<Medication> medications,
            IGenericRepository<MedicalRecord> records,
            IUnitOfWork unitOfWork)
        {
            _prescriptions = prescriptions;
            _items = items;
            _medications = medications;
            _records = records;
            _unitOfWork = unitOfWork;
        }

        public Task<IEnumerable<Prescription>> GetAllPrescriptionsAsync() => _prescriptions.GetAllAsync();

        public Task<Prescription> GetPrescriptionByIdAsync(Guid id) => _prescriptions.GetByIdAsync(id);

        public Task<IEnumerable<Prescription>> GetPrescriptionsByPatientAsync(Guid patientId) =>
            _prescriptions.FindAsync(p => p.PatientId == patientId);

        public Task<IEnumerable<Prescription>> GetPrescriptionsByDoctorAsync(Guid doctorId) =>
            _prescriptions.FindAsync(p => p.DoctorId == doctorId);

        public Task<IEnumerable<Prescription>> GetPrescriptionsByMedicalRecordAsync(Guid medicalRecordId) =>
            _prescriptions.FindAsync(p => p.MedicalRecordId == medicalRecordId);

        public Task<IEnumerable<Prescription>> GetPrescriptionsByDateRangeAsync(DateTime startDate, DateTime endDate) =>
            _prescriptions.FindAsync(p => p.PrescriptionDate.Date >= startDate.Date && p.PrescriptionDate.Date <= endDate.Date);

        public Task<IEnumerable<Prescription>> GetPrescriptionsByStatusAsync(string status) =>
            _prescriptions.FindAsync(p => p.Status == status);

        public async Task<bool> CreatePrescriptionAsync(Prescription prescription)
        {
            var record = await _records.GetByIdAsync(prescription.MedicalRecordId);
            if (record == null)
            {
                return false;
            }

            prescription.PatientId = record.PatientId;
            prescription.DoctorId = record.DoctorId;
            prescription.Status = "Active";
            await _prescriptions.AddAsync(prescription);
            await _unitOfWork.SaveChangesAsync();
            return true;
        }

        public async Task<bool> UpdatePrescriptionAsync(Prescription prescription)
        {
            var existing = await GetActiveAsync(prescription.Id);
            if (existing == null)
            {
                return false;
            }

            existing.Notes = prescription.Notes;
            existing.UpdatedAt = DateTime.UtcNow;
            await _unitOfWork.SaveChangesAsync();
            return true;
        }

        public async Task<bool> DeletePrescriptionAsync(Guid id)
        {
            var existing = await GetActiveAsync(id);
            if (existing == null)
            {
                return false;
            }

            _prescriptions.Delete(existing);
            await _unitOfWork.SaveChangesAsync();
            return true;
        }

        public async Task<bool> AddPrescriptionItemAsync(PrescriptionItem item)
        {
            if (item.Quantity < 1 ||
                await GetActiveAsync(item.PrescriptionId) == null ||
                !await _medications.ExistsAsync(m => m.Id == item.MedicationId && m.IsActive))
            {
                return false;
            }

            await _items.AddAsync(item);
            await _unitOfWork.SaveChangesAsync();
            return true;
        }

        public async Task<bool> UpdatePrescriptionItemAsync(PrescriptionItem item)
        {
            var existing = await _items.GetByIdAsync(item.Id);
            if (existing == null || item.Quantity < 1 || await GetActiveAsync(existing.PrescriptionId) == null)
            {
                return false;
            }

            existing.Dosage = item.Dosage;
            existing.Frequency = item.Frequency;
            existing.Duration = item.Duration;
            existing.Quantity = item.Quantity;
            existing.Instructions = item.Instructions;
            existing.UpdatedAt = DateTime.UtcNow;
            await _unitOfWork.SaveChangesAsync();
            return true;
        }

        public async Task<bool> DeletePrescriptionItemAsync(Guid itemId)
        {
            var existing = await _items.GetByIdAsync(itemId);
            if (existing == null || await GetActiveAsync(existing.PrescriptionId) == null)
            {
                return false;
            }

            _items.Delete(existing);
            await _unitOfWork.SaveChangesAsync();
            return true;
        }

        /// <summary>Hands out the medicines and lowers the stock. Changes nothing if any medicine is short.</summary>
        public async Task<bool> MarkPrescriptionAsFilledAsync(Guid prescriptionId)
        {
            var prescription = await GetActiveAsync(prescriptionId);
            var items = (await _items.FindAsync(i => i.PrescriptionId == prescriptionId)).ToList();
            if (prescription == null || items.Count == 0)
            {
                return false;
            }

            var needed = items.GroupBy(i => i.MedicationId).ToDictionary(g => g.Key, g => g.Sum(i => i.Quantity));
            var medicationIds = needed.Keys.ToList();
            var medications = (await _medications.FindAsync(m => medicationIds.Contains(m.Id))).ToList();
            if (medications.Any(m => m.StockQuantity < needed[m.Id]))
            {
                return false;
            }

            foreach (var medication in medications)
            {
                medication.StockQuantity -= needed[medication.Id];
                medication.UpdatedAt = DateTime.UtcNow;
            }

            return await SetStatusAsync(prescription, "Filled");
        }

        public async Task<bool> MarkPrescriptionAsExpiredAsync(Guid prescriptionId)
        {
            var prescription = await GetActiveAsync(prescriptionId);
            return prescription != null && await SetStatusAsync(prescription, "Expired");
        }

        // A filled or expired prescription can no longer be changed
        private Task<Prescription> GetActiveAsync(Guid id) =>
            _prescriptions.GetSingleAsync(p => p.Id == id && p.Status == "Active");

        private async Task<bool> SetStatusAsync(Prescription prescription, string status)
        {
            prescription.Status = status;
            prescription.UpdatedAt = DateTime.UtcNow;
            await _unitOfWork.SaveChangesAsync();
            return true;
        }
    }
}
