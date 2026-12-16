using System.Diagnostics.CodeAnalysis;
using Microsoft.AspNetCore.Http.Extensions;

namespace PeopleApi._1_Web.Common;

internal static class ImageUrls {
   [return: NotNullIfNotNull(nameof(path))]
   public static string? ToAbsoluteImageUrl(this HttpRequest request, string? path) =>
      path is null
         ? null
         : UriHelper.BuildAbsolute(request.Scheme, request.Host, request.PathBase, new PathString(path));
}

/*
 * Lernziele und Didaktik
 * ----------------------
 * - Der relative Pfad in der Datenbank gilt für jede Adresse des Servers.
 * - Die Web-Schicht ergänzt den Host, weil sie die aktuelle Anfrage kennt.
 */
