using AnheloPets.API.Exceptions;
using AnheloPets.API.DTOs;
using AnheloPets.API.Repository;

namespace AnheloPets.API.Services;

public class AnimalMedicalRecordService : IAnimalMedicalRecordService
{
    private readonly AnimalMedicalRecordRepository _repo;

    public AnimalMedicalRecordService(AnimalMedicalRecordRepository repo)
    {
        _repo = repo;
    }

    public Task<List<AnimalMedicalRecordDto>> GetAll() => _repo.GetAll();
    public Task<List<AnimalMedicalRecordDto>> GetByAnimal(string animalId) => _repo.GetByAnimal(animalId);
    public Task<AnimalMedicalRecordDto?> GetById(long id) => _repo.GetById(id);
    public Task<AnimalMedicalRecordDto> Create(AnimalMedicalRecordDto dto) => _repo.Create(dto);

    public Task<List<AnimalMedicalRecordDto>> CreateMany(List<AnimalMedicalRecordDto> dtos)
    {
        if (dtos == null || dtos.Count == 0)
            throw new BadRequestException("Debes enviar al menos un registro.");
        if (dtos.Count > 10)
            throw new BadRequestException("No se pueden guardar más de 10 registros a la vez.");
        return _repo.CreateMany(dtos);
    }
    public Task<bool> Delete(long id) => _repo.Delete(id);
}
