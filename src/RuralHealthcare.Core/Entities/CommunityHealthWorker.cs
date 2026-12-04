namespace RuralHealthcare.Core.Entities;

public class CommunityHealthWorker
{
    public Guid Id { get; set; }
    public Guid UserId { get; set; }
    public Guid? ClinicId { get; set; }
    public string FullName { get; set; } = string.Empty;
    public string PhoneNumber { get; set; } = string.Empty;
    public string? Zone { get; set; }         // geographic zone / ward
    public bool IsActive { get; set; } = true;
    public DateTime CreatedAt { get; set; }

    public User User { get; set; } = null!;
    public Clinic? Clinic { get; set; }
    public ICollection<CommunityHealthWorkerVisit> Visits { get; set; } = new List<CommunityHealthWorkerVisit>();
}

public class CommunityHealthWorkerVisit
{
    public Guid Id { get; set; }
    public Guid HealthWorkerId { get; set; }
    public Guid PatientId { get; set; }
    public DateTime VisitDate { get; set; }
    public string VisitType { get; set; } = "home_visit"; // home_visit, medication_delivery, dot_supervision, postnatal
    public string? Observations { get; set; }
    public bool MedicationTaken { get; set; }
    public bool RequiresClinicReferral { get; set; }
    public string? ReferralReason { get; set; }
    public double? GpsLatitude { get; set; }
    public double? GpsLongitude { get; set; }
    public DateTime CreatedAt { get; set; }

    public CommunityHealthWorker HealthWorker { get; set; } = null!;
    public Patient Patient { get; set; } = null!;
}
