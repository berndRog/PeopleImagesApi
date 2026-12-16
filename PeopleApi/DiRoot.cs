using Asp.Versioning;
using Microsoft.OpenApi;

namespace PeopleApi;

public static class DiRoot {
   public static IServiceCollection AddApiVersioningForPeopleImagesApi(
      this IServiceCollection services
   ) {
      // Define version 1.0 as the default version used by the versioning system.
      services
         .AddApiVersioning(options => {
            options.DefaultApiVersion = new ApiVersion(1, 0);
            options.ReportApiVersions = true;

            // Read the API version from the URL segment /v{version}/.
            options.ApiVersionReader = new UrlSegmentApiVersionReader();
         })
         .AddMvc()
         .AddApiExplorer(options => {
            // Create Swagger groups such as "v1".
            options.GroupNameFormat = "'v'VVV";

            // Replace {version:apiVersion} with the concrete version in Swagger.
            options.SubstituteApiVersionInUrl = true;
         });

      return services;
   }

   public static IServiceCollection AddSwaggerForPeopleImagesApi(
      this IServiceCollection services
   ) {
      // Let Swagger inspect controller endpoints and their metadata.
      services.AddEndpointsApiExplorer();
      services.AddSwaggerGen(options => {
         // Describe the first public API version.
         options.SwaggerDoc("v1", new OpenApiInfo {
            Title = "PeopleApi",
            Version = "v1",
            Description = "Server for the Android project A5_10_PeopleRetrofit. "
               + "Upload an image with POST /images first. Then send the returned "
               + "imageUrl with the person. Errors are returned as ProblemDetails. "
               + "The property code identifies the error."
         });

         options.SupportNonNullableReferenceTypes();

         // Include XML documentation when the compiler generated the XML file.
         var xmlFile = $"{typeof(Program).Assembly.GetName().Name}.xml";
         var xmlPath = Path.Combine(AppContext.BaseDirectory, xmlFile);
         if (File.Exists(xmlPath))
            options.IncludeXmlComments(
               xmlPath,
               includeControllerXmlComments: true
            );
      });
      
      return services;
   }
}

/*
 * Lernziele und Didaktik
 * ----------------------
 * - API-Versionierung und Swagger sind technische Querschnittsfunktionen und
 *   werden deshalb zentral registriert.
 * - Die Version ist Teil der URL und damit für Client und Dokumentation sichtbar.
 * - ApiExplorer liefert die Metadaten, aus denen Swagger das OpenAPI-Dokument
 *   erzeugt. Dadurch werden Controller-Signaturen Teil des API-Vertrags.
 * - Die vom Compiler erzeugte XML-Dokumentation ergänzt in Swagger Summary,
 *   Remarks, Parameterbeschreibungen und Response-Texte der Controller.
 */
