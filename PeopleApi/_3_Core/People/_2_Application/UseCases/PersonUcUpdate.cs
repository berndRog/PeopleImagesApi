using PeopleApi._2_BuildingBlocks;
using PeopleApi._2_BuildingBlocks._1_Ports;
using PeopleApi._2_BuildingBlocks._3_Domain.ValueObjects;
using PeopleApi._3_Core.People._1_Ports;
using PeopleApi._3_Core.People._2_Application.Dtos;
using PeopleApi._3_Core.People._3_Domain.Errors;
using PeopleApi._3_Core.People._2_Application.Mappings;
using PeopleApi._3_Core.People._2_Application.Utils;

namespace PeopleApi._3_Core.People._2_Application.UseCases;

public sealed class PersonUcUpdate(
   IPersonRepository repository,
   IUnitOfWork unitOfWork,
   IClock clock,
   PersonImageReference imageReference,
   ILogger<PersonUcUpdate> logger
) {
   public async Task<Result<PersonDto>> ExecuteAsync(
      Guid id,
      PersonDto dto,
      CancellationToken ct
   ) {
      var person = await repository.FindByIdAsync(id, ct);
      if (person is null)
         return Result<PersonDto>.Failure(PersonErrors.PersonNotFound);

      EmailVo? emailVo = null;
      if (!string.IsNullOrWhiteSpace(dto.Email)) {
         var resultEmail = EmailVo.Create(dto.Email);
         if (resultEmail.IsFailure)
            return Result<PersonDto>.Failure(resultEmail.Error);
         emailVo = resultEmail.Value;
      }

      PhoneVo? phoneVo = null;
      if (!string.IsNullOrWhiteSpace(dto.Phone)) {
         var resultPhone = PhoneVo.Create(dto.Phone);
         if (resultPhone.IsFailure)
            return Result<PersonDto>.Failure(resultPhone.Error);
         phoneVo = resultPhone.Value;
      }

      var imagePath = imageReference.Resolve(dto.ImageUrl);
      if (imagePath.IsFailure)
         return Result<PersonDto>.Failure(imagePath.Error);

      var resultUpdate = person.Update(
         dto.FirstName,
         dto.LastName,
         emailVo,
         phoneVo,
         imagePath.Value,
         clock.UtcNow
      );
      if (resultUpdate.IsFailure)
         return Result<PersonDto>.Failure(resultUpdate.Error);

      var rows = await unitOfWork.SaveAllChangesAsync(nameof(PersonUcUpdate), ct);

      logger.LogInformation(
         "Person updated: personId={PersonId} rows={Rows}",
         person.Id,
         rows
      );

      return Result<PersonDto>.Success(person.ToPersonDto());
   }
}

/*
 * Lernziele und Didaktik
 * ----------------------
 * - Die Route-Id bestimmt, welche Person geändert wird.
 * - PUT ersetzt auch die Bildreferenz. Die Prüfung erfolgt vor der Änderung.
 */
