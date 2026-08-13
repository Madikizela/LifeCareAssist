using Microsoft.EntityFrameworkCore;
using RuralHealthcare.Core.Entities;
using RuralHealthcare.Infrastructure.Data;
using RuralHealthcare.Services.Interfaces;

namespace RuralHealthcare.Services;

public class SearchService : ISearchService
{
    private readonly ApplicationDbContext _context;

    public SearchService(ApplicationDbContext context)
    {
        _context = context;
    }

    public async Task<SearchResult<Patient>> SearchPatientsAsync(PatientSearchCriteria criteria)
    {
        var query = _context.Patients
            .Include(p => p.Clinic)
            .AsQueryable();

        // Apply filters
        if (!string.IsNullOrEmpty(criteria.Name))
        {
            var nameParts = criteria.Name.Split(' ', StringSplitOptions.RemoveEmptyEntries);
            foreach (var part in nameParts)
            {
                query = query.Where(p => 
                    p.FirstName.Contains(part) || 
                    p.LastName.Contains(part));
            }
        }

        if (!string.IsNullOrEmpty(criteria.IdNumber))
        {
            query = query.Where(p => p.IdNumber.Contains(criteria.IdNumber));
        }

        if (!string.IsNullOrEmpty(criteria.PhoneNumber))
        {
            query = query.Where(p => p.PhoneNumber != null && p.PhoneNumber.Contains(criteria.PhoneNumber));
        }

        if (!string.IsNullOrEmpty(criteria.Gender))
        {
            // Patient entity doesn't have Gender property, so we'll skip this filter
            // query = query.Where(p => p.Gender == criteria.Gender);
        }

        if (criteria.DateOfBirthFrom.HasValue)
        {
            query = query.Where(p => p.DateOfBirth >= criteria.DateOfBirthFrom.Value);
        }

        if (criteria.DateOfBirthTo.HasValue)
        {
            query = query.Where(p => p.DateOfBirth <= criteria.DateOfBirthTo.Value);
        }

        if (criteria.ClinicId.HasValue)
        {
            query = query.Where(p => p.ClinicId == criteria.ClinicId.Value);
        }

        if (!string.IsNullOrEmpty(criteria.PreferredLanguage))
        {
            query = query.Where(p => p.PreferredLanguage == criteria.PreferredLanguage);
        }

        if (criteria.MedicalConditions?.Any() == true)
        {
            foreach (var condition in criteria.MedicalConditions)
            {
                query = query.Where(p => p.ChronicConditions.Contains(condition));
            }
        }

        var totalCount = await query.CountAsync();
        
        var patients = await query
            .OrderBy(p => p.LastName)
            .ThenBy(p => p.FirstName)
            .Skip((criteria.Page - 1) * criteria.PageSize)
            .Take(criteria.PageSize)
            .ToListAsync();

        return new SearchResult<Patient>
        {
            Results = patients,
            TotalCount = totalCount,
            Page = criteria.Page,
            PageSize = criteria.PageSize
        };
    }

    public async Task<SearchResult<Medication>> SearchMedicationsAsync(MedicationSearchCriteria criteria)
    {
        var query = _context.Medications
            .Include(m => m.Patient)
            .AsQueryable();

        if (!string.IsNullOrEmpty(criteria.Name))
        {
            query = query.Where(m => m.Name.Contains(criteria.Name));
        }

        if (!string.IsNullOrEmpty(criteria.PatientName))
        {
            var nameParts = criteria.PatientName.Split(' ', StringSplitOptions.RemoveEmptyEntries);
            foreach (var part in nameParts)
            {
                query = query.Where(m => 
                    m.Patient.FirstName.Contains(part) || 
                    m.Patient.LastName.Contains(part));
            }
        }

        if (criteria.IsActive.HasValue)
        {
            query = query.Where(m => m.IsActive == criteria.IsActive.Value);
        }

        if (criteria.StartDateFrom.HasValue)
        {
            query = query.Where(m => m.StartDate >= criteria.StartDateFrom.Value);
        }

        if (criteria.StartDateTo.HasValue)
        {
            query = query.Where(m => m.StartDate <= criteria.StartDateTo.Value);
        }

        if (criteria.ClinicId.HasValue)
        {
            query = query.Where(m => m.Patient.ClinicId == criteria.ClinicId.Value);
        }

        var totalCount = await query.CountAsync();
        
        var medications = await query
            .OrderBy(m => m.Name)
            .Skip((criteria.Page - 1) * criteria.PageSize)
            .Take(criteria.PageSize)
            .ToListAsync();

        return new SearchResult<Medication>
        {
            Results = medications,
            TotalCount = totalCount,
            Page = criteria.Page,
            PageSize = criteria.PageSize
        };
    }

