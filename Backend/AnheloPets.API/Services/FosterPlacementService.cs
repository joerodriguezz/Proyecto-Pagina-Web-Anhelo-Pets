using AnheloPets.API.DTOs;
using AnheloPets.API.Exceptions;
using AnheloPets.API.Repository;

namespace AnheloPets.API.Services;

public class FosterPlacementService : IFosterPlacementService
{
    private readonly AnimalFosterPlacementRepository _repository;

    public FosterPlacementService(AnimalFosterPlacementRepository repository)
    {
        _repository = repository;
    }

    public async Task<List<FosterPlacementDto>> GetAll() => await _repository.GetAll();

    public async Task<FosterPlacementDto?> GetById(long id) => await _repository.GetById(id);

    public async Task<FosterPlacementDto?> GetActiveByAnimalId(string animalId)
    {
        if (string.IsNullOrWhiteSpace(animalId))
            throw new ApiException("El ID del animal no es válido.", 400);

        return await _repository.GetActiveByAnimalId(animalId);
    }

    public async Task<FosterPlacementDto> Create(FosterPlacementDto dto)
    {
        if (string.IsNullOrWhiteSpace(dto.AnimalId))
            throw new ApiException("El animal es obligatorio.", 400);

        if (string.IsNullOrWhiteSpace(dto.FosterHomeId))
            throw new ApiException("La casa cuna es obligatoria.", 400);

        ValidateDates(dto);

        return await _repository.Create(dto);
    }

    public async Task<FosterPlacementDto?> Update(long id, FosterPlacementDto dto)
    {
        if (string.IsNullOrWhiteSpace(dto.FosterHomeId))
            throw new ApiException("La casa cuna es obligatoria.", 400);

        ValidateDates(dto);

        return await _repository.Update(id, dto);
    }

    private static void ValidateDates(FosterPlacementDto dto)
    {
        if (dto.EndDate.HasValue && dto.StartDate != default && dto.EndDate.Value < dto.StartDate)
            throw new ApiException("La fecha de fin no puede ser anterior a la fecha de inicio.", 400);
    }

    public async Task<bool> Delete(long id) => await _repository.Delete(id);
}
