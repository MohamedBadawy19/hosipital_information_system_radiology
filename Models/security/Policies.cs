namespace HospitalSystem.Security;

public static class Policies
{
    public const string AdminOnly = "AdminOnly";
    public const string StaffOrAdmin = "StaffOrAdmin";
    public const string DoctorOnly = "DoctorOnly";
    public const string ClinicalUsers = "ClinicalUsers";
    public const string PatientOnly = "PatientOnly";
}