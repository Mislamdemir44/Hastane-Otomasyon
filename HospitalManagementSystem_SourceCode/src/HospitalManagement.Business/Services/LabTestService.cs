using HospitalManagement.Business.Interfaces;
using HospitalManagement.DataAccess.Interfaces;
using HospitalManagement.Domain.Entities;

namespace HospitalManagement.Business.Services
{
    public class LabTestService : ILabTestService
    {
        private readonly IGenericRepository<LabTest> _tests;
        private readonly IGenericRepository<LabTestRequest> _requests;
        private readonly IGenericRepository<LabTestRequestItem> _items;
        private readonly IGenericRepository<MedicalRecord> _records;
        private readonly IUnitOfWork _unitOfWork;

        public LabTestService(
            IGenericRepository<LabTest> tests,
            IGenericRepository<LabTestRequest> requests,
            IGenericRepository<LabTestRequestItem> items,
            IGenericRepository<MedicalRecord> records,
            IUnitOfWork unitOfWork)
        {
            _tests = tests;
            _requests = requests;
            _items = items;
            _records = records;
            _unitOfWork = unitOfWork;
        }

        public Task<IEnumerable<LabTest>> GetAllLabTestsAsync() => _tests.GetAllAsync();

        public Task<LabTest> GetLabTestByIdAsync(Guid id) => _tests.GetByIdAsync(id);

        public Task<IEnumerable<LabTest>> GetLabTestsByDepartmentAsync(string department) =>
            _tests.FindAsync(t => t.Department == department);

        public async Task<IEnumerable<LabTest>> SearchLabTestsAsync(string searchTerm)
        {
            if (string.IsNullOrWhiteSpace(searchTerm))
            {
                return new List<LabTest>();
            }

            searchTerm = searchTerm.ToLower();
            return await _tests.FindAsync(t => t.Name.ToLower().Contains(searchTerm));
        }

        public async Task<bool> CreateLabTestAsync(LabTest labTest)
        {
            if (await _tests.ExistsAsync(t => t.Name == labTest.Name))
            {
                return false;
            }

            await _tests.AddAsync(labTest);
            await _unitOfWork.SaveChangesAsync();
            return true;
        }

        public async Task<bool> UpdateLabTestAsync(LabTest labTest)
        {
            var existing = await _tests.GetByIdAsync(labTest.Id);
            if (existing == null || await _tests.ExistsAsync(t => t.Id != labTest.Id && t.Name == labTest.Name))
            {
                return false;
            }

            existing.Name = labTest.Name;
            existing.Description = labTest.Description;
            existing.Department = labTest.Department;
            existing.Price = labTest.Price;
            existing.IsActive = labTest.IsActive;
            existing.UpdatedAt = DateTime.UtcNow;
            await _unitOfWork.SaveChangesAsync();
            return true;
        }

        public async Task<bool> DeleteLabTestAsync(Guid id)
        {
            var existing = await _tests.GetByIdAsync(id);
            if (existing == null)
            {
                return false;
            }

            // Soft delete: old results still refer to the test
            existing.IsActive = false;
            existing.UpdatedAt = DateTime.UtcNow;
            await _unitOfWork.SaveChangesAsync();
            return true;
        }

        public Task<IEnumerable<LabTestRequest>> GetAllLabTestRequestsAsync() => _requests.GetAllAsync();

        public Task<LabTestRequest> GetLabTestRequestByIdAsync(Guid id) => _requests.GetByIdAsync(id);

        public Task<IEnumerable<LabTestRequest>> GetLabTestRequestsByPatientAsync(Guid patientId) =>
            _requests.FindAsync(r => r.PatientId == patientId);

        public Task<IEnumerable<LabTestRequest>> GetLabTestRequestsByDoctorAsync(Guid doctorId) =>
            _requests.FindAsync(r => r.DoctorId == doctorId);

        public Task<IEnumerable<LabTestRequest>> GetLabTestRequestsByStatusAsync(string status) =>
            _requests.FindAsync(r => r.Status == status);

        public Task<IEnumerable<LabTestRequest>> GetLabTestRequestsByPriorityAsync(string priority) =>
            _requests.FindAsync(r => r.Priority == priority);

        public async Task<bool> CreateLabTestRequestAsync(LabTestRequest request)
        {
            var record = await _records.GetByIdAsync(request.MedicalRecordId);
            var testIds = request.LabTestRequestItems.Select(i => i.LabTestId).ToList();
            if (record == null || testIds.Count == 0 ||
                await _tests.CountAsync(t => testIds.Contains(t.Id) && t.IsActive) != testIds.Count)
            {
                return false;
            }

            request.PatientId = record.PatientId;
            request.DoctorId = record.DoctorId;
            request.Status = "Requested";
            await _requests.AddAsync(request);
            await _unitOfWork.SaveChangesAsync();
            return true;
        }

