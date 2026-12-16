# AGENTS.md – PeopleApi

## Zweck
PeopleApi ist der Server zum Android-Lehrprojekt A5_10_PeopleRetrofit.

## Maßstab
- Die einfachste technisch korrekte Lösung hat Vorrang.
- Zusätzliche Absicherungen nur gegen Datenverlust, falsch
  gespeicherte Daten oder Abstürze.

## Architektur
- Schichten: _1_Web, _2_BuildingBlocks, _3_Core, _4_Infrastructure.
- HTTP-Typen bleiben in _1_Web.
- EF Core und Dateizugriffe bleiben in _4_Infrastructure.
- Erwartbare Fehler laufen über Result und DomainError.

## Bilder
- Erst POST /images, dann die URL mit der Person speichern.
- Die Datenbank enthält nur den relativen Bildpfad.
- Antworten enthalten die absolute URL zur aktuellen Anfrage.
- PUT ersetzt vollständig. Ein fehlendes imageUrl bedeutet null.
- Nicht referenzierte Bilddateien dürfen liegen bleiben.

## Sprache
- Kommentare im Code: kurzes, einfaches Englisch. Sie erklären das Warum.
- Block "Lernziele und Didaktik" am Dateiende: einfaches Deutsch.
- XML-Kommentare nur in Controllern und HTTP-DTOs, weil Swagger sie
  anzeigt. Sie beschreiben den Vertrag aus Sicht des Clients.
- Jeder Endpunkt dokumentiert Parameter, Statuscodes und Fehlercodes.
- Medientypen stehen als MediaTypeNames in Consumes und
  ProducesResponseType. Kein allgemeines Produces verwenden, weil
  Fehler application/problem+json bleiben sollen.

## Arbeitsweise
- Keine Commits, Tags, Pushes oder Merges ohne ausdrückliche Freigabe.
- PeopleApi.db und App_Data/ nicht ändern oder löschen.
- Vor der Übergabe: dotnet build und dotnet test.
