using RuralHealthcare.Core.Entities;

namespace RuralHealthcare.Web.Infrastructure;

/// <summary>
/// Centralized role-based authorization logic.
/// Keeps permissions in one place instead of scattered across 50+ page models.
/// </summary>
public static class AuthorizationHelper
{
    // ── Role constants ────────────────────────────────────────────────────────
    public const string SystemAdmin    = "system_admin";
    public const string ClinicAdmin    = "clinic_admin";
    public const string Doctor         = "doctor";
    public const string Nurse          = "nurse";
    public const string Pharmacist     = "pharmacist";
    public const string HealthWorker   = "health_worker";
    public const string Caregiver      = "caregiver";
    public const string Patient        = "patient";

    // ── Permission groups ─────────────────────────────────────────────────────

    /// <summary>Can access admin dashboard</summary>
    public static bool CanAccessAdminDashboard(string? role) =>
        role is SystemAdmin or ClinicAdmin;

    /// <summary>Can manage users (create, edit, delete)</summary>
    public static bool CanManageUsers(string? role) =>
        role is SystemAdmin or ClinicAdmin;

    /// <summary>Can manage clinics (create, edit)</summary>
    public static bool CanManageClinics(string? role) =>
        role == SystemAdmin; // only system admins

    /// <summary>Can view audit logs</summary>
    public static bool CanViewAuditLogs(string? role) =>
        role is SystemAdmin or ClinicAdmin;

    /// <summary>Can view stock forecast</summary>
    public static bool CanViewStockForecast(string? role) =>
        role is SystemAdmin or ClinicAdmin or Pharmacist;

    /// <summary>Can manage medication stock</summary>
    public static bool CanManageStock(string? role) =>
        role is SystemAdmin or ClinicAdmin or Pharmacist;

    /// <summary>Can view queue management</summary>
    public static bool CanManageQueue(string? role) =>
        role is SystemAdmin or ClinicAdmin or Nurse or Doctor;

    /// <summary>Can view/manage patients</summary>
    public static bool CanManagePatients(string? role) =>
        role is SystemAdmin or ClinicAdmin or Doctor or Nurse or HealthWorker;

    /// <summary>Can add/edit medications for patients</summary>
    public static bool CanManageMedications(string? role) =>
        role is SystemAdmin or ClinicAdmin or Doctor or Nurse or Pharmacist;

    /// <summary>Can record vital signs</summary>
    public static bool CanRecordVitals(string? role) =>
        role is SystemAdmin or ClinicAdmin or Doctor or Nurse or HealthWorker;

    /// <summary>Can create/manage referrals</summary>
    public static bool CanManageReferrals(string? role) =>
        role is SystemAdmin or ClinicAdmin or Doctor or Nurse;

    /// <summary>Can dispatch emergency calls</summary>
    public static bool CanDispatchEmergencies(string? role) =>
        role is SystemAdmin or ClinicAdmin or Doctor or Nurse or HealthWorker;

    /// <summary>Can perform CHW community visits</summary>
    public static bool CanDoCommunityVisits(string? role) =>
        role is HealthWorker or ClinicAdmin or SystemAdmin;

    /// <summary>Can see all clinics (not restricted to one)</summary>
    public static bool CanSeeAllClinics(string? role) =>
        role == SystemAdmin;

    /// <summary>Can edit/delete other users (not just their clinic's users)</summary>
    public static bool CanManageAllUsers(string? role) =>
        role == SystemAdmin;

    // ── Clinic scope filtering ────────────────────────────────────────────────

    /// <summary>
    /// Returns the clinic scope for a user. If system_admin, returns null (all clinics).
    /// Otherwise returns the user's ClinicId.
    /// </summary>
    public static Guid? GetClinicScope(string? role, Guid? userClinicId)
    {
        if (role == SystemAdmin)
            return null; // no restriction

        return userClinicId; // scoped to their clinic
    }

    /// <summary>
    /// Check if user can access a specific clinic's data.
    /// System admins can access all, others only their own clinic.
    /// </summary>
    public static bool CanAccessClinic(string? role, Guid? userClinicId, Guid? targetClinicId)
    {
        if (role == SystemAdmin)
            return true; // admins see all

        if (!targetClinicId.HasValue)
            return true; // no clinic restriction on the target

        return userClinicId == targetClinicId;
    }

    /// <summary>
    /// Check if user can manage a specific user record.
    /// System admins can manage all, clinic_admins can only manage users in their clinic.
    /// </summary>
    public static bool CanManageUser(string? managerRole, Guid? managerClinicId, User targetUser)
    {
        if (managerRole == SystemAdmin)
            return true;

        // clinic_admin can only manage users in their clinic (excluding other admins)
        if (managerRole == ClinicAdmin)
        {
            if (targetUser.Role is SystemAdmin or ClinicAdmin)
                return false; // cannot manage other admins

            return targetUser.ClinicId == managerClinicId;
        }

        return false;
    }

    // ── Feature visibility ────────────────────────────────────────────────────

    /// <summary>Role name for display</summary>
    public static string GetRoleDisplayName(string? role) => role switch
    {
        SystemAdmin   => "System Administrator",
        ClinicAdmin   => "Clinic Administrator",
        Doctor        => "Doctor",
        Nurse         => "Nurse",
        Pharmacist    => "Pharmacist",
        HealthWorker  => "Community Health Worker",
        Caregiver     => "Caregiver",
        Patient       => "Patient",
        _             => "Unknown"
    };

    /// <summary>All clinical staff roles (can interact with patients)</summary>
    public static bool IsClinicalStaff(string? role) =>
        role is Doctor or Nurse or Pharmacist or HealthWorker;

    /// <summary>All admin roles (system + clinic)</summary>
    public static bool IsAdmin(string? role) =>
        role is SystemAdmin or ClinicAdmin;
}
