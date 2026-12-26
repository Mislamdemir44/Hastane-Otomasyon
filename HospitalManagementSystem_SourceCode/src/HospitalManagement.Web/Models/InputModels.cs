using System.ComponentModel.DataAnnotations;

namespace HospitalManagement.Web.Models
{
    // Forms carry only what the person may decide. The signed-in user, prices, totals and
    // statuses are always filled in on the server.

    public class LoginInput
    {
        [Display(Name = "Kullanıcı adı"), Required(ErrorMessage = "Kullanıcı adını yazın.")]
        public string UserName { get; set; }
        [Display(Name = "Parola"), Required(ErrorMessage = "Parolayı yazın."), DataType(DataType.Password)]
        public string Password { get; set; }
    }

    public class PasswordInput
    {
        [Display(Name = "Şu anki parola"), Required(ErrorMessage = "Şu anki parolayı yazın."), DataType(DataType.Password)]
        public string Current { get; set; }
        [Display(Name = "Yeni parola"), Required(ErrorMessage = "Yeni parolayı yazın."), DataType(DataType.Password)]
        [StringLength(100, MinimumLength = 10, ErrorMessage = "Parola en az 10 karakter olmalıdır.")]
        public string New { get; set; }
        [Display(Name = "Yeni parola (tekrar)"), Compare(nameof(New), ErrorMessage = "Parolalar aynı değil."), DataType(DataType.Password)]
        public string Repeat { get; set; }
    }

    public class UserInput
    {
        [Display(Name = "Ad"), Required(ErrorMessage = "Adı yazın."), StringLength(100)]
        public string FirstName { get; set; }
        [Display(Name = "Soyad"), Required(ErrorMessage = "Soyadı yazın."), StringLength(100)]
        public string LastName { get; set; }
        [Display(Name = "Kullanıcı adı"), Required(ErrorMessage = "Kullanıcı adını yazın.")]
        [RegularExpression("^[a-z0-9._-]{3,50}$", ErrorMessage = "3-50 karakter; küçük harf (a-z), rakam, nokta, tire kullanın.")]
        public string UserName { get; set; }
        [Display(Name = "E-posta"), Required(ErrorMessage = "E-postayı yazın."), EmailAddress(ErrorMessage = "Geçerli bir e-posta yazın.")]
        public string Email { get; set; }
        [Display(Name = "Parola"), Required(ErrorMessage = "Parolayı yazın."), DataType(DataType.Password)]
        [StringLength(100, MinimumLength = 10, ErrorMessage = "Parola en az 10 karakter olmalıdır.")]
        public string Password { get; set; }
        [Display(Name = "Görev")]
        public string Role { get; set; }
    }

    public class PatientInput
    {
        public Guid Id { get; set; }
        [Display(Name = "T.C. kimlik no"), Required(ErrorMessage = "Kimlik numarasını yazın.")]
        [RegularExpression("^[0-9]{11}$", ErrorMessage = "Kimlik numarası 11 rakam olmalıdır.")]
        public string IdentityNumber { get; set; }
        [Display(Name = "Ad"), Required(ErrorMessage = "Adı yazın."), StringLength(100)]
        public string FirstName { get; set; }
        [Display(Name = "Soyad"), Required(ErrorMessage = "Soyadı yazın."), StringLength(100)]
        public string LastName { get; set; }
        [Display(Name = "Doğum tarihi"), Required(ErrorMessage = "Doğum tarihini seçin."), DataType(DataType.Date)]
        public DateTime? DateOfBirth { get; set; }
        [Display(Name = "Cinsiyet"), Required(ErrorMessage = "Bir seçenek seçin.")]
        public string Gender { get; set; }
        [Display(Name = "Kan grubu")]
        public string BloodType { get; set; }
        [Display(Name = "Telefon"), Required(ErrorMessage = "Telefonu yazın."), StringLength(30)]
        public string PhoneNumber { get; set; }
        [Display(Name = "E-posta"), EmailAddress(ErrorMessage = "Geçerli bir e-posta yazın.")]
        public string Email { get; set; }
        [Display(Name = "Adres"), StringLength(500)]
        public string Address { get; set; }
        [Display(Name = "Şehir"), StringLength(100)]
        public string City { get; set; }
        [Display(Name = "Acil durumda aranacak kişi"), StringLength(100)]
        public string EmergencyContactName { get; set; }
        [Display(Name = "Bu kişinin telefonu"), StringLength(30)]
        public string EmergencyContactPhone { get; set; }
        [Display(Name = "Sigorta"), StringLength(100)]
        public string InsuranceProvider { get; set; }
        [Display(Name = "Sigorta no"), StringLength(100)]
        public string InsuranceNumber { get; set; }
    }

