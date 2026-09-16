using Asp.Versioning;
using Microsoft.AspNetCore.Mvc;
using PeopleImagesApi._1_Web.Common;
using PeopleImagesApi._2_BuildingBlocks._3_Domain.Enums;
using PeopleImagesApi._2_BuildingBlocks._3_Domain.Errors;
using PeopleImagesApi._3_Core.Images._2_Application.Dtos;
using PeopleImagesApi._3_Core.People._1_Ports;
using PeopleImagesApi._3_Core.People._2_Application.Dtos;

namespace PeopleImagesApi._1_Web.Controllers;

/// <summary>
/// Uploads, replaces and removes the image belonging to one person.
/// </summary>
[ApiVersion("1.0")]
[Route("peopleapi/v{version:apiVersion}/people/{id:guid}/image")]
[ApiController]
public sealed class PersonImagesController(
   IPersonImageUseCases useCases
) : ControllerBase {

   /// <summary>Uploads or replaces the image of one person.</summary>
   /// <remarks>
   /// The request uses multipart/form-data with one file field named file.
   /// Person data itself continues to use the JSON People endpoints.
   /// </remarks>
   /// <response code="200">The image was stored and the Person was updated.</response>
   /// <response code="400">The file is empty, too large or unsupported.</response>
   /// <response code="404">The Person does not exist.</response>
   [HttpPost(Name = "PersonImages_Upload")]
   [Consumes("multipart/form-data")]
   [ProducesResponseType(typeof(PersonDto), StatusCodes.Status200OK)]
   [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
   [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
   public async Task<ActionResult<PersonDto>> UploadAsync(
      [FromRoute] Guid id,
      IFormFile file,
      CancellationToken ct
   ) {
      await using var stream = file.OpenReadStream();
      var upload = new ImageUpload(
         stream,
         file.FileName,
         file.ContentType,
         file.Length
      );

      var result = await useCases.UploadAsync(id, upload, ImageBaseUrl(), ct);
      return result.IsSuccess
         ? Ok(result.Value)
         : ToError(result.Error.Status, result.Error);
   }

   /// <summary>Removes the image belonging to one person.</summary>
   /// <response code="200">The Person now has no ImageUrl.</response>
   /// <response code="404">The Person does not exist.</response>
   [HttpDelete(Name = "PersonImages_Delete")]
   [ProducesResponseType(typeof(PersonDto), StatusCodes.Status200OK)]
   [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
   public async Task<ActionResult<PersonDto>> DeleteAsync(
      [FromRoute] Guid id,
      CancellationToken ct
   ) {
      var result = await useCases.DeleteAsync(id, ImageBaseUrl(), ct);
      return result.IsSuccess
         ? Ok(result.Value)
         : ToError(result.Error.Status, result.Error);
   }

   private string ImageBaseUrl() {
      var version = RouteData.Values["version"]?.ToString() ?? "1";
      return $"{Request.Scheme}://{Request.Host}{Request.PathBase}" +
         $"/peopleapi/v{version}/images";
   }

   private ObjectResult ToError(
      WebErrorStatus status,
      DomainError error
   ) {
      var problem = DomainProblemDetailsFactory.FromDomainError(error, HttpContext);
      return status switch {
         WebErrorStatus.NotFound => NotFound(problem),
         WebErrorStatus.InternalServerError =>
            StatusCode(StatusCodes.Status500InternalServerError, problem),
         _ => BadRequest(problem)
      };
   }
}

/*
 * Lernziele und Didaktik
 * ----------------------
 * - Personendaten werden als JSON, Bilddaten separat als Multipart übertragen.
 * - IFormFile bleibt in der Web-Schicht und wird in ImageUpload übersetzt.
 * - Die Antwort ist die aktualisierte PersonDto mit serverseitiger ImageUrl.
 */
