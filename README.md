![.NET](https://img.shields.io/badge/.NET-10.0-512BD4?logo=dotnet&logoColor=white)
![C#](https://img.shields.io/badge/C%23-239120?logo=csharp&logoColor=white)
![ASP.NET Core](https://img.shields.io/badge/ASP.NET%20Core-Web%20API%20%2B%20MVC-512BD4)
![EF Core](https://img.shields.io/badge/EF%20Core-Code--First-512BD4)
![SQL Server](https://img.shields.io/badge/SQL%20Server-LocalDB-CC2927?logo=microsoftsqlserver&logoColor=white)
![Swagger](https://img.shields.io/badge/Swagger-OpenAPI-85EA2D?logo=swagger&logoColor=black)
![Azure Blob Storage](https://img.shields.io/badge/Azure-Blob%20Storage-0078D4?logo=microsoftazure&logoColor=white)
![Docker](https://img.shields.io/badge/Docker-Container-2496ED?logo=docker&logoColor=white)
![Bootstrap](https://img.shields.io/badge/Bootstrap-5.3-7952B3?logo=bootstrap&logoColor=white)
![xUnit](https://img.shields.io/badge/Tests-xUnit-5E1F87)
![GitHub Actions](https://img.shields.io/badge/CI-GitHub%20Actions-2088FF?logo=githubactions&logoColor=white)

<!-- If the CI badge is green, delete this comment. If new runs are rejected with "recent account payments have failed",
     that is the college GitHub organisation billing limit and not the code. Put a short note about it here. -->

# RaceDay - Parts 2 and 3

**Module:** PROG6212 Programming 2B | **Student:** Jensen Rajah - ST10442661 | **Institution:** IIE Emeris Westville

RaceDay is a platform for South African road running, walking and cycling events. Part 2 is the REST API. Part 3 is the MVC web
application that consumes it, with Azure Blob Storage in the API and Docker for the MVC.

**Contents:** [Part 3 - MVC web app](#part-3---mvc-web-application) | [Part 2 - REST API](#part-2---rest-api) | [AI use disclosure](#ai-use-disclosure) | [References](#references)

---

## Part 3 - MVC Web Application

Part 3 adds an ASP.NET Core MVC front end in `Part3/RaceDay.Web`. It has no database access and no business logic: every read and
write goes to the Part 2 REST API over HTTP. Azure Blob Storage is used by the API only, and the MVC never talks to Azure directly.
The MVC runs in a Docker container.


![Part 3 green CI build](<img width="1408" height="873" alt="image" src="https://github.com/user-attachments/assets/2b8d5960-f2d2-4e88-b83e-e077b2fda38a" />[![CI](https://github.com/EMKNDW/prog6212-g1-2026-poe-jensenstudent04/actions/workflows/main.yml/badge.svg)](https://github.com/EMKNDW/prog6212-g1-2026-poe-jensenstudent04/actions/workflows/main.yml)

### 3.1 The two roles

| Role | What they can do in the web app |
|---|---|
| **Organiser** | Dashboard (events created, enrolments per event, upcoming dates), create, edit and delete events with a banner upload, manage categories, view enrolments and confirm or cancel them, capture finish times and positions |
| **Participant** | Browse and filter upcoming events, view event details, enter an event under a category, view my enrolments and their status, view my results (for example "1st out of 12"), edit my profile and upload a profile picture |

Navigation changes with the logged-in role. Logged-out users are sent to the login page, and a user with the wrong role is sent to an
Access Denied page. Enrolment statuses are colour coded: Pending (amber), Confirmed (green) and Cancelled (red).

### 3.2 How the MVC talks to the API

- A typed `ApiClient` is registered through `IHttpClientFactory` [1]. It is the only class in the MVC that calls the API.
- On login the API sets its own server-side session cookie. The MVC copies that cookie into its own session [2] together with the
  user id, role and name, and sends the cookie back on every API call.
- A `RoleAuthorize` action filter checks the session role before a controller action runs.
- If the API session is lost (for example after an API restart) the API answers 401, the MVC clears its session and sends the user to log in again.
- Roles are enforced in both places: the MVC hides and blocks pages, and the API still returns 403 for the wrong role.

### 3.3 Running locally

1. Create the database (first run only): `dotnet ef database update --project Part2/RaceDay/RaceDay`
2. Start the API: `dotnet run --project Part2/RaceDay/RaceDay --launch-profile http` (listens on `http://localhost:5298`).
3. Start the MVC: `dotnet run --project Part3/RaceDay.Web`, then open `http://localhost:5100`.

The API address the MVC uses is `ApiBaseUrl` in `Part3/RaceDay.Web/appsettings.json`.

### 3.4 Running in Docker

Only the MVC runs in the container. The API stays on the host machine, so start it with the `http-docker` profile first (it listens on
all interfaces and turns off the https redirect):

```bash
dotnet run --project Part2/RaceDay/RaceDay --launch-profile http-docker
```

Then build and run the MVC container from the repository root:

```bash
docker build -t raceday-web Part3/RaceDay.Web
docker run --rm -p 8080:8080 -e ApiBaseUrl=http://host.docker.internal:5298 -e ApiPublicUrl=http://localhost:5298 raceday-web
```

Open `http://localhost:8080`. If port 8080 is already used on your machine, change the first number, for example `-p 8081:8080`, and open
`http://localhost:8081`. The Dockerfile uses a multi-stage build [3]: the SDK image restores and publishes the app, and the smaller
ASP.NET Core runtime image runs it as a non-root user.

### 3.5 Changes to the Part 2 API for Part 3

- **Azure Blob Storage:** banners and profile pictures are saved through an `IImageStore` interface. `BlobImageStore` uploads to Azure
  Blob Storage [4] and the blob URL is stored in the database. If no connection string is configured the API falls back to
  `LocalImageStore` (the Part 2 `/uploads` folder).
- **Enrolment status endpoint (Part 2 feedback):** `PUT /api/enrolments/{id}/status` lets the owning Organiser set an enrolment to
  Pending, Confirmed or Cancelled. New enrolments now start as Pending instead of Confirmed.
- **HTTPS redirect switch:** `UseHttpsRedirection` in configuration turns the redirect off, because the container calls the API over
  plain http. A `http-docker` launch profile listens on all interfaces for the same reason.
- New unit tests cover the status endpoint (owner, other organiser, invalid status, unknown enrolment) and the Pending default.

### 3.6 Azure Blob Storage setup

1. Create a Storage account in the Azure portal and enable **Allow Blob anonymous access** (Settings, Configuration).
2. Copy a connection string (Security + networking, Access keys).
3. Store it as a user secret so it is never committed to GitHub:
   ```bash
   dotnet user-secrets init --project Part2/RaceDay/RaceDay
   dotnet user-secrets set "AzureBlob:ConnectionString" "<your connection string>" --project Part2/RaceDay/RaceDay
   ```
4. Restart the API. The container `raceday-images` is created on the first upload, with blobs under `banners/` and `profiles/`.

The connection string is intentionally not in this repository, so a fresh clone uses the local `/uploads` fallback until the secret above is set.

### 3.7 User interface

The layout and components use Bootstrap 5.3 [5], with a custom RaceDay theme (navy, orange and teal) in `wwwroot/css/site.css`.
Invalid input shows a clear message next to the field and never a raw error.

### 3.8 Continuous integration

The GitHub Actions workflow in `.github/workflows/main.yml` checks the required files, restores, builds and tests Part 2, builds the
Part 3 MVC project and builds the Part 3 Docker image.

### 3.9 Known limitations

- Replacing a banner or profile picture uploads a new blob and does not delete the old one.
- The API must be reachable from the container at `host.docker.internal:5298`, so only the MVC is containerised.
- Pages use server-side validation only (no client-side validation scripts).

### 3.10 Youtube Video Link
Youtube Video Link Demonstration : https://youtu.be/j618PNhOt2c

---

## Part 2 - REST API

### 2.1 Overview

RaceDay is a REST API for South African road running, walking and cycling events. Organisers create and manage events, categories and sponsors, and capture race results. Participants browse events, enrol in a category and view their own results.

It is built with ASP.NET Core Web API (.NET 10) [6], EF Core Code-First migrations [7] and SQL Server (LocalDB). The schema matches my Part 1 SQL script (8 tables: Users, EventTypes, Events, Categories, Enrolments, Results, Sponsors, EventSponsors).

- **Authentication:** users register with a role. Passwords are hashed with ASP.NET's `PasswordHasher<AppUser>`, and plain-text passwords are never stored. Login stores the user ID and role in a **server-side session** [2]. The hashing and session pattern follows the lecturer's Authentication sample [8].
- **Authorisation:** a custom `[SessionAuthorize]` filter returns **401** when nobody is logged in and **403** when the role is wrong. Controllers also check ownership, so an Organiser can only change their own events (403 otherwise).
- **Endpoints:** all 30 endpoints from my Part 1 API plan, grouped into Auth, Users, Events, EventTypes, Categories, Enrolments, Results and Sponsors controllers, all documented in Swagger [9].
- **Status codes:** 201 created, 200 ok, 204 deleted, 400 validation or business rule, 401 not logged in, 403 wrong role or not the owner, 404 not found, 409 duplicate or in use.
- **Business rules:** enrolling is blocked for past events, for a category that doesn't belong to the event, for duplicates, and when the participant's age (from date of birth) is outside the category's min/max age. An event cannot be deleted while it has categories, enrolments or sponsors.
- **Image upload:** event banners and profile pictures are stored on local disk (max 2 MB, jpg/png/webp). In Part 3 they move to Azure Blob Storage (see section 3.5).

**Design note from Part 1 feedback:** I kept `DistanceKm` on both Events and Categories. An event has a headline distance, and categories can differ (e.g. a 5 km and a 10 km race in one event). I kept the sponsor tables because the API plan includes sponsor endpoints. I did not change the Part 1 schema in Part 2, so the database matches the submitted plan.

### 2.2 Roles

| Role | Can do |
|---|---|
| **Organiser** | Create, update and delete **their own** events; manage categories; add and remove sponsors; view enrolments for their events; capture and update results |
| **Participant** | Browse events; enrol in and cancel their own enrolments; view their own enrolments and results; update their own profile |
| **Anyone (no login)** | Register, log in, view event types and events, view public event results |

Role is chosen at registration and enforced on the server for every protected endpoint.

### 2.3 Setup and run

1. Clone the repository: `git clone https://github.com/EMKNDW/prog6212-g1-2026-poe-jensenstudent04.git`
2. Open `Part2/RaceDay/RaceDay.slnx` in Visual Studio. In `Part2/RaceDay/RaceDay/appsettings.json`, set `DefaultConnection` to your SQL Server. The default is `Server=(localdb)\MSSQLLocalDB;Database=RaceDayApiDb;Trusted_Connection=True;`.
3. Create the database. Open **Tools > NuGet Package Manager > Package Manager Console**, set the Default project to `RaceDay`, and run `Update-Database -Project RaceDay -StartupProject RaceDay`. This applies the `InitialCreate` migration and seeds the Run, Walk and Cycle event types.
4. Set `RaceDay` (the API, not the tests) as the startup project and press F5.
5. Swagger opens at `https://localhost:7223/swagger`. To try protected endpoints, call **POST /api/auth/register** and then **POST /api/auth/login**. The session cookie is kept by the browser. Sessions are in memory, so log in again after restarting the app.
6. Run the tests: **Test > Run All Tests** in Visual Studio, or `dotnet test Part2/RaceDay/RaceDay.slnx`. The tests use an in-memory database, so no SQL Server is needed.

### 2.4 CI/CD

The GitHub Actions workflow (`.github/workflows/main.yml`) runs on every push. It checks that the required files exist (including the Part 1 documents and `docs/RaceDay_ERD.png`), restores, builds in Release, and runs all unit tests.

<img width="1498" height="898" alt="Screenshot 2026-10-19 213539" src="https://github.com/user-attachments/assets/ae0568bd-c8c9-4081-8052-49de86001b1f" />

### 2.5 Unit testing

xUnit tests with EF Core InMemory, written in the pattern shown in the lecturer's Unit Testing sample [8] and following Microsoft's guidance on testing controllers [10]. They cover:

- **Registration and login:** success with a hashed password, duplicate email (409), wrong password (401), unknown email (401)
- **Role rejection:** the `[SessionAuthorize]` filter gives 401 with no session, 403 for the wrong role, and allows the correct role
- **Event management by an Organiser:** create (201), invalid event type (400), update by a different Organiser (403), delete by the owner (204), unknown event (404)
- **Enrolments:** success (201), duplicate (409), category from another event (400), past event (400), age outside the category range (400)


<img width="1919" height="515" alt="Screenshot 2026-10-19 212653" src="https://github.com/user-attachments/assets/e66d3935-8aa9-4d83-89bd-04496f1d9d37" />


### 2.6 Video

[Part 2 demo video](https://youtu.be/sWk1sTdS7h4)


---

## AI use disclosure

I used Claude (Anthropic) as a learning and coding assistant in Parts 2 and 3. I reviewed, built, ran and tested everything, and I can explain how it works.

**Part 2** (unchanged from my Part 2 submission):

- explaining concepts (sessions, filters, status codes, testing);
- the project scaffold, such as the DTO classes and the design-time DbContext factory;
- the repetitive CRUD endpoints (Events, Categories, Sponsors, Results, Enrolments), which I pasted, then tested in Swagger and adapted to my schema;
- the unit test boilerplate (fake session and helpers).

I wrote and can explain the registration and login logic, the session handling, and the `SessionAuthorize` filter. I debugged and fixed errors myself, including a login bug that returned 409 instead of 401 and a Swagger "ambiguous HTTP method" error. All code was built, tested and run on my machine.

**Part 3:**

| Area | How AI was used | What I did |
|---|---|---|
| MVC structure, `ApiClient`, session and role filter | Generated a first version and explained the session-cookie design | Built and ran it, tested the login, role and 401 flows, and can explain every part |
| Organiser and Participant pages | Generated first drafts of the controllers and views | Fixed build errors, tested every page end to end, and adjusted validation limits to match my API |
| API: Blob storage, status endpoint, HTTPS switch | Drafted the `IImageStore` classes and the status endpoint | Integrated them, added the package, set up my own Azure account, and ran the tests |
| Unit tests for the status endpoint | Drafted the tests | Ran them locally (all 24 pass) |
| Dockerfile and run command | Drafted the multi-stage Dockerfile | Built the image and ran the container against my API |
| Referencing | Suggested the IEEE format | Checked the pages and the reference list |


## References

Numbers follow the order of first citation. Pages accessed on 18 Nov. 2026.

[1] Microsoft, "Make HTTP requests using IHttpClientFactory in ASP.NET Core," Microsoft Learn. [Online]. Available: https://learn.microsoft.com/en-us/aspnet/core/fundamentals/http-requests. [Accessed: Nov. 18, 2026].

[2] Microsoft, "Session and state management in ASP.NET Core," Microsoft Learn. [Online]. Available: https://learn.microsoft.com/en-us/aspnet/core/fundamentals/app-state. [Accessed: Nov. 18, 2026].

[3] Microsoft, "Tutorial: Containerize a .NET app," Microsoft Learn. [Online]. Available: https://learn.microsoft.com/en-us/dotnet/core/docker/build-container. [Accessed: Nov. 18, 2026].

[4] Microsoft, "Quickstart: Azure Blob Storage client library for .NET," Microsoft Learn. [Online]. Available: https://learn.microsoft.com/en-us/azure/storage/blobs/storage-quickstart-blobs-dotnet. [Accessed: Nov. 18, 2026].

[5] Bootstrap Team, "Introduction," Bootstrap v5.3 documentation. [Online]. Available: https://getbootstrap.com/docs/5.3/getting-started/introduction/. [Accessed: Nov. 18, 2026].

[6] Microsoft, "Create web APIs with ASP.NET Core," Microsoft Learn. [Online]. Available: https://learn.microsoft.com/en-us/aspnet/core/web-api/. [Accessed: Nov. 18, 2026].

[7] Microsoft, "Migrations Overview," Microsoft Learn, EF Core. [Online]. Available: https://learn.microsoft.com/en-us/ef/core/managing-schemas/migrations/. [Accessed: Nov. 18, 2026].

[8] N. Gounder, "PROG6212 concept applications (Authentication and Unit Testing samples)," GitHub. [Online]. Available: https://github.com/iiengounder/PROG6212. [Accessed: Nov. 18, 2026].

[9] Microsoft, "Get started with Swashbuckle and ASP.NET Core," Microsoft Learn. [Online]. Available: https://learn.microsoft.com/en-us/aspnet/core/tutorials/getting-started-with-swashbuckle. [Accessed: Nov. 18, 2026].

[10] Microsoft, "Unit test controller logic in ASP.NET Core," Microsoft Learn. [Online]. Available: https://learn.microsoft.com/en-us/aspnet/core/mvc/controllers/testing. [Accessed: Nov. 18, 2026].
