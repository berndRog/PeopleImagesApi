using PeopleImagesApi._2_BuildingBlocks;
using PeopleImagesApi._2_BuildingBlocks._1_Ports;
using PeopleImagesApi._3_Core.Images._1_Ports;
using PeopleImagesApi._3_Core.Images._2_Application.Dtos;
using PeopleImagesApi._3_Core.People._1_Ports;
using PeopleImagesApi._3_Core.People._2_Application.Dtos;
using PeopleImagesApi._3_Core.People._2_Application.Mappings;
using PeopleImagesApi._3_Core.People._2_Application.Utils;
using PeopleImagesApi._3_Core.People._3_Domain.Errors;

namespace PeopleImagesApi._3_Core.People._2_Application.UseCases;

public sealed class PersonImageUcUpload(
   IPersonRepository repository,
   IImageUseCases imageUseCases,
   IUnitOfWork unitOfWork,
   IClock clock,
   ILogger<PersonImageUcUpload> logger
) {
   public async Task<Result<PersonDto>> ExecuteAsync(
      Guid personId,
      ImageUpload upload,
      string imageBaseUrl,
      CancellationToken ct
   ) {
      var person = await repository.FindByIdAsync(personId, ct);
      if (person is null)
         return Result<PersonDto>.Failure(PersonErrors.PersonNotFound);

      var resultImage = await imageUseCases.CreateAsync(upload, ct);
      if (resultImage.IsFailure)
         return Result<PersonDto>.Failure(resultImage.Error);

      var newFileName = resultImage.Value.FileName;
      var previousImageUrl = person.ImageUrl;
      var imageUrl = PersonImageReference.BuildUrl(imageBaseUrl, newFileName);
      var resultUpdate = person.UpdateImageUrl(imageUrl, clock.UtcNow);
      if (resultUpdate.IsFailure) {
         await DeleteQuietlyAsync(newFileName, CancellationToken.None);
         return Result<PersonDto>.Failure(resultUpdate.Error);
      }

      try {
         await unitOfWork.SaveAllChangesAsync(nameof(PersonImageUcUpload), ct);
      }
      catch {
         await DeleteQuietlyAsync(newFileName, CancellationToken.None);
         throw;
      }

      await DeleteReferencedImageQuietlyAsync(
         previousImageUrl, imageBaseUrl, CancellationToken.None
      );
      logger.LogInformation(
         "Person image uploaded: personId={PersonId} fileName={FileName}",
         personId,
         newFileName
      );
      return Result<PersonDto>.Success(person.ToPersonDto());
   }

   private async Task DeleteReferencedImageQuietlyAsync(
      string? imageUrl,
      string imageBaseUrl,
      CancellationToken ct
   ) {
      if (PersonImageReference.TryGetManagedFileName(
             imageUrl, imageBaseUrl, out var fileName))
         await DeleteQuietlyAsync(fileName, ct);
   }

   private async Task DeleteQuietlyAsync(
      string fileName,
      CancellationToken ct
   ) {
      var result = await imageUseCases.DeleteAsync(fileName, ct);
      if (result.IsFailure)
         logger.LogWarning(
            "Could not clean up image {FileName}: {ErrorCode}",
            fileName,
            result.Error.Code
         );
   }
}

/*
 * Lernziele und Didaktik
 * ----------------------
 * - Zuerst wird die neue Datei gespeichert, danach die ImageUrl der Person.
 * - Schlägt das Datenbank-Commit fehl, wird die neue Datei kompensierend gelöscht.
 * - Das vorherige Bild wird erst nach erfolgreichem Commit entfernt.
 */