    public class DoctorInput
    {
        public Guid Id { get; set; }
        [Display(Name = "Kullanıcı hesabı")]
        public Guid UserId { get; set; }
        [Display(Name = "Departman")]
        public Guid DepartmentId { get; set; }
        [Display(Name = "Uzmanlık")]
        public Guid SpecialtyId { get; set; }
        [Display(Name = "Diploma / sicil no"), Required(ErrorMessage = "Sicil numarasını yazın."), StringLength(50)]
        public string LicenseNumber { get; set; }
        [Display(Name = "Eğitim"), StringLength(500)]
        public string Education { get; set; }
        [Display(Name = "Kısa tanıtım"), StringLength(2000)]
        public string Biography { get; set; }
        [Display(Name = "Muayene ücreti (TL)"), Range(0, 100000, ErrorMessage = "Ücret 0 ile 100000 arasında olmalıdır.")]
        public decimal ConsultationFee { get; set; }
        [Display(Name = "Randevu alınabilir")]
        public bool IsAvailableForAppointment { get; set; } = true;
    }

    public class ScheduleInput
    {
        public Guid DoctorId { get; set; }
        [Range(0, 6)]
        public int DayOfWeek { get; set; }
        public TimeSpan StartTime { get; set; }
        public TimeSpan EndTime { get; set; }
        [Range(1, 100, ErrorMessage = "Günlük randevu sayısı 1 ile 100 arasında olmalıdır.")]
        public int MaxAppointments { get; set; }
    }

    public class LeaveInput
    {
        public Guid DoctorId { get; set; }
        [DataType(DataType.Date)]
        public DateTime StartDate { get; set; }
        [DataType(DataType.Date)]
        public DateTime EndDate { get; set; }
        [Required(ErrorMessage = "İzin nedenini yazın."), StringLength(500)]
        public string Reason { get; set; }
    }

    public class AppointmentInput
    {
        public Guid Id { get; set; }
        [Display(Name = "Hasta")]
        public Guid PatientId { get; set; }
        [Display(Name = "Doktor")]
        public Guid DoctorId { get; set; }
        [Display(Name = "Tarih"), DataType(DataType.Date)]
        public DateTime AppointmentDate { get; set; }
        [Display(Name = "Saat")]
        public TimeSpan StartTime { get; set; }
        [Display(Name = "Tür")]
        public string Type { get; set; } = "Regular";
        [Display(Name = "Not"), StringLength(1000)]
        public string Notes { get; set; }
    }

    public class RecordInput
    {
        public Guid Id { get; set; }
        public Guid AppointmentId { get; set; }
        [Display(Name = "Şikâyet"), Required(ErrorMessage = "Hastanın şikâyetini yazın."), StringLength(2000)]
        public string ChiefComplaint { get; set; }
        [Display(Name = "Tanı"), Required(ErrorMessage = "Tanıyı yazın."), StringLength(2000)]
        public string Diagnosis { get; set; }
        [Display(Name = "Tedavi"), StringLength(4000)]
        public string Treatment { get; set; }
        [Display(Name = "Notlar"), StringLength(4000)]
        public string Notes { get; set; }
        [Display(Name = "Kontrol tarihi"), DataType(DataType.Date)]
        public DateTime? FollowUpDate { get; set; }
    }

