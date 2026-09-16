using PeopleImagesApi._2_BuildingBlocks;
using PeopleImagesApi._2_BuildingBlocks._1_Ports;
using PeopleImagesApi._3_Core.Images._1_Ports;
using PeopleImagesApi._3_Core.People._1_Ports;
using PeopleImagesApi._3_Core.People._2_Application.Dtos;
using PeopleImagesApi._3_Core.People._2_Application.Mappings;
using PeopleImagesApi._3_Core.People._2_Application.Utils;
using PeopleImagesApi._3_Core.People._3_Domain.Errors;

namespace PeopleImagesApi._3_Core.People._2_Application.UseCases;

public sealed class PersonImageUcDelete(
   IPersonRepository repository,
   IImageUseCases imageUseCases,
   IUnitOfWork unitOfWork,
   IClock clock,
   ILogger<PersonImageUcDelete> logger
) {
   public async Task<Result<PersonDto>> ExecuteAsync(
      Guid personId,
      string imageBaseUrl,
      CancellationToken ct
   ) {
      var person = await repository.FindByIdAsync(personId, ct);
      if (person is null)
         return Result<PersonDto>.Failure(PersonErrors.PersonNotFound);

      var previousImageUrl = person.ImageUrl;
      if (previousImageUrl is null)
         return Result<PersonDto>.Success(person.ToPersonDto());

      var resultUpdate = person.UpdateImageUrl(null, clock.UtcNow);
      if (resultUpdate.IsFailure)
         return Result<PersonDto>.Failure(resultUpdate.Error);

      await unitOfWork.SaveAllChangesAsync(nameof(PersonImageUcDelete), ct);

      if (PersonImageReference.TryGetManagedFileName(
             previousImageUrl, imageBaseUrl, out var fileName)) {
         var resultDelete = await imageUseCases.DeleteAsync(
            fileName, CancellationToken.None
         );
         if (resultDelete.IsFailure)
            logger.LogWarning(
               "Could not delete image {FileName}: {ErrorCode}",
               fileName,
               resultDelete.Error.Code
            );
      }

      logger.LogInformation("Person image deleted: personId={PersonId}", personId);
      return Result<PersonDto>.Success(person.ToPersonDto());
   }
}

/*
 * Lernziele und Didaktik
 * ----------------------
 * - Zuerst wird die Referenz transaktional aus der Person entfernt.
 * - Anschließend wird die nicht mehr referenzierte Datei bestmöglich gelöscht.
 * - Wiederholtes Löschen ohne vorhandenes Bild bleibt idempotent erfolgreich.
 */
