# BookKeeper

BookKeeper is a small library system. Users register and log in with a JWT, and have one of two roles: the librarian adds and deletes books and sees every book, and library users see the available books, loan them, see their own loans and return them. Each loan is tied to the user who made it, so a user only sees and returns their own loans. The domain logic and the API contract were both built with test-driven development (red, green, refactor). The API stores the books in PostgreSQL through EF Core, a Blazor WebAssembly frontend lets users do the whole flow in the browser, and the whole system runs with Docker Compose.

**Live demo:** https://bj0594.github.io/BookKeeper/. Log in with the **Librarian** or **Reader** button at the top, or type `librarian` or `reader`, with the password `demo`. The demo runs in the browser without the API: it uses the same rules from `BookKeeper.Core`, and reloading the page starts it over. See [Use the live demo](#use-the-live-demo).

## Requirements

- .NET 10 SDK
- Docker Desktop (for Docker Compose)

## Run the tests

From the repository root:

```bash
dotnet test
```

This runs 87 tests:
- 12 domain tests for `BookService` (`BookKeeper.Tests/Domain`)
- 26 API contract tests, one for each line in `Documentation/api.md`: 18 for `/books` and 8 for `/auth` (`BookKeeper.Tests/Api`)
- 1 startup test that checks that the API refuses to start without a valid JWT key (`BookKeeper.Tests/Api/StartupTests.cs`)
- 1 CORS test that checks that the browser may call the API from the frontend (`BookKeeper.Tests/Api/CorsTests.cs`)
- 26 frontend tests for the pages, the menu and the API client (`BookKeeper.Web.Tests`)
- 21 tests for the live demo: the demo clients, the demo data and the banner (`BookKeeper.Web.Tests/Demo*Tests.cs`)

The tests use `FakeBookRepository` and `FakeUserRepository`, so they do not need Docker or a database. `BookKeeperFactory` gives the API a test JWT key, so the tests need no `.env` or user-secrets either. The API tests register and log in through the API, and send the token like a real client. The frontend tests render the pages with bUnit and a fake API client, so they do not need the API. `BasePathNavigationManager` runs the pages under `/BookKeeper/`, as on GitHub Pages.

## Run with Docker Compose

Start Docker Desktop. From the repository root, copy `.env.example` to `.env`, and fill in the values: a JWT key of at least 32 random characters, the database password and the pgAdmin password. `.env` is not committed. Without it, `docker compose up` stops and names the value that is missing.

Then run:

```bash
docker compose up --build -d
```

This starts five services: the API, the Blazor frontend, PostgreSQL, pgAdmin and Traefik. The API creates the tables itself when it starts (EF Core migrations).

| Service | Address |
|---|---|
| Frontend | `http://localhost:5100` |
| API | `http://localhost:8080/books` |
| API through Traefik (ingress) | `http://localhost/books` |
| Scalar | `http://localhost:8080/scalar` |
| Health check | `http://localhost:8080/health` |
| pgAdmin | `http://localhost:5050` |
| Traefik dashboard | `http://localhost:8081/dashboard/` |

### Check the health status

```bash
docker compose ps
```

`api` and `db` show `(healthy)` when they are ready. `GET /health` returns `200 Healthy` when the API can reach the database, and `503 Unhealthy` when it cannot.

### View the data in pgAdmin

1. Open `http://localhost:5050`, and log in with `bookkeeper@book.com` and `PGADMIN_PASSWORD` from `.env`.
2. Right-click **Servers** → **Register** → **Server**. Give it any name under **General**.
3. Under **Connection**: host `db`, port `5432`, maintenance database `bookkeeper`, username `bookkeeper`, password `POSTGRES_PASSWORD` from `.env`.
4. Open **Servers** → your server → **Databases** → `bookkeeper` → **Schemas** → `public` → **Tables**.
5. Right-click `Books` or `Users` → **View/Edit Data** → **All Rows**. `Users` stores only the BCrypt hash of each password, and `LoanedByUserId` in `Books` is the id of the user who has the book.

