namespace RuralHealthcare.Core.Entities;

public class ClinicQueueEntry
{
    public Guid Id { get; set; }
    public Guid ClinicId { get; set; }
    public Guid PatientId { get; set; }
    public Guid? AppointmentId { get; set; }

    public int QueueNumber { get; set; }
    public string Status { get; set; } = "waiting"; // waiting, called, seen, left
    public DateTime CheckedInAt { get; set; }
    public DateTime? CalledAt { get; set; }
    public DateTime? SeenAt { get; set; }
    public string? Notes { get; set; }

    public Clinic Clinic { get; set; } = null!;
    public Patient Patient { get; set; } = null!;
    public Appointment? Appointment { get; set; }
}