    public class PrescriptionItemInput
    {
        public Guid PrescriptionId { get; set; }
        public Guid MedicationId { get; set; }
        [Required(ErrorMessage = "Dozu yazın."), StringLength(100)]
        public string Dosage { get; set; }
        [Required(ErrorMessage = "Kullanım sıklığını yazın."), StringLength(100)]
        public string Frequency { get; set; }
        [StringLength(100)]
        public string Duration { get; set; }
        [Range(1, 100, ErrorMessage = "Kutu sayısı 1 ile 100 arasında olmalıdır.")]
        public int Quantity { get; set; }
        [StringLength(500)]
        public string Instructions { get; set; }
    }

    public class LabTestInput
    {
        public Guid Id { get; set; }
        [Display(Name = "Test adı"), Required(ErrorMessage = "Test adını yazın."), StringLength(200)]
        public string Name { get; set; }
        [Display(Name = "Bölüm"), StringLength(100)]
        public string Department { get; set; }
        [Display(Name = "Açıklama"), StringLength(1000)]
        public string Description { get; set; }
        [Display(Name = "Ücret (TL)"), Range(0, 100000, ErrorMessage = "Ücret 0 ile 100000 arasında olmalıdır.")]
        public decimal Price { get; set; }
        [Display(Name = "Kullanımda")]
        public bool IsActive { get; set; } = true;
    }

    public class MedicationInput
    {
        public Guid Id { get; set; }
        [Display(Name = "İlaç adı"), Required(ErrorMessage = "İlaç adını yazın."), StringLength(200)]
        public string Name { get; set; }
        [Display(Name = "Etken madde"), StringLength(200)]
        public string GenericName { get; set; }
        [Display(Name = "Şekli"), StringLength(100)]
        public string DosageForm { get; set; }
        [Display(Name = "Doz gücü"), StringLength(100)]
        public string Strength { get; set; }
        [Display(Name = "Üretici"), StringLength(200)]
        public string Manufacturer { get; set; }
        [Display(Name = "Stok (kutu)"), Range(0, 1000000, ErrorMessage = "Stok sıfırdan küçük olamaz.")]
        public int StockQuantity { get; set; }
        [Display(Name = "Fiyat (TL)"), Range(0, 1000000, ErrorMessage = "Fiyat sıfırdan küçük olamaz.")]
        public decimal UnitPrice { get; set; }
        [Display(Name = "Kullanımda")]
        public bool IsActive { get; set; } = true;
    }

    public class InvoiceItemInput
    {
        public Guid InvoiceId { get; set; }
        [Required(ErrorMessage = "Açıklama yazın."), StringLength(200)]
        public string Description { get; set; }
        public string ServiceType { get; set; }
        [Range(1, 1000, ErrorMessage = "Miktar 1 ile 1000 arasında olmalıdır.")]
        public int Quantity { get; set; }
        [Range(0.01, 1000000, ErrorMessage = "Birim fiyat sıfırdan büyük olmalıdır.")]
        public decimal UnitPrice { get; set; }
        [Range(0, 100, ErrorMessage = "İndirim 0 ile 100 arasında olmalıdır.")]
        public decimal Discount { get; set; }
        [Range(0, 100, ErrorMessage = "Vergi 0 ile 100 arasında olmalıdır.")]
        public decimal TaxRate { get; set; }
    }

    public class PaymentInput
    {
        public Guid InvoiceId { get; set; }
        [Range(0.01, 100000000, ErrorMessage = "Tutar sıfırdan büyük olmalıdır.")]
        public decimal Amount { get; set; }
        public string PaymentMethod { get; set; }
        [StringLength(100)]
        public string TransactionId { get; set; }
    }
}