The host is `db`, the service name in `docker-compose.yaml`, because pgAdmin runs in the same Docker network as the database.

### Where the data is stored

The books and the users are stored in PostgreSQL, in the Docker volume `db_data`. They survive a restart of the API container (`docker compose restart api`) and `docker compose down`.

| Command | What it does |
|---|---|
| `docker compose stop` | Stops all services. `docker compose start` starts them again. |
| `docker compose down` | Removes the containers, keeps the data. pgAdmin forgets the registered server. |
| `docker compose down -v` | Also deletes the volume, so all books and users are gone. |

PostgreSQL reads `POSTGRES_PASSWORD` only when the database is created. If you change it in `.env` later, run `docker compose down -v` first, which deletes the data.

### Build and run the API image alone

```bash
docker build -t bookkeeper-api -f BookKeeper.Api/Dockerfile .
docker run --rm -p 8080:8080 -e Jwt__Key=<JWT_KEY from .env> bookkeeper-api
```

The `Dockerfile` is in `BookKeeper.Api/`, but the build runs from the repository root, because the API also needs `BookKeeper.Core` and `BookKeeper.Infrastructure`. The API stops at startup without `Jwt__Key`. This checks that the image builds and the API starts. Without a database, the endpoints do not work, so use Docker Compose for everything else.

## Run the API without Docker

The API needs PostgreSQL, so the database still runs in Docker. From the repository root:

```bash
docker compose up -d db
dotnet user-secrets set "ConnectionStrings:DefaultConnection" "Host=localhost;Port=5432;Database=bookkeeper;Username=bookkeeper;Password=<POSTGRES_PASSWORD from .env>" --project BookKeeper.Api
dotnet user-secrets set "Jwt:Key" "<JWT_KEY from .env>" --project BookKeeper.Api
dotnet tool install --global dotnet-ef
dotnet ef database update --project BookKeeper.Infrastructure --startup-project BookKeeper.Api -- --environment Development
dotnet run --project BookKeeper.Api
```

- The connection string uses `localhost` instead of `db`, because the API runs on your machine, outside the Docker network.
- `Jwt:Key` is not in `appsettings.json`, so `dotnet run` reads it from user-secrets. Without it, the API stops at startup with `Jwt:Key is missing or shorter than 32 characters`.
- `dotnet user-secrets set` and `dotnet tool install` are only needed once. `database update` is only needed when the tables do not exist yet, or after a new migration.

The API runs on `http://localhost:5135`.

## Log in

There are two roles. One librarian adds and deletes books. Library users loan and return them.

1. Register: `POST /auth/register` with `{ "username": "anna", "password": "Secret-123", "role": "LibraryUser" }`. Use `"role": "Librarian"` for the librarian. Only one librarian can be registered.
2. Log in: `POST /auth/login` with the username and password, and copy `token` from the response.
3. Send the token with each request, as `Authorization: Bearer <token>`.

Without a valid token, the book endpoints answer `401 Unauthorized`. With the wrong role, they answer `403 Forbidden`. The token is valid for one hour. `GET /auth/me` shows the claims in your token.

## Use the frontend

The frontend is a Blazor WebAssembly app (`BookKeeper.Web`): it runs in the browser, and talks to the API over HTTP, like Scalar and the `.http` file do. The API allows the frontend's addresses (`Cors:Origins` in `BookKeeper.Api/appsettings.json`).

- With Docker Compose: `docker compose up --build -d`, and open `http://localhost:5100`. nginx sends the app to the browser.
- Without Docker: start the API, then `dotnet run --project BookKeeper.Web`, and open the address in the log (`http://localhost:5020`). The frontend finds the API through `ApiBaseUrl` in `BookKeeper.Web/wwwroot/appsettings.json` (`http://localhost:8080/`, the API in Docker Compose).

