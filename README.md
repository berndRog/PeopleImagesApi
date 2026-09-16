# PeopleImagesApi

PeopleImagesApi is the server for the Android project
`A5_11_PeopleImagesRetrofit`. It extends the JSON-only `PeopleApi` with a
separate image upload while retaining the same People DTO.

## Learning progression

```text
PeopleApi
    Person data as JSON
    imageUrl is only an opaque nullable string

PeopleImagesApi
    Person data still as JSON
    image file in a second multipart request
    imageUrl is generated and managed by the server

PeopleMultipartApi
    Earlier comparison variant
    Person data and image combined in one multipart request
```

The important rule in this project is:

> JSON transports Person data. Multipart transports only the image file.

## HTTP API

Base path:

```text
/peopleapi/v1
```

### People

| Method | Endpoint | Content type | Result |
|---|---|---|---|
| GET | `/people/count` | – | Number of people |
| GET | `/people` | – | All people |
| GET | `/people/{id}` | – | One person |
| POST | `/people` | `application/json` | Create a person |
| PUT | `/people/{id}` | `application/json` | Update person data |
| DELETE | `/people/{id}` | – | Delete person and image |

`imageUrl` in POST and PUT is ignored. The server preserves and manages this
property through the dedicated image endpoints.

### Person image

| Method | Endpoint | Content type | Result |
|---|---|---|---|
| POST | `/people/{id}/image` | `multipart/form-data` | Upload or replace image |
| DELETE | `/people/{id}/image` | – | Remove image |
| GET | `/images/{fileName}` | – | Stream image bytes |

The multipart field must be named `file`. JPEG, PNG and WebP are accepted; the
default maximum file size is 5 MiB. The server generates a UUID-based file name
and never uses the client file name as a physical path.

Both POST and DELETE return the updated `PersonDto`. After upload, `imageUrl`
contains an absolute URL such as:

```text
http://localhost:5081/peopleapi/v1/images/0f2c...a91.png
```

## Upload sequence

```text
POST Person as JSON
        ↓
Person is stored with imageUrl = null
        ↓
POST /people/{id}/image as multipart
        ↓
Image file is stored
        ↓
Person.imageUrl is updated in SQLite
        ↓
Updated PersonDto is returned
```

Replacing an image stores the new file first. The old file is deleted only
after the new URL has been committed. If the database commit fails, the new
file is removed as compensation.

## Domain and persistence

- `Person` is an `AggregateRoot`.
- `EmailVo` and `PhoneVo` provide canonical values.
- `CreatedAt` and `UpdatedAt` use `DateTime` with `DateTimeKind.Utc`.
- SQLite stores People data.
- The local file system stores image bytes.
- EF Core has no Image entity or Image table.

## Run

```bash
dotnet restore
dotnet run --project PeopleImagesApi/PeopleImagesApi.csproj
```

Swagger:

```text
http://localhost:5081/swagger
```

For an Android emulator using the same localhost URL:

```bash
adb reverse tcp:5081 tcp:5081
```

## Manual requests

The complete two-step request is available in:

```text
PeopleImagesApi/_5_ApiTest/PersonImages.http
```

The referenced `test-image.png` is included in the same directory.

## Test

```bash
dotnet test PeopleImagesApi.sln
```

The tests cover JSON CRUD, value-object normalization, UTC timestamps, upload,
download, replacement, image removal, Person deletion, file-type validation and
the upload-size limit. Every test uses its own temporary SQLite database and
image directory.
