using System.Globalization;
using HospitalManagement.Domain.Entities;

namespace HospitalManagement.Web.Infrastructure
{
    /// <summary>Turkish display texts. The database keeps the English codes.</summary>
    public static class Tr
    {
        private static readonly CultureInfo Culture = CultureInfo.GetCultureInfo("tr-TR");

        private static readonly Dictionary<string, string> Texts = new()
        {
            ["Scheduled"] = "Planlandı", ["Completed"] = "Tamamlandı", ["Cancelled"] = "İptal edildi", ["No-Show"] = "Gelmedi",
            ["Regular"] = "Muayene", ["Follow-up"] = "Kontrol", ["Emergency"] = "Acil",
            ["Active"] = "Bekliyor", ["Filled"] = "Teslim edildi", ["Expired"] = "Süresi doldu",
            ["Requested"] = "İstendi", ["In Progress"] = "Sürüyor", ["Pending"] = "Bekliyor",
            ["Routine"] = "Rutin", ["Urgent"] = "Acil", ["STAT"] = "Çok acil",
            ["Paid"] = "Ödendi", ["Partially Paid"] = "Kısmen ödendi",
            ["Approved"] = "Onaylandı", ["Rejected"] = "Reddedildi",
            ["Cash"] = "Nakit", ["Credit Card"] = "Kredi kartı", ["Bank Transfer"] = "Havale", ["Insurance"] = "Sigorta",
            ["Consultation"] = "Muayene", ["Lab Test"] = "Laboratuvar", ["Medication"] = "İlaç", ["Procedure"] = "İşlem",
            ["Admin"] = "Yönetici", ["Doctor"] = "Doktor", ["Nurse"] = "Hemşire",
            ["Receptionist"] = "Resepsiyon", ["LabTechnician"] = "Laboratuvar teknisyeni",
            ["Female"] = "Kadın", ["Male"] = "Erkek", ["Other"] = "Diğer",
        };

        public static readonly string[] Days = { "Pazar", "Pazartesi", "Salı", "Çarşamba", "Perşembe", "Cuma", "Cumartesi" };

        public static string Text(string code) => code != null && Texts.TryGetValue(code, out var text) ? text : code;
        public static string Money(decimal value) => value.ToString("N2", Culture) + " TL";
        public static string Date(DateTime? value) => value?.ToString("dd.MM.yyyy", Culture);
        public static string LongDate(DateTime value) => value.ToString("d MMMM yyyy dddd", Culture);
        public static string Time(TimeSpan value) => value.ToString("hh\\:mm");
        public static string Iso(DateTime value) => value.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);
        public static string Name(Patient patient) => patient == null ? "" : $"{patient.FirstName} {patient.LastName}";
        public static string Name(Doctor doctor) => doctor == null ? "" : $"Dr. {doctor.User.FirstName} {doctor.User.LastName}";
        public static string Name(User user) => user == null ? "" : $"{user.FirstName} {user.LastName}";
    }
}