The flow in the browser:

1. **Register** (`/register`): choose a username, a password and a role. Only one librarian can be registered.
2. **Log in** (`/login`). You come to **Books**.
3. As the librarian: add a book with the form, and delete books. A loaned book is marked **Loaned**, and deleting it shows the API's error message.
4. As a library user: loan a book from **Books**, see it in **My loans**, and return it there.
5. **Log out** in the menu. To be two users at the same time, use a normal window for one and a private window for the other.

The login lasts while the tab is open. Reloading the page (F5) logs you out, and so does an expired token (after one hour).

## Use the live demo

https://bj0594.github.io/BookKeeper/ is the same frontend, published by `.github/workflows/pages.yml` on each push to `master`. GitHub Pages only serves files, so there is no API: the workflow writes `"Demo": true` to `appsettings.json`, and `Program.cs` gives the pages `DemoBooksClient` and `DemoAuthClient` instead of the API clients. They use `BookService` and the fake repositories from `BookKeeper.Core` in the browser, so the rules are the same.

The banner at the top has a button per account, so you can log in without typing.

- `librarian` / `demo`: add and delete books. The Hobbit is loaned, so deleting it shows the error message.
- `reader` / `demo`: The Hobbit is under **My loans**. Return it, and loan other books.
- **Register** works too, but a second librarian is refused, as in the API.

Everything lives in the browser tab. Reloading the page starts the demo over. To try the demo locally, add `"Demo": true` to `BookKeeper.Web/wwwroot/appsettings.json` and run `dotnet run --project BookKeeper.Web` (take the line out again before you commit).

## Test the API manually

There are two ways to test the API by hand. Both send real HTTP requests to the running API.

### Scalar

Open `http://localhost:8080/scalar` in a browser while the API runs in Docker Compose (`http://localhost:5135/scalar` with `dotnet run`). Scalar lists every endpoint and lets you send requests by clicking **Test Request**.

1. Register and log in with `/auth/register` and `/auth/login` (see **Log in**), and copy the `token`.
2. Paste the token under **Authentication** at the top of the page. Scalar sends it with every request.
3. As the librarian, send `POST /books` with a title and an author in the body, and copy the `id` from the response.
4. Paste it as `bookId` in loan and return (as a library user) and delete (as the librarian). Log in again and paste the other token to switch user.

If `GET /auth/me` still shows the previous user after you pasted a new token, Scalar is sending the old one. Reload the page with Ctrl+Shift+R, and paste the token again.

### REST Client

Open `BookKeeper.Api/BookKeeper.Api.http` in VS Code with the REST Client extension installed, and click **Send Request** above each request, from top to bottom. The file registers and logs in a librarian and two library users, and runs the whole flow with the right token on each request, including every error in `api.md` and the health check. It reuses the tokens and the book `id` from earlier responses automatically. `@host` at the top is `http://localhost:8080` for Docker Compose. Change it to `http://localhost:5135` for `dotnet run`.

### Why both

- **Scalar** shows the whole API in the browser, with no extra tools to install. It is the quickest way to see the endpoints and try them one by one.
- **The `.http` file** is part of the repository. It documents exactly which requests were tested by hand, runs the whole flow in order without copying ids, and can be run again by anyone.

## Project structure

