# PeopleApi

PeopleApi is the server for the Android teaching project `A5_10_PeopleRetrofit`.
Upload an image first, then include its URL in the person's JSON.

## HTTP API

All routes are relative to `/peopleapi/v1`.

| Method | Route | Request | Success |
|---|---|---|---|
| POST | `/images` | `multipart/form-data`, field named `file` | `201` with `{"imageUrl":"<absolute URL>"}` and the same URL in `Location` |
| GET | `/images/{fileName}` | | `200` with the image bytes |
| GET | `/people/count` | | `200` with the number of people |
| GET | `/people` | | `200` with all people |
| GET | `/people/{id}` | | `200` with one person |
| POST | `/people` | JSON with optional `imageUrl` | `201` with the created person |
| PUT | `/people/{id}` | JSON with optional `imageUrl` | `200` with the updated person |
| DELETE | `/people/{id}` | | `204`, with the image file retained |

The upload accepts JPEG, PNG and WebP files up to 20 MiB. It checks the file
extension, MIME type and signature. Empty, oversized or unsupported files
return `400`. If an upload fails, skip the person request.

POST and PUT accept an absolute HTTP or HTTPS URL whose path identifies an
existing API image with a UUID-based filename. The server checks the path
independently of the host. A bad reference returns `400` with
`person.image_url_invalid`. SQLite stores the relative path. Responses use
the current request's scheme and host to produce an absolute URL.

PUT replaces the entire person. Send the existing URL to keep the image,
or the new URL to replace it. Null, missing or blank `imageUrl` means the
person has no image. Existing files are retained when references change,
people are deleted or a person write fails after a successful upload.

### Errors

Errors are returned as `ProblemDetails` with the media type
`application/problem+json`. The additional property `code`
identifies the error.

| Status | `code` | Meaning |
|---|---|---|
| 400 | `person.first_name_too_short`, `person.first_name_too_long` | First name outside 2 to 50 characters |
| 400 | `person.last_name_too_short`, `person.last_name_too_long` | Last name outside 2 to 50 characters |
| 400 | `common.email_invalid`, `common.phone_invalid` | Invalid contact data |
| 400 | `person.image_url_invalid` | No valid reference to an existing image |
| 400 | `image.required`, `image.too_large`, `image.type_unsupported` | Invalid upload |
| 404 | `person.not_found`, `image.not_found` | Person or image does not exist |
| 409 | `person.id_exists` | UUID is already in use |
| 500 | `image.storage_failed` | Image file could not be written or read |

A missing or empty `firstName` or `lastName` also returns `400`. That response
lists the affected fields and contains no `code`.

## Run and test

Start the API with its configured database and image directory.

```bash
dotnet run --project PeopleApi/PeopleApi.csproj
```

For manual requests with temporary data, start an isolated instance.

```bash
peopleapi_data=$(mktemp -d)
ConnectionStrings__PeopleDb="Data Source=$peopleapi_data/PeopleApi.db" \
ImageStorage__Directory="$peopleapi_data/images" \
dotnet run --project PeopleApi/PeopleApi.csproj
```

Open Swagger at `http://localhost:5081/swagger`. An Android emulator using
the same localhost port can reach the server with `adb reverse tcp:5081 tcp:5081`.

[Images.http](PeopleApi/_5_ApiTest/Images.http) uploads the included
`test-image.png` and uses its URL to create a person.
[People.http](PeopleApi/_5_ApiTest/People.http) shows how to keep, replace
or remove that reference.

```bash
dotnet build PeopleApi.sln
dotnet test --solution PeopleApi.sln
```

The end-to-end tests use temporary SQLite databases and image directories.