        public async Task<bool> UpdateLabTestRequestAsync(LabTestRequest request)
        {
            var existing = await _requests.GetByIdAsync(request.Id);
            if (existing == null || existing.Status is "Completed" or "Cancelled")
            {
                return false;
            }

            existing.Priority = request.Priority;
            existing.Notes = request.Notes;
            existing.UpdatedAt = DateTime.UtcNow;
            await _unitOfWork.SaveChangesAsync();
            return true;
        }

        public async Task<bool> CancelLabTestRequestAsync(Guid id)
        {
            var existing = await _requests.GetByIdAsync(id);
            if (existing == null || existing.Status != "Requested")
            {
                return false;
            }

            existing.Status = "Cancelled";
            existing.UpdatedAt = DateTime.UtcNow;
            foreach (var item in await _items.FindAsync(i => i.LabTestRequestId == id))
            {
                item.Status = "Cancelled";
            }

            await _unitOfWork.SaveChangesAsync();
            return true;
        }

        public Task<LabTestRequestItem> GetLabTestRequestItemByIdAsync(Guid itemId) => _items.GetByIdAsync(itemId);

        public async Task<bool> AddLabTestRequestItemAsync(LabTestRequestItem item)
        {
            if (!await _requests.ExistsAsync(r => r.Id == item.LabTestRequestId && r.Status == "Requested") ||
                !await _tests.ExistsAsync(t => t.Id == item.LabTestId && t.IsActive) ||
                await _items.ExistsAsync(i => i.LabTestRequestId == item.LabTestRequestId && i.LabTestId == item.LabTestId))
            {
                return false;
            }

            await _items.AddAsync(item);
            await _unitOfWork.SaveChangesAsync();
            return true;
        }

        public async Task<bool> UpdateLabTestRequestItemAsync(LabTestRequestItem item)
        {
            var existing = await _items.GetByIdAsync(item.Id);
            if (existing == null || existing.VerifiedById != null)
            {
                return false;
            }

            existing.ReferenceRange = item.ReferenceRange;
            existing.UpdatedAt = DateTime.UtcNow;
            await _unitOfWork.SaveChangesAsync();
            return true;
        }

        public async Task<bool> DeleteLabTestRequestItemAsync(Guid itemId)
        {
            var existing = await _items.GetByIdAsync(itemId);
            if (existing == null || existing.Status != "Pending")
            {
                return false;
            }

            _items.Delete(existing);
            await _unitOfWork.SaveChangesAsync();
            return true;
        }

        /// <summary>Saves a result. The request is completed when every test in it has one.</summary>
        public async Task<bool> UpdateLabTestResultAsync(Guid itemId, string resultValue, string remarks, Guid technicianId)
        {
            var item = await _items.GetByIdAsync(itemId);
            if (item == null || string.IsNullOrWhiteSpace(resultValue) || item.VerifiedById != null || item.Status == "Cancelled")
            {
                return false;
            }

            item.ResultValue = resultValue.Trim();
            item.Remarks = remarks;
            item.TechnicianId = technicianId;
            item.ResultDate = DateTime.Now;
            item.Status = "Completed";
            item.UpdatedAt = DateTime.UtcNow;

            var request = await _requests.GetByIdAsync(item.LabTestRequestId);
            var othersPending = await _items.ExistsAsync(i =>
                i.LabTestRequestId == item.LabTestRequestId && i.Id != itemId && i.Status == "Pending");
            request.Status = othersPending ? "In Progress" : "Completed";
            request.UpdatedAt = DateTime.UtcNow;

            await _unitOfWork.SaveChangesAsync();
            return true;
        }

        /// <summary>A verified result can no longer be changed. Nobody can verify a result they entered.</summary>
        public async Task<bool> VerifyLabTestResultAsync(Guid itemId, Guid verifiedById)
        {
            var item = await _items.GetByIdAsync(itemId);
            if (item == null || item.Status != "Completed" || item.VerifiedById != null || item.TechnicianId == verifiedById)
            {
                return false;
            }

            item.VerifiedById = verifiedById;
            item.UpdatedAt = DateTime.UtcNow;
            await _unitOfWork.SaveChangesAsync();
            return true;
        }
    }
}