| Folder or file | Content |
|---|---|
| `BookKeeper.Core` | Domain logic: `Book`, `BookService`, `User` and `Roles`, and the repository interfaces with their fakes (`Repository/`) |
| `BookKeeper.Infrastructure` | Data access with EF Core: `BookKeeperDbContext`, `EfBookRepository`, `EfUserRepository` and the migrations (`Migrations/`) |
| `BookKeeper.Api` | REST API: controllers, `Program.cs` and the `Dockerfile` |
| `BookKeeper.Api/Auth` | Registration and login (`AuthService`), password hashing with BCrypt (`PasswordHasher`), the JWT settings checked at startup (`JwtOptions`), and the token setup for Scalar |
| `BookKeeper.Api/Dtos` | Request bodies: `RegisterRequest`, `LoginRequest` and `CreateBookRequest` |
| `BookKeeper.Tests/Domain` | Domain tests |
| `BookKeeper.Tests/Api` | API contract tests, the startup test, `AuthHelper` (logs in a test user) and `BookKeeperFactory` (the API with the fakes and a test JWT key) |
| `BookKeeper.Web` | Blazor WebAssembly frontend: the pages (`Components/Pages`), the API clients and `TokenStore` (`Api/`), the demo clients and data (`Demo/`), the style (`wwwroot/app.css`), the settings (`wwwroot/appsettings.json`), and the `Dockerfile` with `nginx.conf` |
| `BookKeeper.Web.Tests` | Frontend tests with bUnit, the fake clients, `StubHandler` (a fake API for `BooksClient`), `BasePathNavigationManager` (the app under `/BookKeeper/`), and the tests for the demo |
| `.github/workflows/pages.yml` | Tests, publishes the live demo on GitHub Pages, and checks it with a smoke test |
| `docker-compose.yaml` | The API, the frontend, PostgreSQL, pgAdmin and Traefik. The secrets come from `.env` |
| `.env.example` | The values `.env` must have, without the secrets. Copy it to `.env` |
| `Documentation/diagrams` | The diagrams in Mermaid: architecture, login and token, main flow, data |
| `Documentation` | Specification, API contract and the architecture decision (ADR) |

`BookService` only depends on `IBookRepository`, and `AuthService` on `IUserRepository` and `JwtOptions`. The API uses `EfBookRepository` and `EfUserRepository` (PostgreSQL), and the tests use `FakeBookRepository` and `FakeUserRepository` (memory). The controllers read the user id from the token and pass it to `BookService`, which passes it to the repository.

The frontend pages only know `IBooksClient` and `IAuthClient`. In the app they are `BooksClient` and `AuthClient`, which call the API with the token from `TokenStore`. In the live demo they are `DemoBooksClient` and `DemoAuthClient`, which use `BookService` from Core in the browser. In the tests they are `FakeBooksClient` and `FakeAuthClient`.

## Architecture review

A review of BookKeeper as it is at the end of module 3: how the system is built, and what could be better. The decision for the first weakness is in the [ADR](Documentation/adr.md).

### How the system works today

The diagrams: [architecture](Documentation/diagrams/architecture.md), [login and token](Documentation/diagrams/login-and-token.md), [main flow](Documentation/diagrams/main-flow.md) and [data](Documentation/diagrams/data.md).

- **Where the components run.** Everything runs in Docker Compose on one machine (`docker-compose.yaml`): `traefik` (ingress), `web` (nginx with the Blazor WebAssembly files), `api` (ASP.NET Core), `db` (PostgreSQL 17) and `pgadmin`. Without Docker, the API and the frontend can run with `dotnet run`, with the database still in Docker.
- **How they communicate.** The browser gets the app from `web` over HTTP, and the app then calls `api` from the browser on `http://localhost:8080/`, which the API allows (CORS). Traefik sends every request on `localhost:80` to `api`. `api` reaches `db` through EF Core and Npgsql on `db:5432`, and so does pgAdmin. Scalar and the REST Client file call `api` directly on `localhost:8080`.
- **Where data is stored.** The books and users are in the tables `Books` and `Users` in PostgreSQL, in the volume `db_data`, so they survive restarts and `docker compose down`. Passwords are stored only as BCrypt hashes. The token is kept in the browser, in memory, once per tab (`TokenStore`).
- **How the user is identified.** Login checks the password with BCrypt and returns a JWT signed with `Jwt:Key` (HMAC-SHA256), with the claims `sub` (user id), `unique_name` and `role`, valid for one hour. The key comes from `.env` in Docker Compose and from user-secrets with `dotnet run`, never from the repository. Every later request sends the token as `Authorization: Bearer <token>`. The API checks the signature, issuer, audience and expiry, reads the user id from `sub`, and the role decides what `[Authorize(Roles = …)]` allows.
- **What depends on what.** The frontend depends on `api`, and never touches the database. It uses `BookKeeper.Core` only in the live demo, where there is no API. `api` depends on `db`: it starts when `db` is healthy, and `/health` is `Unhealthy` when it can't reach it. Inside the API, `BookKeeper.Api` uses `BookKeeper.Core`, and `BookKeeper.Infrastructure` implements the repository interfaces from Core, so Core depends on nothing. Traefik depends on the Docker Engine, because it reads the labels through `docker.sock`.

