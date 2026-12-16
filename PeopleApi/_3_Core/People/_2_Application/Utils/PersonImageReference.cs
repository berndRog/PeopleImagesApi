using PeopleApi._2_BuildingBlocks;
using PeopleApi._3_Core.Images._1_Ports;
using PeopleApi._3_Core.People._3_Domain.Errors;

namespace PeopleApi._3_Core.People._2_Application.Utils;

public sealed class PersonImageReference(IImageFileStorage storage) {
   public const string ImagesPath = "/peopleapi/v1/images";

   public static string BuildPath(string fileName) => $"{ImagesPath}/{fileName}";

   public Result<string?> Resolve(string? imageUrl) {
      if (string.IsNullOrWhiteSpace(imageUrl))
         return Result<string?>.Success(null);

      if (!Uri.TryCreate(imageUrl, UriKind.Absolute, out var uri) ||
          uri.Scheme is not ("http" or "https")) {
         return Result<string?>.Failure(PersonErrors.ImageUrlInvalid);
      }

      // Skip the host check because the same server can use several addresses.
      var prefix = ImagesPath + "/";
      if (!uri.AbsolutePath.StartsWith(prefix, StringComparison.Ordinal))
         return Result<string?>.Failure(PersonErrors.ImageUrlInvalid);

      var fileName = uri.AbsolutePath[prefix.Length..].ToLowerInvariant();
      if (!Guid.TryParseExact(Path.GetFileNameWithoutExtension(fileName), "N", out _) ||
          !storage.Exists(fileName)) {
         return Result<string?>.Failure(PersonErrors.ImageUrlInvalid);
      }

      return Result<string?>.Success(BuildPath(fileName));
   }
}

/*
 * Lernziele und Didaktik
 * ----------------------
 * - Der relative Pfad verweist unabhängig von der Serveradresse auf das Bild.
 * - Die Web-Schicht kennt die Adresse der aktuellen Anfrage.
 * - Der Storage-Port prüft, ob die Datei existiert.
 */
