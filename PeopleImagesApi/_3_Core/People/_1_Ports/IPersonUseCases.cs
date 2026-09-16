using PeopleImagesApi._2_BuildingBlocks;
using PeopleImagesApi._3_Core.People._2_Application.Dtos;

namespace PeopleImagesApi._3_Core.People._1_Ports;

public interface IPersonUseCases {
   Task<Result<PersonDto>> CreateAsync(PersonDto dto, CancellationToken ct);
   Task<Result<PersonDto>> UpdateAsync(Guid id, PersonDto dto, CancellationToken ct);
   Task<Result> DeleteAsync(
      Guid id,
      string imageBaseUrl,
      CancellationToken ct
   );
}

/*
 * Lernziele und Didaktik
 * ----------------------
 * - Der Controller kennt nur den Port der People-Anwendungsfälle.
 * - Der Vertrag enthält keine ASP.NET-Core-Typen.
 * - PersonDto transportiert die JSON-Daten; die Domain-Entität bleibt intern.
 */
