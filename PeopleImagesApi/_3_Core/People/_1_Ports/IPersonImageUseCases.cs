using PeopleImagesApi._2_BuildingBlocks;
using PeopleImagesApi._3_Core.Images._2_Application.Dtos;
using PeopleImagesApi._3_Core.People._2_Application.Dtos;

namespace PeopleImagesApi._3_Core.People._1_Ports;

public interface IPersonImageUseCases {
   Task<Result<PersonDto>> UploadAsync(
      Guid personId,
      ImageUpload upload,
      string imageBaseUrl,
      CancellationToken ct
   );

   Task<Result<PersonDto>> DeleteAsync(
      Guid personId,
      string imageBaseUrl,
      CancellationToken ct
   );
}

/*
 * Lernziele und Didaktik
 * ----------------------
 * - Personendaten und Bilddatei besitzen getrennte Anwendungsfälle.
 * - Der Port verwendet keine ASP.NET-Core-Typen wie IFormFile.
 * - Die erfolgreiche Operation liefert jeweils die aktualisierte PersonDto.
 */
