using PeopleImagesApi._2_BuildingBlocks;
using PeopleImagesApi._3_Core.People._1_Ports;
using PeopleImagesApi._3_Core.People._2_Application.Dtos;

namespace PeopleImagesApi._3_Core.People._2_Application.UseCases;

public sealed class PersonUseCases(
   PersonUcCreate create,
   PersonUcUpdate update,
   PersonUcDelete delete
) : IPersonUseCases {
   public Task<Result<PersonDto>> CreateAsync(
      PersonDto dto,
      CancellationToken ct
   ) => create.ExecuteAsync(dto, ct);

   public Task<Result<PersonDto>> UpdateAsync(
      Guid id,
      PersonDto dto,
      CancellationToken ct
   ) => update.ExecuteAsync(id, dto, ct);

   public Task<Result> DeleteAsync(
      Guid id,
      string imageBaseUrl,
      CancellationToken ct
   ) => delete.ExecuteAsync(id, imageBaseUrl, ct);
}

/*
 * Lernziele und Didaktik
 * ----------------------
 * - Die Fassade bündelt die drei schreibenden People-Anwendungsfälle.
 * - Jeder UseCase bleibt separat lesbar und testbar.
 */
