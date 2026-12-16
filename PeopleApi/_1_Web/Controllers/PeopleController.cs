using System.Net.Mime;
using Asp.Versioning;
using Microsoft.AspNetCore.Mvc;
using PeopleApi._1_Web.Common;
using PeopleApi._2_BuildingBlocks._3_Domain.Enums;
using PeopleApi._2_BuildingBlocks._3_Domain.Errors;
using PeopleApi._3_Core.People._1_Ports;
using PeopleApi._3_Core.People._2_Application.Dtos;

namespace PeopleApi._1_Web.Controllers;

/// <summary>Reads, creates, replaces and deletes people as JSON.</summary>
/// <remarks>
/// Images are uploaded separately through POST /images.
/// </remarks>
[ApiVersion("1.0")]
[Route("peopleapi/v{version:apiVersion}/people")]
[ApiController]
public sealed class PeopleController(
   IPersonReadModel readModel,
   IPersonUseCases useCases
) : ControllerBase {

   /// <summary>Returns all people.</summary>
   /// <remarks>
   /// The list is sorted by last name and first name. It is empty if no person
   /// is stored.
   /// </remarks>
   /// <param name="ct">Cancels the operation when the client disconnects.</param>
   /// <response code="200">All stored people.</response>
   /// <response code="500">The people could not be read.</response>
   [HttpGet(Name = "People_GetAll")]
   [ProducesResponseType(
      typeof(IReadOnlyList<PersonDto>), StatusCodes.Status200OK,
      MediaTypeNames.Application.Json
   )]
   [ProducesResponseType(
      typeof(ProblemDetails), StatusCodes.Status500InternalServerError,
      MediaTypeNames.Application.ProblemJson
   )]
   public async Task<ActionResult<IReadOnlyList<PersonDto>>> GetAllAsync(
      CancellationToken ct
   ) {
      var result = await readModel.SelectAllAsync(ct);
      if (result.IsSuccess)
         return Ok(result.Value.Select(WithAbsoluteImageUrl).ToList());

      return ToError(result.Error.Status, result.Error);
   }

   /// <summary>Returns the number of stored people.</summary>
   /// <remarks>
   /// A client can check whether data exists without loading all people.
   /// </remarks>
   /// <param name="ct">Cancels the operation when the client disconnects.</param>
   /// <response code="200">The number of people as a JSON number.</response>
   /// <response code="500">The people could not be counted.</response>
   [HttpGet("count", Name = "People_Count")]
   [ProducesResponseType(
      typeof(int), StatusCodes.Status200OK,
      MediaTypeNames.Application.Json
   )]
   [ProducesResponseType(
      typeof(ProblemDetails), StatusCodes.Status500InternalServerError,
      MediaTypeNames.Application.ProblemJson
   )]
   public async Task<ActionResult<int>> CountAsync(
      CancellationToken ct
   ) {
      var result = await readModel.CountAsync(ct);
      if (result.IsSuccess)
         return Ok(result.Value);

      return ToError(result.Error.Status, result.Error);
   }

   /// <summary>Returns one person.</summary>
   /// <param name="id">UUID of the person.</param>
   /// <param name="ct">Cancels the operation when the client disconnects.</param>
   /// <response code="200">The requested person.</response>
   /// <response code="404">No person has this UUID. Code: person.not_found.</response>
   [HttpGet("{id:guid}", Name = "People_GetById")]
   [ProducesResponseType(
      typeof(PersonDto), StatusCodes.Status200OK,
      MediaTypeNames.Application.Json
   )]
   [ProducesResponseType(
      typeof(ProblemDetails), StatusCodes.Status404NotFound,
      MediaTypeNames.Application.ProblemJson
   )]
   public async Task<ActionResult<PersonDto>> GetByIdAsync(
      [FromRoute] Guid id,
      CancellationToken ct
   ) {
      var result = await readModel.FindByIdAsync(id, ct);
      if (result.IsSuccess)
         return Ok(WithAbsoluteImageUrl(result.Value));

      return ToError(result.Error.Status, result.Error);
   }

   /// <summary>Creates a person.</summary>
   /// <remarks>
   /// The client normally supplies the UUID. The server generates one if the id
   /// is missing or contains only zeros.
   ///
   /// To store a person with an image, upload the image first and send the
   /// returned imageUrl. Null, an empty text or a missing imageUrl means that
   /// the person has no image.
   ///
   /// Possible codes for status 400:
   /// - person.first_name_too_short, person.first_name_too_long
   /// - person.last_name_too_short, person.last_name_too_long
   /// - common.email_invalid, common.phone_invalid
   /// - person.image_url_invalid
   ///
   /// A missing or empty firstName or lastName also returns 400. That response
   /// lists the affected fields and contains no code.
   /// </remarks>
   /// <param name="dto">The person to create.</param>
   /// <param name="ct">Cancels the operation when the client disconnects.</param>
   /// <response code="201">The created person. Location contains its URL.</response>
   /// <response code="400">A value is missing or invalid. Nothing was stored.</response>
   /// <response code="409">The UUID is already in use. Code: person.id_exists.</response>
   [HttpPost(Name = "People_Create")]
   [Consumes(MediaTypeNames.Application.Json)]
   [ProducesResponseType(
      typeof(PersonDto), StatusCodes.Status201Created,
      MediaTypeNames.Application.Json
   )]
   [ProducesResponseType(
      typeof(ProblemDetails), StatusCodes.Status400BadRequest,
      MediaTypeNames.Application.ProblemJson
   )]
   [ProducesResponseType(
      typeof(ProblemDetails), StatusCodes.Status409Conflict,
      MediaTypeNames.Application.ProblemJson
   )]
   public async Task<ActionResult<PersonDto>> CreateAsync(
      [FromBody] PersonDto dto,
      CancellationToken ct
   ) {
      var result = await useCases.CreateAsync(dto, ct);
      if (result.IsFailure)
         return ToError(result.Error.Status, result.Error);

      return CreatedAtRoute(
         "People_GetById",
         new { id = result.Value.Id, version = "1" },
         WithAbsoluteImageUrl(result.Value)
      );
   }

   /// <summary>Replaces the data of an existing person.</summary>
   /// <remarks>
   /// PUT replaces all values. A missing email, phone or imageUrl is stored as
   /// null. The UUID in the route selects the person. The id in the body is
   /// ignored.
   ///
   /// Handling of imageUrl:
   /// - Keep the image: send the current imageUrl.
   /// - Replace the image: upload the new image first and send its imageUrl.
   /// - Remove the image: send null or omit imageUrl.
   ///
   /// The previous image file remains in storage.
   ///
   /// Status 400 uses the same codes as POST /people.
   /// </remarks>
   /// <param name="id">UUID of the person to replace.</param>
   /// <param name="dto">The complete new data of the person.</param>
   /// <param name="ct">Cancels the operation when the client disconnects.</param>
   /// <response code="200">The updated person.</response>
   /// <response code="400">A value is missing or invalid. The person is unchanged.</response>
   /// <response code="404">No person has this UUID. Code: person.not_found.</response>
   [HttpPut("{id:guid}", Name = "People_Update")]
   [Consumes(MediaTypeNames.Application.Json)]
   [ProducesResponseType(
      typeof(PersonDto), StatusCodes.Status200OK,
      MediaTypeNames.Application.Json
   )]
   [ProducesResponseType(
      typeof(ProblemDetails), StatusCodes.Status400BadRequest,
      MediaTypeNames.Application.ProblemJson
   )]
   [ProducesResponseType(
      typeof(ProblemDetails), StatusCodes.Status404NotFound,
      MediaTypeNames.Application.ProblemJson
   )]
   public async Task<ActionResult<PersonDto>> UpdateAsync(
      [FromRoute] Guid id,
      [FromBody] PersonDto dto,
      CancellationToken ct
   ) {
      var result = await useCases.UpdateAsync(id, dto, ct);
      if (result.IsFailure)
         return ToError(result.Error.Status, result.Error);

      return Ok(WithAbsoluteImageUrl(result.Value));
   }

   /// <summary>Deletes one person.</summary>
   /// <remarks>The image file remains in storage.</remarks>
   /// <param name="id">UUID of the person to delete.</param>
   /// <param name="ct">Cancels the operation when the client disconnects.</param>
   /// <response code="204">The person was deleted. The response has no body.</response>
   /// <response code="404">No person has this UUID. Code: person.not_found.</response>
   [HttpDelete("{id:guid}", Name = "People_Delete")]
   [ProducesResponseType(StatusCodes.Status204NoContent)]
   [ProducesResponseType(
      typeof(ProblemDetails), StatusCodes.Status404NotFound,
      MediaTypeNames.Application.ProblemJson
   )]
   public async Task<IActionResult> DeleteAsync(
      [FromRoute] Guid id,
      CancellationToken ct
   ) {
      var result = await useCases.DeleteAsync(id, ct);
      if (result.IsFailure)
         return ToError(result.Error.Status, result.Error);

      return NoContent();
   }

   private PersonDto WithAbsoluteImageUrl(PersonDto person) =>
      person with { ImageUrl = Request.ToAbsoluteImageUrl(person.ImageUrl) };

   private ObjectResult ToError(
      WebErrorStatus status,
      DomainError error
   ) {
      var problem = DomainProblemDetailsFactory.FromDomainError(error, HttpContext);
      return status switch {
         WebErrorStatus.NotFound => NotFound(problem),
         WebErrorStatus.Conflict => Conflict(problem),
         WebErrorStatus.InternalServerError =>
            StatusCode(StatusCodes.Status500InternalServerError, problem),
         _ => BadRequest(problem)
      };
   }
}

/*
 * Lernziele und Didaktik
 * ----------------------
 * - Der Controller beschreibt einen einfachen JSON-Vertrag mit @Body-ähnlicher
 *   Modellbindung über [FromBody].
 * - PersonDto ist das Transportmodell für Requests und Responses. Die Domain-
 *   Entität Person bleibt davon getrennt.
 * - Create und Update speichern die Bildreferenz aus dem JSON-Request.
 * - Die Antwort ergänzt Schema und Host der aktuellen Anfrage.
 * - Die Route bestimmt beim Update die zu ändernde Person; die Id im JSON-Objekt
 *   wird nicht als zweite Ressourcenadresse verwendet.
 * - Die XML-Kommentare erscheinen in Swagger. Sie beschreiben den Vertrag aus
 *   Sicht des Clients: Was wird gesendet, was kommt zurück, welche Fehler gibt es?
 * - Consumes legt fest, welches Format ein Endpunkt annimmt.
 * - ProducesResponseType nennt zu jedem Statuscode den Typ und das Format der
 *   Antwort: JSON für Daten und application/problem+json für Fehler.
 * - Ein allgemeines Produces fehlt bewusst. Es würde das Format der Fehler
 *   ebenfalls auf application/json setzen.
 */
