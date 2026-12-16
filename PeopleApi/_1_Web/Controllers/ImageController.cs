using Asp.Versioning;
using Microsoft.AspNetCore.Mvc;
using PeopleApi._1_Web.Common;
using PeopleApi._1_Web.Dtos;
using PeopleApi._2_BuildingBlocks._3_Domain.Enums;
using PeopleApi._2_BuildingBlocks._3_Domain.Errors;
using PeopleApi._3_Core.Images._1_Ports;
using PeopleApi._3_Core.Images._2_Application.Dtos;
using PeopleApi._3_Core.Images._3_Domain.Errors;
using PeopleApi._3_Core.People._2_Application.Utils;

namespace PeopleApi._1_Web.Controllers;

/// <summary>Stores and serves image files.</summary>
[ApiVersion("1.0")]
[Route("peopleapi/v{version:apiVersion}/images")]
[ApiController]
public sealed class ImageController(
   IImageUseCases useCases
) : ControllerBase {

   /// <summary>Uploads one image as multipart/form-data in the file field.</summary>
   /// <response code="201">The response body and Location contain the image URL.</response>
   /// <response code="400">The file is missing, empty, too large or unsupported.</response>
   [HttpPost]
   [Consumes("multipart/form-data")]
   [ProducesResponseType(typeof(ImageUrlDto), StatusCodes.Status201Created)]
   [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
   [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status500InternalServerError)]
   public async Task<ActionResult<ImageUrlDto>> UploadAsync(
      IFormFile? file,
      CancellationToken ct
   ) {
      if (file is null)
         return ToError(ImageErrors.ImageRequired.Status, ImageErrors.ImageRequired);

      await using var stream = file.OpenReadStream();
      var upload = new ImageUpload(stream, file.FileName, file.ContentType, file.Length);
      var result = await useCases.CreateAsync(upload, ct);
      if (result.IsFailure)
         return ToError(result.Error.Status, result.Error);

      var path = PersonImageReference.BuildPath(result.Value.FileName);
      var imageUrl = Request.ToAbsoluteImageUrl(path);
      return Created(imageUrl, new ImageUrlDto(imageUrl));
   }

   /// <summary>Downloads a stored image file.</summary>
   /// <response code="200">The image is returned as binary content.</response>
   /// <response code="404">The image does not exist.</response>
   [HttpGet("{fileName}", Name = "Images_GetByFileName")]
   [ProducesResponseType(StatusCodes.Status200OK)]
   [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
   public async Task<IActionResult> GetByFileNameAsync(
      [FromRoute] string fileName,
      CancellationToken ct
   ) {
      var result = await useCases.OpenAsync(fileName, ct);
      if (result.IsSuccess)
         return File(
            result.Value.Stream,
            result.Value.ContentType,
            enableRangeProcessing: true
         );

      return ToError(result.Error.Status, result.Error);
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
 * - GET /images/{fileName} ist die öffentliche Leseadresse für Coil.
 * - Der Upload liefert eine Bild-URL, bevor eine Person darauf verweist.
 * - Binärdaten werden als Stream übertragen und nicht vollständig gepuffert.
 */
