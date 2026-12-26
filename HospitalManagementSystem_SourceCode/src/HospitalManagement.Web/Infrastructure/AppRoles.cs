namespace HospitalManagement.Web.Infrastructure
{
    public static class AppRoles
    {
        public const string Admin = "Admin";
        public const string Doctor = "Doctor";
        public const string Nurse = "Nurse";
        public const string Receptionist = "Receptionist";
        public const string LabTechnician = "LabTechnician";

        public const string FrontDesk = Admin + "," + Receptionist + "," + Nurse;
        public const string Billing = Admin + "," + Receptionist;
        public const string Medical = Admin + "," + Doctor + "," + Nurse;
        public const string Laboratory = Medical + "," + LabTechnician;
        public const string Pharmacy = Admin + "," + Nurse;

        public static readonly string[] All = { Admin, Doctor, Nurse, Receptionist, LabTechnician };

        public static bool IsInAny(this System.Security.Claims.ClaimsPrincipal user, string roles) =>
            roles.Split(',').Any(user.IsInRole);
    }
}
