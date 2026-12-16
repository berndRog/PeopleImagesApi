using System.Net.Http.Headers;

namespace PeopleApiTest.TestInfrastructure;

public abstract class TestBaseEndToEnd : IDisposable {
   protected PeopleImagesApiFactory Factory { get; }
   protected HttpClient Client { get; }

   protected TestBaseEndToEnd() {
      // A fresh factory means a fresh SQLite database for every test instance.
      Factory = new PeopleImagesApiFactory();

      // CreateClient starts the application lazily and routes HTTP calls through
      // ASP.NET Core TestServer instead of opening a real TCP port.
      Client = Factory.CreateClient();
   }

   protected static readonly byte[] PngBytes = Convert.FromBase64String(
      "iVBORw0KGgoAAAANSUhEUgAAAAEAAAABCAQAAAC1HAwCAAAAC0lEQVR42mP8/x8AAusB9WlH0wAAAABJRU5ErkJggg=="
   );

   protected static MultipartFormDataContent CreateMultipart(
      byte[] bytes,
      string fileName,
      string contentType
   ) {
      var form = new MultipartFormDataContent();
      var fileContent = new ByteArrayContent(bytes);
      fileContent.Headers.ContentType = new MediaTypeHeaderValue(contentType);
      form.Add(fileContent, "file", fileName);
      return form;
   }

   public void Dispose() {
      // Dispose the client before the factory removes its temporary resources.
      Client.Dispose();
      Factory.Dispose();
   }
}

/*
 * Lernziele und Didaktik
 * ----------------------
 * - Gemeinsamer Testaufbau wird einmal gekapselt und nicht in jedem Test kopiert.
 * - Die Tests kommunizieren über HttpClient mit der API und bleiben damit echte
 *   End-to-End-Tests der serverseitigen Schichten.
 */
