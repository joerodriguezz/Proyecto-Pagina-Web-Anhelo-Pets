using AnheloPets.API.DTOs;
using AnheloPets.API.Exceptions;
using AnheloPets.API.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace AnheloPets.API.Controllers;

[ApiController]
[Route("api/foster-homes")]
[Authorize(Roles = "Admin")]
public class FosterHomesController : ControllerBase
{
    private readonly IFosterHomeService _fosterHomeService;
    private readonly ISupabaseStorageService _storageService;

    public FosterHomesController(IFosterHomeService fosterHomeService, ISupabaseStorageService storageService)
    {
        _fosterHomeService = fosterHomeService;
        _storageService = storageService;
    }

    [HttpGet]
    public async Task<IActionResult> GetAll() => Ok(await _fosterHomeService.GetAll());

    [HttpGet("{id}")]
    public async Task<IActionResult> GetById(string id) => Ok(await _fosterHomeService.GetById(id));

    [HttpPost]
    public async Task<IActionResult> Create([FromBody] FosterHomeDto fosterHome)
    {
        var created = await _fosterHomeService.Create(fosterHome);
        return CreatedAtAction(nameof(GetById), new { id = created.FosterHomeId }, created);
    }

    [HttpPut("{id}")]
    public async Task<IActionResult> Update(string id, [FromBody] FosterHomeDto fosterHome)
    {
        var updated = await _fosterHomeService.Update(id, fosterHome);
        return Ok(updated);
    }

    [HttpDelete("{id}")]
    public async Task<IActionResult> Deactivate(string id)
    {
        await _fosterHomeService.Deactivate(id);
        return NoContent();
    }

    [HttpPost("{id}/photo")]
    public async Task<IActionResult> UploadPhoto(string id, IFormFile file)
    {
        await _fosterHomeService.GetById(id);

        var (ext, contentType) = await ImageUploadValidator.ValidateAsync(file);

        var path = $"foster-homes/{id}/{Guid.NewGuid()}{ext}";

        string publicUrl;
        using (var stream = file.OpenReadStream())
        {
            publicUrl = await _storageService.UploadPublicAsync("public-media", path, stream, contentType);
        }

        await _fosterHomeService.SetPhotoUrl(id, publicUrl);

        return Ok(new { url = publicUrl });
    }
}