### Weaknesses

**1. The JWT signing key is in the repository (fixed, see the ADR)**

- **Problem:** `Jwt:Key` is in `BookKeeper.Api/appsettings.json`, and has been in the public repository since it was added.
- **Consequence:** Anyone who reads the repository can sign their own token with any user id and the role `Librarian`, and gets full access. Changing the file is not enough, because the key stays in the git history.
- **Solution:** Read the key from an environment variable that is not committed (`.env` for Docker Compose, user-secrets for `dotnet run`), create a new key, and stop the API at startup if the key is missing. See the [ADR](Documentation/adr.md).
- **Priority:** High. It breaks the login for the whole system, and the fix is small.

**2. Anyone can become the librarian**

- **Problem:** The role is chosen at registration (`RegisterRequest.Role`), and the first user who chooses `Librarian` gets it (`AuthService.Register`).
- **Consequence:** In a new environment, or after `docker compose down -v`, whoever registers first controls the library. The rule "only one librarian" protects the role from the second person, not the first.
- **Solution:** Registration always gives `LibraryUser`. The librarian is created when the API starts, from settings that are not in the repository.
- **Priority:** High. It is the same kind of problem as weakness 1: the most powerful role is open to anyone who comes first.

**3. Many ways in, and the ingress is only used for the API**

- **Problem:** Traefik routes `localhost:80` to the API, but the frontend has its own port (`5100`), and the API (`8080`), PostgreSQL (`5432`), pgAdmin (`5050`) and the Traefik dashboard (`8081`, with `--api.insecure=true`) are all open on the machine.
- **Consequence:** There is no single place that controls the traffic, so rules like HTTPS or rate limiting would have to be added in several places. The database and the dashboard are reachable from outside the Docker network.
- **Solution:** One entry: Traefik with a rule per host (`web.localhost` and `api.localhost`), no published ports on `api` and `db`, and the dashboard turned off or protected.
- **Priority:** Medium. It matters as soon as the system runs anywhere but on a developer's machine.

**4. No HTTPS**

- **Problem:** All traffic is plain HTTP. The API's `Program.cs` calls `UseHttpsRedirection()`, but the container has no HTTPS port, so it does nothing.
- **Consequence:** Passwords and tokens are sent in clear text, and anyone on the same network can read them and reuse the token.
- **Solution:** TLS in Traefik: a self-signed certificate locally, and Let's Encrypt when the system has a real domain. The services behind Traefik can stay on HTTP inside the Docker network.
- **Priority:** Medium locally, high in production. It builds on weakness 3, because one entry point is the natural place for TLS.

## Documentation

- [Specification](Documentation/Specification.md): requirements, flow, interface, test list, decisions and limitations
- [API contract](Documentation/api.md): endpoints, requests, responses and status codes
- [Architecture decision](Documentation/adr.md): secrets in configuration, and why they are read from environment variables
- [Architecture](Documentation/diagrams/architecture.md): the containers, the clients, ports and dependencies, and the live demo
- [Login and token](Documentation/diagrams/login-and-token.md): how a user is identified
- [Main flow](Documentation/diagrams/main-flow.md): what a librarian and a library user can do
- [Data](Documentation/diagrams/data.md): the tables in PostgreSQL
