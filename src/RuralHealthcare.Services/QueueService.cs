using Microsoft.EntityFrameworkCore;
using RuralHealthcare.Core.Entities;
using RuralHealthcare.Infrastructure.Data;

namespace RuralHealthcare.Services;

// DTOs for queue notifications
public class QueuePositionUpdate
{
    public Guid QueueEntryId { get; set; }
    public int NewPosition { get; set; }
    public int EstimatedWaitMinutes { get; set; }
}

public class PatientCalledNotification
{
    public Guid QueueEntryId { get; set; }
    public string PatientName { get; set; } = string.Empty;
}

public interface IQueueService
{
    Task<ClinicQueueEntry> CheckInPatientAsync(Guid clinicId, Guid patientId, Guid? appointmentId = null);
    Task<PatientCalledNotification?> CallNextPatientAsync(Guid clinicId);
    Task<List<ClinicQueueEntry>> GetClinicQueueAsync(Guid clinicId);
    Task<List<QueuePositionUpdate>> CalculateQueuePositionsAsync(Guid clinicId);
}

public class QueueService : IQueueService
{
    private readonly ApplicationDbContext _context;

    public QueueService(ApplicationDbContext context)
    {
        _context = context;
    }

    public async Task<ClinicQueueEntry> CheckInPatientAsync(Guid clinicId, Guid patientId, Guid? appointmentId = null)
    {
        var existingEntry = await _context.ClinicQueue
            .FirstOrDefaultAsync(q =>
                q.ClinicId == clinicId &&
                q.PatientId == patientId &&
                q.Status == "waiting");

        if (existingEntry != null)
            return existingEntry;

        var maxQueueNumber = await _context.ClinicQueue
            .Where(q => q.ClinicId == clinicId && q.CheckedInAt.Date == DateTime.Today)
            .MaxAsync(q => (int?)q.QueueNumber) ?? 0;

        var entry = new ClinicQueueEntry
        {
            Id = Guid.NewGuid(),
            ClinicId = clinicId,
            PatientId = patientId,
            AppointmentId = appointmentId,
            QueueNumber = maxQueueNumber + 1,
            Status = "waiting",
            CheckedInAt = DateTime.UtcNow
        };

        _context.ClinicQueue.Add(entry);
        await _context.SaveChangesAsync();

        return entry;
    }

    public async Task<PatientCalledNotification?> CallNextPatientAsync(Guid clinicId)
    {
        var nextPatient = await _context.ClinicQueue
            .Include(q => q.Patient)
            .Where(q => q.ClinicId == clinicId && q.Status == "waiting")
            .OrderBy(q => q.CheckedInAt)
            .FirstOrDefaultAsync();

        if (nextPatient == null)
            return null;

        nextPatient.Status = "called";
        nextPatient.CalledAt = DateTime.UtcNow;
        await _context.SaveChangesAsync();

        return new PatientCalledNotification
        {
            QueueEntryId = nextPatient.Id,
            PatientName = $"{nextPatient.Patient.FirstName} {nextPatient.Patient.LastName}"
        };
    }

    public async Task<List<ClinicQueueEntry>> GetClinicQueueAsync(Guid clinicId)
    {
        return await _context.ClinicQueue
            .Include(q => q.Patient)
            .Include(q => q.Appointment)
            .Where(q => q.ClinicId == clinicId && (q.Status == "waiting" || q.Status == "called"))
            .OrderBy(q => q.CheckedInAt)
            .ToListAsync();
    }

    public async Task<List<QueuePositionUpdate>> CalculateQueuePositionsAsync(Guid clinicId)
    {
        var queue = await GetClinicQueueAsync(clinicId);
        var averageWaitPerPatient = 15; // minutes
        var positions = new List<QueuePositionUpdate>();

        for (var i = 0; i < queue.Count; i++)
        {
            var entry = queue[i];
            var position = i + 1;
            var estimatedWait = position * averageWaitPerPatient;

            positions.Add(new QueuePositionUpdate
            {
                QueueEntryId = entry.Id,
                NewPosition = position,
                EstimatedWaitMinutes = estimatedWait
            });
        }

        return positions;
    }
}
