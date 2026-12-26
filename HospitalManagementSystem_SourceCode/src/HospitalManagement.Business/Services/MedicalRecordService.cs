using HospitalManagement.Business.Interfaces;
using HospitalManagement.DataAccess.Interfaces;
using HospitalManagement.Domain.Entities;

namespace HospitalManagement.Business.Services
{
    public class MedicalRecordService : IMedicalRecordService
    {
        private readonly IGenericRepository<MedicalRecord> _records;
        private readonly IGenericRepository<Appointment> _appointments;
        private readonly IUnitOfWork _unitOfWork;

        public MedicalRecordService(
            IGenericRepository<MedicalRecord> records,
            IGenericRepository<Appointment> appointments,
            IUnitOfWork unitOfWork)
        {
            _records = records;
            _appointments = appointments;
            _unitOfWork = unitOfWork;
        }

        public Task<IEnumerable<MedicalRecord>> GetAllMedicalRecordsAsync() => _records.GetAllAsync();

        public Task<MedicalRecord> GetMedicalRecordByIdAsync(Guid id) => _records.GetByIdAsync(id);

        public Task<MedicalRecord> GetMedicalRecordByAppointmentIdAsync(Guid appointmentId) =>
            _records.GetSingleAsync(r => r.AppointmentId == appointmentId);

        public Task<IEnumerable<MedicalRecord>> GetMedicalRecordsByPatientAsync(Guid patientId) =>
            _records.FindAsync(r => r.PatientId == patientId);

        public Task<IEnumerable<MedicalRecord>> GetMedicalRecordsByDoctorAsync(Guid doctorId) =>
            _records.FindAsync(r => r.DoctorId == doctorId);

        public Task<IEnumerable<MedicalRecord>> GetMedicalRecordsByDateRangeAsync(DateTime startDate, DateTime endDate) =>
            _records.FindAsync(r => r.VisitDate.Date >= startDate.Date && r.VisitDate.Date <= endDate.Date);

        /// <summary>Saves the examination and marks its appointment as completed.</summary>
        public async Task<bool> CreateMedicalRecordAsync(MedicalRecord medicalRecord)
        {
            var appointment = await _appointments.GetByIdAsync(medicalRecord.AppointmentId);
            if (appointment == null || appointment.Status != "Scheduled" ||
                await _records.ExistsAsync(r => r.AppointmentId == medicalRecord.AppointmentId))
            {
                return false;
            }

            // The patient and the doctor always come from the appointment
            medicalRecord.PatientId = appointment.PatientId;
            medicalRecord.DoctorId = appointment.DoctorId;
            appointment.Status = "Completed";
            appointment.UpdatedAt = DateTime.UtcNow;

            await _records.AddAsync(medicalRecord);
            await _unitOfWork.SaveChangesAsync();
            return true;
        }

        public async Task<bool> UpdateMedicalRecordAsync(MedicalRecord medicalRecord)
        {
            var existing = await _records.GetByIdAsync(medicalRecord.Id);
            if (existing == null)
            {
                return false;
            }

            existing.ChiefComplaint = medicalRecord.ChiefComplaint;
            existing.Diagnosis = medicalRecord.Diagnosis;
            existing.Treatment = medicalRecord.Treatment;
            existing.Notes = medicalRecord.Notes;
            existing.FollowUpDate = medicalRecord.FollowUpDate;
            existing.UpdatedAt = DateTime.UtcNow;
            await _unitOfWork.SaveChangesAsync();
            return true;
        }

        /// <summary>Refuses to delete a record that has prescriptions or laboratory requests.</summary>
        public async Task<bool> DeleteMedicalRecordAsync(Guid id)
        {
            var existing = await _records.GetByIdAsync(id);
            if (existing == null || await _records.ExistsAsync(r => r.Id == id && (r.Prescriptions.Any() || r.LabTestRequests.Any())))
            {
                return false;
            }

            _records.Delete(existing);
            await _unitOfWork.SaveChangesAsync();
            return true;
        }
    }
}