    public async Task<SearchResult<Appointment>> SearchAppointmentsAsync(AppointmentSearchCriteria criteria)
    {
        var query = _context.Appointments
            .Include(a => a.Patient)
            .Include(a => a.Clinic)
            .AsQueryable();

        if (!string.IsNullOrEmpty(criteria.PatientName))
        {
            var nameParts = criteria.PatientName.Split(' ', StringSplitOptions.RemoveEmptyEntries);
            foreach (var part in nameParts)
            {
                query = query.Where(a => 
                    a.Patient.FirstName.Contains(part) || 
                    a.Patient.LastName.Contains(part));
            }
        }

        if (!string.IsNullOrEmpty(criteria.Status))
        {
            query = query.Where(a => a.Status == criteria.Status);
        }

        if (!string.IsNullOrEmpty(criteria.AppointmentType))
        {
            query = query.Where(a => a.AppointmentType == criteria.AppointmentType);
        }

        if (criteria.DateFrom.HasValue)
        {
            query = query.Where(a => a.ScheduledDateTime >= criteria.DateFrom.Value);
        }

        if (criteria.DateTo.HasValue)
        {
            query = query.Where(a => a.ScheduledDateTime <= criteria.DateTo.Value);
        }

        if (criteria.ClinicId.HasValue)
        {
            query = query.Where(a => a.ClinicId == criteria.ClinicId.Value);
        }

        var totalCount = await query.CountAsync();
        
        var appointments = await query
            .OrderBy(a => a.ScheduledDateTime)
            .Skip((criteria.Page - 1) * criteria.PageSize)
            .Take(criteria.PageSize)
            .ToListAsync();

        return new SearchResult<Appointment>
        {
            Results = appointments,
            TotalCount = totalCount,
            Page = criteria.Page,
            PageSize = criteria.PageSize
        };
    }

    public async Task<SearchResult<Clinic>> SearchClinicsAsync(ClinicSearchCriteria criteria)
    {
        var query = _context.Clinics.AsQueryable();

        if (!string.IsNullOrEmpty(criteria.Name))
        {
            query = query.Where(c => c.Name.Contains(criteria.Name));
        }

        if (!string.IsNullOrEmpty(criteria.Address))
        {
            query = query.Where(c => c.Address.Contains(criteria.Address));
        }

        if (criteria.Services?.Any() == true)
        {
            foreach (var service in criteria.Services)
            {
                query = query.Where(c => c.Services.Contains(service));
            }
        }

        if (criteria.IsActive.HasValue)
        {
            query = query.Where(c => c.IsActive == criteria.IsActive.Value);
        }

        // Geographic filtering
        if (criteria.Latitude.HasValue && criteria.Longitude.HasValue && criteria.RadiusKm.HasValue)
        {
            var lat = criteria.Latitude.Value;
            var lng = criteria.Longitude.Value;
            var radius = criteria.RadiusKm.Value;

            query = query.Where(c => 
                Math.Sqrt(
                    Math.Pow(69.1 * (c.Latitude - lat), 2) + 
                    Math.Pow(69.1 * (lng - c.Longitude) * Math.Cos(lat / 57.3), 2)
                ) <= radius);
        }

        var totalCount = await query.CountAsync();
        
        var clinics = await query
            .OrderBy(c => c.Name)
            .Skip((criteria.Page - 1) * criteria.PageSize)
            .Take(criteria.PageSize)
            .ToListAsync();

        return new SearchResult<Clinic>
        {
            Results = clinics,
            TotalCount = totalCount,
            Page = criteria.Page,
            PageSize = criteria.PageSize
        };
    }

    public async Task<List<Patient>> QuickSearchPatientsAsync(string query, int limit = 10)
    {
        if (string.IsNullOrEmpty(query))
            return new List<Patient>();

        var patients = await _context.Patients
            .Where(p => 
                p.FirstName.Contains(query) || 
                p.LastName.Contains(query) ||
                p.IdNumber.Contains(query) ||
                (p.PhoneNumber != null && p.PhoneNumber.Contains(query)))
            .OrderBy(p => p.LastName)
            .Take(limit)
            .ToListAsync();

        return patients;
    }

    public async Task<List<Clinic>> FindNearestClinicsAsync(double latitude, double longitude, int limit = 10)
    {
        var clinics = await _context.Clinics
            .Where(c => c.IsActive)
            .ToListAsync();

        // Calculate distances and sort
        var clinicsWithDistance = clinics
            .Select(c => new
            {
                Clinic = c,
                Distance = CalculateDistance(latitude, longitude, c.Latitude, c.Longitude)
            })
            .OrderBy(x => x.Distance)
            .Take(limit)
            .Select(x => x.Clinic)
            .ToList();

        return clinicsWithDistance;
    }

    public async Task<List<Clinic>> FindClinicsWithMedicationAsync(string medicationName, double? latitude = null, double? longitude = null)
    {
        var query = _context.Clinics
            .Where(c => c.IsActive && c.MedicationStock.Any(m => 
                m.Name.Contains(medicationName) && m.InStock));

        var clinics = await query.ToListAsync();

        // If location provided, sort by distance
        if (latitude.HasValue && longitude.HasValue)
        {
            clinics = clinics
                .OrderBy(c => CalculateDistance(latitude.Value, longitude.Value, c.Latitude, c.Longitude))
                .ToList();
        }

        return clinics;
    }

    private static double CalculateDistance(double lat1, double lon1, double lat2, double lon2)
    {
        const double R = 6371; // Earth's radius in kilometers
        var dLat = ToRadians(lat2 - lat1);
        var dLon = ToRadians(lon2 - lon1);
        var a = Math.Sin(dLat / 2) * Math.Sin(dLat / 2) +
                Math.Cos(ToRadians(lat1)) * Math.Cos(ToRadians(lat2)) *
                Math.Sin(dLon / 2) * Math.Sin(dLon / 2);
        var c = 2 * Math.Atan2(Math.Sqrt(a), Math.Sqrt(1 - a));
        return R * c;
    }

    private static double ToRadians(double degrees)
    {
        return degrees * Math.PI / 180;
    }
}