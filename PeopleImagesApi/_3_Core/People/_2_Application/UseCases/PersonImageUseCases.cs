using PeopleImagesApi._2_BuildingBlocks;
using PeopleImagesApi._3_Core.Images._2_Application.Dtos;
using PeopleImagesApi._3_Core.People._1_Ports;
using PeopleImagesApi._3_Core.People._2_Application.Dtos;

namespace PeopleImagesApi._3_Core.People._2_Application.UseCases;

public sealed class PersonImageUseCases(
   PersonImageUcUpload upload,
   PersonImageUcDelete delete
) : IPersonImageUseCases {
   public Task<Result<PersonDto>> UploadAsync(
      Guid personId,
      ImageUpload imageUpload,
      string imageBaseUrl,
      CancellationToken ct
   ) => upload.ExecuteAsync(personId, imageUpload, imageBaseUrl, ct);

   public Task<Result<PersonDto>> DeleteAsync(
      Guid personId,
      string imageBaseUrl,
      CancellationToken ct
   ) => delete.ExecuteAsync(personId, imageBaseUrl, ct);
}

/*
 * Lernziele und Didaktik
 * ----------------------
 * - Die Fassade bündelt die beiden personengebundenen Bildoperationen.
 * - Kleine UseCase-Klassen behalten jeweils nur eine Verantwortung.
 */
