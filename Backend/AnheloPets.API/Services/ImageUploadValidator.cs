using AnheloPets.API.Exceptions;
using Microsoft.AspNetCore.Http;

namespace AnheloPets.API.Services;

/// <summary>
/// Valida imágenes subidas inspeccionando sus magic bytes (JPG, PNG, WEBP) y
/// devuelve extensión y MIME canónicos sin confiar en lo que envía el cliente.
/// </summary>
public static class ImageUploadValidator
{
    public const long MaxPhotoBytes = 5 * 1024 * 1024;

    public static async Task<(string Extension, string ContentType)> ValidateAsync(IFormFile? file)
    {
        if (file == null || file.Length == 0)
            throw new BadRequestException("El archivo es obligatorio.");

        if (file.Length > MaxPhotoBytes)
            throw new BadRequestException("La imagen no puede superar 5MB.");

        var header = new byte[12];
        await using var stream = file.OpenReadStream();
        var bytesRead = await stream.ReadAsync(header.AsMemory(0, header.Length));

        if (bytesRead >= 3 && header[0] == 0xFF && header[1] == 0xD8 && header[2] == 0xFF)
            return (".jpg", "image/jpeg");

        if (bytesRead >= 8 &&
            header[0] == 0x89 && header[1] == 0x50 && header[2] == 0x4E && header[3] == 0x47 &&
            header[4] == 0x0D && header[5] == 0x0A && header[6] == 0x1A && header[7] == 0x0A)
            return (".png", "image/png");

        if (bytesRead >= 12 &&
            header[0] == 0x52 && header[1] == 0x49 && header[2] == 0x46 && header[3] == 0x46 &&
            header[8] == 0x57 && header[9] == 0x45 && header[10] == 0x42 && header[11] == 0x50)
            return (".webp", "image/webp");

        throw new BadRequestException("Solo se permiten imágenes JPG, PNG o WEBP válidas.");
    }
}
