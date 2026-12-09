using AnheloPets.API.Data;
using AnheloPets.API.DTOs;
using AnheloPets.API.Exceptions;
using AnheloPets.API.Models;
using Microsoft.EntityFrameworkCore;

namespace AnheloPets.API.Repository;

public class RescueRepository
{
    private readonly AnheloPetsDbContext _context;

    public RescueRepository(AnheloPetsDbContext context)
    {
        _context = context;
    }

    public async Task<List<RescateDto>> GetAll()
    {
        return await _context.RescueRecords
            .OrderByDescending(r => r.RescueDate)
            .Select(r => new RescateDto
            {
                RescateId = r.RescueId,
                AnimalId = r.AnimalId,
                AnimalName = r.AnimalId != null
                    ? _context.Animals.Where(a => a.AnimalId == r.AnimalId).Select(a => a.AnimalName).FirstOrDefault() ?? ""
                    : "",
                Fecha = r.RescueDate,
                Ubicacion = r.Location,
                Descripcion = r.Description,
                Status = r.Status,
                FosterHomeId = r.FosterHomeId,
                FosterHomeName = r.FosterHomeId != null
                    ? _context.FosterHomes.Where(f => f.FosterHomeId == r.FosterHomeId).Select(f => f.Name).FirstOrDefault() ?? ""
                    : "",
                VolunteerId = r.VolunteerId,
            })
            .ToListAsync();
    }

    public async Task<RescateDto?> GetById(long id)
    {
        return await _context.RescueRecords
            .Where(r => r.RescueId == id)
            .Select(r => new RescateDto
            {
                RescateId = r.RescueId,
                AnimalId = r.AnimalId,
                AnimalName = r.AnimalId != null
                    ? _context.Animals.Where(a => a.AnimalId == r.AnimalId).Select(a => a.AnimalName).FirstOrDefault() ?? ""
                    : "",
                Fecha = r.RescueDate,
                Ubicacion = r.Location,
                Descripcion = r.Description,
                Status = r.Status,
                FosterHomeId = r.FosterHomeId,
                FosterHomeName = r.FosterHomeId != null
                    ? _context.FosterHomes.Where(f => f.FosterHomeId == r.FosterHomeId).Select(f => f.Name).FirstOrDefault() ?? ""
                    : "",
                VolunteerId = r.VolunteerId,
            })
            .FirstOrDefaultAsync();
    }

    public async Task<RescateDto> Create(RescateDto dto)
    {
        var rescueDate = dto.Fecha ?? DateOnly.FromDateTime(DateTime.UtcNow);
        var status = string.IsNullOrWhiteSpace(dto.Status) ? "Activo" : dto.Status;
        ValidateRescue(rescueDate, status);

        var entity = new RescueRecord
        {
            AnimalId = dto.AnimalId,
            RescueDate = rescueDate,
            Location = dto.Ubicacion,
            Description = dto.Descripcion,
            Status = status,
            FosterHomeId = dto.FosterHomeId,
            VolunteerId = dto.VolunteerId,
            CreatedAt = DateTime.UtcNow,
            CreatedBy = string.IsNullOrWhiteSpace(dto.CreatedBy) ? "api" : dto.CreatedBy,
        };

        _context.RescueRecords.Add(entity);
        try
        {
            await _context.SaveChangesAsync();
        }
        catch (DbUpdateException)
        {
            throw new BadRequestException("No se pudo guardar el rescate: verifica la mascota, casa cuna, rescatista o fecha.");
        }

        return (await GetById(entity.RescueId))!;
    }

    public async Task<RescateDto?> Update(long id, RescateDto dto)
    {
        var entity = await _context.RescueRecords.FindAsync(id);
        if (entity == null) return null;

        var rescueDate = dto.Fecha ?? entity.RescueDate;
        var status = string.IsNullOrWhiteSpace(dto.Status) ? entity.Status : dto.Status;
        ValidateRescue(rescueDate, status);

        entity.AnimalId = dto.AnimalId;
        entity.RescueDate = rescueDate;
        entity.Location = dto.Ubicacion;
        entity.Description = dto.Descripcion;
        entity.Status = status;
        entity.FosterHomeId = dto.FosterHomeId;
        entity.VolunteerId = dto.VolunteerId;
        entity.ModifiedAt = DateTime.UtcNow;
        entity.ModifiedBy = string.IsNullOrWhiteSpace(dto.ModifiedBy) ? "api" : dto.ModifiedBy;

        try
        {
            await _context.SaveChangesAsync();
        }
        catch (DbUpdateException)
        {
            throw new BadRequestException("No se pudo actualizar el rescate: verifica la mascota, casa cuna, rescatista o fecha.");
        }

        return await GetById(id);
    }

    private static void ValidateRescue(DateOnly rescueDate, string status)
    {
        if (rescueDate > DateOnly.FromDateTime(DateTime.UtcNow))
            throw new BadRequestException("La fecha de rescate no puede ser futura.");

        if (status is not ("Activo" or "Cerrado"))
            throw new BadRequestException("El estado del rescate debe ser 'Activo' o 'Cerrado'.");
    }

    public async Task<bool> Close(long id)
    {
        var entity = await _context.RescueRecords.FindAsync(id);
        if (entity == null) return false;

        entity.Status = "Cerrado";
        entity.ModifiedAt = DateTime.UtcNow;
        entity.ModifiedBy = "api";
        await _context.SaveChangesAsync();

        return true;
    }
}
