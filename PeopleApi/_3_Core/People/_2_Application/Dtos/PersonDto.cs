using System.ComponentModel.DataAnnotations;
namespace PeopleApi._3_Core.People._2_Application.Dtos;

/// <summary>Person data in requests and responses.</summary>
/// <param name="Id" example="01000000-0000-0000-0000-000000000000">UUID of the person.</param>
/// <param name="FirstName" example="Ada">First name, 2 to 50 characters.</param>
/// <param name="LastName" example="Lovelace">Last name, 2 to 50 characters.</param>
/// <param name="Email" example="ada.lovelace@example.org">Optional. Stored in lower case.</param>
/// <param name="Phone" example="+49 30 123456">Optional. Stored without spaces.</param>
/// <param name="ImageUrl">Optional. URL returned by POST /images.</param>
public sealed record PersonDto(
   Guid Id,
   [param: Required]
   string FirstName,
   [param: Required]
   string LastName,
   string? Email,
   string? Phone,
   string? ImageUrl
);

/*
 * Lernziele und Didaktik
 * ----------------------
 * - DTOs verhindern, dass die Domain-Entität direkt zum HTTP-Vertragsmodell wird.
 * - Das erleichtert spätere Änderungen an Domain oder API unabhängig voneinander.
 * - ImageUrl enthält nur Text; Bilddaten gehören nicht zu diesem Vertrag.
 * - Die XML-Kommentare beschreiben die JSON-Felder in Swagger.
 */
