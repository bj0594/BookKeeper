# Specification – BookKeeper

## 1 The assignment in my own words
A library system that keeps track of which books the library has and which of them are loaned out, and by whom.
The librarian adds, lists and deletes books. Library users see the available books, loan them, see their own loans and return them.
The domain logic is built with TDD and then made available through a REST API.
Assignment 2: the API runs in Docker, stores the books in PostgreSQL through EF Core, and the whole system starts with Docker Compose (API, PostgreSQL, pgAdmin and Traefik), with a health check. No new functionality.
Assignment 3: the API provides registration and login. It creates users, hashes and checks passwords, and returns a JWT after a successful login. The token identifies the user and their role, and limits what they can see and do.
Frontend (optional, assignment 3): a Blazor app where the main flow can be done in the browser. It only talks to the API.
Live demo (portfolio): the frontend runs in the browser (Blazor WebAssembly), and is published on GitHub Pages as a demo that needs no API. There it uses the rules from Core in the browser, with demo accounts, and the data is gone when the page is reloaded. With Docker Compose it uses the API as before.
Architecture review (module 3): the system is mapped in Mermaid diagrams, its weaknesses are reviewed in the README, and one improvement is made: the secrets are moved out of the repository, and the API refuses to start without a valid JWT key (see [the ADR](adr.md)).
Delivered as a GitHub repo with tests and a README.

## 2 Requirements
Main flow (assignment 3):
A user creates an account, chooses to be a librarian or library user, and logs in.

Frontend: the main flow can be done in the browser (Register, Log in, Books, My loans, Log out)  ✔ BooksPage_TwoFromApi_ShowsBoth, BooksPage_AddBook_SendsItToTheApi, BooksPage_ClickLoan_SendsItToTheApi, BooksPage_ClickDelete_SendsItToTheApi, BooksPage_DeleteRejected_ShowsMessage, BooksPage_AddAfterRejectedDelete_ClearsMessage, BooksPage_NotLoggedIn_GoesToLogin, BooksPage_TokenExpired_GoesToLogin, BooksPage_LibraryUser_HidesAddAndDelete, BooksPage_Librarian_HidesLoan, BooksPage_LoanedBook_ShowsLoaned, LoansPage_TwoLoans_ShowsBoth, LoansPage_ClickReturn_SendsItToTheApi, LoansPage_NotLoggedIn_GoesToLogin, LoansPage_ReturnRejected_ShowsMessage, LoansPage_LoadRejected_ShowsMessage, LoansPage_TokenExpired_GoesToLogin, LoginPage_WrongPassword_ShowsError, LoginPage_ValidLogin_GoesToBooks, RegisterPage_UsernameTaken_ShowsError, RegisterPage_NewUser_GoesToLogin, LogoutPage_LoggedIn_ForgetsTokenAndGoesToLogin, LoanBook_Forbidden_ThrowsWithMessage
- The frontend calls the API from the browser   ✔ Preflight_FromTheFrontend_AllowsTheOrigin
- The pages stay under the base href (/BookKeeper/ on GitHub Pages)   ✔ LoginPage_ValidLogin_GoesToBooks, RegisterPage_NewUser_GoesToLogin, LogoutPage_LoggedIn_ForgetsTokenAndGoesToLogin, BooksPage_NotLoggedIn_GoesToLogin, BooksPage_TokenExpired_GoesToLogin, LoansPage_NotLoggedIn_GoesToLogin, LoansPage_TokenExpired_GoesToLogin

Live demo:
- Register and log in without the API, with the same rules   ✔ RegisterAsync_NewUser_ReturnsTrue, LoginAsync_RegisteredUser_SetsTokenAndRole, LoginAsync_WrongPassword_ReturnsFalse, RegisterAsync_NewUser_StoresOnlyTheHash, RegisterAsync_TakenUsername_ReturnsFalse, RegisterAsync_SecondLibrarian_ReturnsFalse
- The books without the API, with the rules from BookService   ✔ GetBooksAsync_Librarian_ReturnsEveryBook, GetBooksAsync_LibraryUser_ReturnsOnlyAvailable, AddBookAsync_NewBook_IsInTheLibrary, LoanBookAsync_AvailableBook_IsInTheLoans, ReturnBookAsync_OwnLoan_IsNoLongerLoaned, DeleteBookAsync_AvailableBook_IsRemoved, DeleteBookAsync_LoanedBook_ThrowsConflictWithMessage
- The demo starts with two accounts and five books   ✔ Fill_DemoAccount_CanLogIn, Fill_Books_OneIsLoanedByTheReader
- Only the demo shows how to log in   ✔ DemoBanner_DemoOn_ShowsTheAccounts, DemoBanner_DemoOff_ShowsNothing
- The demo logs in with one click, as librarian or reader   ✔ DemoBanner_LogInAsLibrarian_LogsInAndGoesToBooks, DemoBanner_LogInAsReader_LogsInAndGoesToBooks, DemoBanner_LoggedIn_ShowsNoLoginButtons
- The menu shows only the links the user can use   ✔ MainLayout_LoggedOut_ShowsLogInAndRegister, MainLayout_Librarian_ShowsBooksAndLogOut, MainLayout_LibraryUser_ShowsBooksLoansAndLogOut
- The demo is published on GitHub Pages   ✔ smoke-test in .github/workflows/pages.yml

If librarian:
Adds a book, sees it in the list, deletes it.

If library user:
Sees an available book in the list, loans it, sees a list of their loans, returns it.

Core (MUST):
- Add a book               ✔ AddBook_ValidBook_AddsBookToLibrary, PostBooks_ValidBook_ReturnsCreatedBook
- List the books           ✔ GetBooks_AfterBookAdded_ReturnsOkWithList
- List available books     ✔ GetAvailableBooks_OneIsLoaned_ReturnsOnlyTheOther
- List own loans           ✔ GetLoans_TwoUsers_ReturnsOnlyOwn, GetBooksLoans_TwoUsers_ReturnsOnlyOwn
- Loan a book              ✔ LoanBook_ExistingBook_BecomesLoaned, LoanBook_ExistingBook_SetsLoanedByUserId, PatchBooksLoan_ExistingBook_ReturnsNoContent
- Return a book            ✔ ReturnBook_ExistingLoanedBook_BecomesNotLoaned, ReturnBook_LoanedBook_RemovesItFromGetLoans, PatchBooksReturn_LoanedBook_ReturnsNoContent
- Delete a book            ✔ DeleteBook_ExistingBook_RemovesBookFromLibrary, DeleteBooks_ExistingBook_ReturnsNoContent
- REST API                 ✔ BooksApiTests and AuthApiTests (every line in api.md)

Users and login (assignment 3):
- Register a user                        ✔ PostAuthRegister_NewUser_ReturnsCreated
- A username can only be used once       ✔ PostAuthRegister_TakenUsername_ReturnsConflict
- The password is stored as a hash       ✔ PostAuthRegister_NewUser_StoresOnlyHash
- Log in and get a JWT                   ✔ PostAuthLogin_ValidCredentials_ReturnsToken
- A wrong password gives no token        ✔ PostAuthLogin_WrongPassword_ReturnsUnauthorized
- The token identifies the user          ✔ GetAuthMe_WithToken_ReturnsUsername
- No valid token gives 401               ✔ GetBooks_WithoutToken_ReturnsUnauthorized

Rules:
- Can't loan a book that's already loaned out   ✔ LoanBook_AlreadyLoaned_ThrowsException, PatchBooksLoan_AlreadyLoaned_ReturnsConflict
- Can't return a book that hasn't been loaned   ✔ ReturnBook_NotLoanedBook_ThrowsException, PatchBooksReturn_NotLoaned_ReturnsConflict
- Can't delete a loaned out book (assignment 3) ✔ DeleteBook_AlreadyLoaned_ThrowsInvalidOperationException, DeleteBooks_LoanedBook_ReturnsConflict

Role rules (assignment 3):
- The role is Librarian or LibraryUser                ✔ PostAuthRegister_InvalidRole_ReturnsBadRequest
- Only one librarian can be created                   ✔ PostAuthRegister_SecondLibrarian_ReturnsConflict
- Only the librarian can add or delete books          ✔ PostBooks_NotLibrarian_ReturnsForbidden, DeleteBooks_NotLibrarian_ReturnsForbidden
- Only library users can loan, return and see loans   ✔ PatchBooksLoan_NotLibraryUser_ReturnsForbidden, PatchBooksReturn_NotLibraryUser_ReturnsForbidden, GetBooksLoans_NotLibraryUser_ReturnsForbidden
- The librarian sees every book                       ✔ GetBooks_Librarian_ShowsLoanedBooks
- A library user only sees available books            ✔ GetBooks_LibraryUser_DoesNotShowLoanedBooks

Ownership rules (assignment 3):
- A user only sees their own loans         ✔ GetLoans_TwoUsers_ReturnsOnlyOwn, GetBooksLoans_TwoUsers_ReturnsOnlyOwn
- A user can't return another user's loan  ✔ ReturnBook_OtherUsersLoan_ThrowsUnauthorizedAccessException, PatchBooksReturn_LoanedByOtherUser_ReturnsForbidden

Architecture review (module 3):
- The API does not start without a valid JWT key   ✔ Startup_WithoutJwtKey_Fails
- No secrets in the repository                      (manual check, see §5)

## 3 Flow
[The main flow](diagrams/main-flow.md)

A user registers with a role and logs in. A librarian sees all books and adds or deletes one. A library user sees the available books, loans one, sees their loans and returns it.

## 4 Interface
```
BookService
- IReadOnlyList<Book> GetBooks()                   -> all books
- IReadOnlyList<Book> GetAvailableBooks()          -> books that are not loaned (LoanedByUserId is empty)
- Book AddBook(string title, string author)        -> new book, not loaned
- void LoanBook(Guid id, Guid userId)              -> book is loaned by the user (LoanedByUserId = userId)
                                                      already loaned: InvalidOperationException
- IReadOnlyList<Book> GetLoans(Guid userId)        -> the books the user has loaned
- void ReturnBook(Guid id, Guid userId)            -> book is available (LoanedByUserId is empty)
                                                      not loaned: InvalidOperationException
                                                      another user's loan: UnauthorizedAccessException
- void DeleteBook(Guid id)                         -> book is removed
                                                      book is loaned: InvalidOperationException
  Unknown id in loan, return and delete: InvalidOperationException

AuthService
- User Register(string username, string password, string role) -> new user, with the password hashed by BCrypt
                                                      username taken or a librarian exists: InvalidOperationException
                                                      unknown role: ArgumentException
- string Login(string username, string password)   -> JWT with the user id (sub), the username and the role
                                                      wrong username or password: UnauthorizedAccessException

Book: Id (Guid), Title (string), Author (string), LoanedByUserId (Guid?, empty when the book is available), IsLoaned (bool, true when LoanedByUserId has a value)
Example: 3f2c..., "The Great Gatsby", "F. Scott Fitzgerald", 2a6f..., true

User: Id (Guid), Username (string, unique), PasswordHash (string), Role (Librarian or LibraryUser)
```

Dependencies:
- BookService depends only on IBookRepository. EfBookRepository (BookKeeper.Infrastructure) stores the books in PostgreSQL and is used by the API. FakeBookRepository (BookKeeper.Core) keeps them in memory and is used by the tests.
- AuthService depends on IUserRepository and JwtOptions. EfUserRepository stores the users in PostgreSQL and is used by the API. FakeUserRepository keeps them in memory and is used by the API tests.
- The JWT settings come from JwtOptions (Jwt:Key, Jwt:Issuer, Jwt:Audience), which AuthService and the token check in Program.cs both read. Jwt:Key is not in appsettings.json: Docker Compose sets it from .env (Jwt__Key), dotnet run reads it from user-secrets, and the tests set it in BookKeeperFactory. The API stops at startup if the key is missing or shorter than 32 characters.
- The tables in PostgreSQL: [data diagram](diagrams/data.md). The whole system: [architecture diagram](diagrams/architecture.md).

## 5 Test list
- [x] A new book can be added
- [x] A book can be marked as loaned
- [x] An already loaned book cannot be loaned
- [x] A book can be marked as returned/made available
- [x] A book cannot be returned if it wasn't already loaned
- [x] A book can be deleted
- [x] A loan registers loanee
- [x] A loaned book can't be deleted
- [x] List only your own loans
- [x] The list of available books won't show loaned books
- [x] User can't return other's loans
- [x] A returned book is no longer in the user's loan
- [x] A user can register, and only the hash of the password is stored
- [x] A user can log in and gets a token. A wrong password gives 401
- [x] Only known roles, and only one librarian
- [x] The book endpoints give 401 without a token, and 403 with the wrong role
- [x] The librarian sees every book, and a library user only the available ones

Manual checks (assignment 3, against the API in Docker Compose with BookKeeper.Api.http):
- [x] The whole flow works against PostgreSQL: register, log in, send the token, add a book, loan it, see it in my loans, return it
- [x] A second library user does not see the loan, and gets 403 when returning it
- [x] In pgAdmin: Users has only the hash in PasswordHash. While the book is loaned, LoanedByUserId in Books is the user's id. After the return it is NULL

Frontend:
- [x] Books page shows the list from the API
- [x] Books page sends a new book to the API
- [x] Books page sends a loan for one book
- [x] Books page sends a delete for one book
- [x] Books page shows the error message from the API
- [x] Loans page shows the user's own loans
- [x] Loans page sends a return for one book
- [x] Login page shows an error for a wrong password
- [x] Books page sends a logged-out user to the login page
- [x] Loans page sends a logged-out user to the login page
- [x] Books client gives a message when the API answers 403 without one
- [x] Loans page shows the error message from the API
- [x] Loans page shows a message when the API rejects the list
- [x] Books page sends the user to the login page when the token has expired
- [x] Loans page sends the user to the login page when the token has expired
- [x] Books page clears the error message when the next action works
- [x] Login page sends the user to the books page after logging in
- [x] Register page shows an error when the username is taken
- [x] Register page sends a new user to the login page
- [x] Logout page forgets the token and goes to the login page
- [x] Books page hides add and delete for a library user
- [x] Books page hides loan for the librarian
- [x] Books page marks loaned books

Live demo:
- [x] The browser may call the API from the frontend's address (CORS)
- [x] The pages send the user to an address under the base href
- [x] The demo registers and logs in with the same rules as the API
- [x] The demo lists, adds, loans, returns and deletes books with BookService
- [x] The demo starts with a librarian, a library user and five books, one of them loaned
- [x] The banner with the demo accounts is shown only in the demo
- [x] The buttons in the banner log in as librarian or reader, and are gone when logged in
- [x] The menu shows only the links for who is logged in
- [ ] Phone: the demo is easy to use, with the buttons in the banner, and the menu as buttons of the same width under the name
- [ ] Logged out: the shelf has only the name, and the start page has Log in and Register once, under a heading that says what the site is for
- [x] The start page: Log in and Register for a visitor, and the way to the books for a user who is logged in (HomeTests)
- [x] The smoke test finds the demo on GitHub Pages, with the base href and Demo set

Manual checks (live demo, on https://bj0594.github.io/BookKeeper/):
- [ ] As librarian / demo: add a book, delete it, and try to delete The Hobbit (shows the error message)
- [ ] As reader / demo: The Hobbit is under My loans. Return it, loan another book, and see it there
- [ ] Reloading the page starts the demo over
- [ ] With Docker Compose on http://localhost:5100, the browser calls the API (F12, Network: localhost:8080), and the console shows no CORS error

Manual checks (frontend, in the browser with Docker Compose on http://localhost:5100):
- [x] The main flow works in the browser, as Librarian and as LibraryUser (one in a private window)
- [x] Deleting a loaned book shows the API's error message
- [x] Log out sends the user to the login page, and Books then asks for a login

Architecture review (module 3):
- [x] The API refuses to start without a valid JWT key

Manual checks (architecture review):
- [x] docker compose up stops with a message when .env is missing
- [x] A token signed with the old key gives 401
- [x] appsettings.json and docker-compose.yaml contain no secrets

Later questions:
- [x] Can a user loan several books?
- [x] Can the library add multiple copies of the same book?


## 6 Questions, assumptions and decisions
- Clarified: The repo will be used for the coming assignments
- Assumption: "4–5 tests" in the grading means domain tests only (part 2 of the assignment asks for 4–5 tests for the domain logic)
- Decision: 6 domain tests instead of 4–5 in assignment 1, because each of the two rules has its own test. Assignment 3 added 6 more for the new rules
- Decision: Returning a book that is not loaned gives an error (InvalidOperationException)
- Decision: Loaning several copies of the same book is not essential to the MVP. It might be added later
- Clarified: The instructor requires IBookRepository and FakeBookRepository before assignment 2, added as a refactor
- Decision: No handling of storage failure. If the database is down, the API returns 500, and `/health` reports `Unhealthy`

- Decision (assignment 2): EF Core with PostgreSQL, in its own project (BookKeeper.Infrastructure), so BookKeeper.Core does not know about the database
- Decision (assignment 2): BookService calls IBookRepository.Update after loan and return, so the change is saved in the database
- Decision (assignment 2): The API runs the migrations when it starts in Docker Compose (`Database__MigrateOnStartup`), so the tables are created without manual steps
- Decision (assignment 2): The health check also checks the database connection, so `/health` is `Unhealthy` when the API cannot reach PostgreSQL
- Decision (assignment 2): Traefik is the ingress. It routes all traffic on port 80 to the API
- Clarified (assignment 2): The Dockerfile is in BookKeeper.Api/, and docker-compose.yaml is in the repository root, as in the instructor's example solution
- Decision (assignment 2): The database and pgAdmin passwords were in docker-compose.yaml, only for local development. They were moved to .env in the architecture review

- Clarified (assignment 3): Only the assignment text applies. The grading criteria at the bottom of the assignment, the guide and the deadline are not taken into account
- Decision (assignment 3): Two roles, Librarian and LibraryUser. The role is chosen at registration, and only one librarian can be created, because the system is a single library
- Decision (assignment 3): How part 2 fits loans: the books belong to the library, so only the librarian creates and deletes them. What belongs to a user is the loan. Creating your own data is loaning a book, changing it is returning it, and a loan is deleted by returning it
- Decision (assignment 3): A book stores the id of the user who loaned it (LoanedByUserId), and IsLoaned is computed from it. There is no separate loan type, because the flow only needs to know which user has each book
- Decision (assignment 3): Another user's loan gives 403 Forbidden, because the book exists and the user can see it in the list
- Decision (assignment 3): The token is created in AuthService (CreateToken), not in a separate JwtService. Login and the token it returns are one step, so they stay in one class. It uses the same Jwt settings as the token check in Program.cs
- Decision (assignment 3): The JWT secret was in appsettings.json (the assignment asked for it)
- Decision (assignment 3): Scalar stays as the API reference, also for the token (already used in the project)
- Decision (assignment 3): Docker stays as it is, and no CI (not part of this assignment)
- Decision (frontend): Blazor Web App with Interactive Server, added after the API was complete. The server calls the API, so the API needs no CORS, and the frontend never touches the database. Replaced by WebAssembly for the live demo (below)
- Decision (frontend): The pages only know IBooksClient and IAuthClient, so the tests use fakes and need no API
- Decision (frontend): The pages show only the buttons the user's role may use. The API still checks the role, so a wrong role gives 403 anyway
- Decision (frontend): The frontend runs in Docker Compose on port 5100. It does not go through Traefik
- Limitation (frontend): The token is kept only while the tab is open. Reloading the page or an expired token (one hour) logs the user out
- Decision (frontend): The menu shows only the links the user can use: only the name when logged out (the start page and the login page have Log in and Register), Books and Log out for the librarian, and My loans too for a library user. It reads TokenStore, and is drawn again at each address (this replaces the limitation that the menu showed every link to everyone)
- Decision (live demo): The frontend runs in the browser (Blazor WebAssembly), so it can be published on GitHub Pages, which only serves files. In Docker Compose, nginx serves the same files, and the browser calls the API on http://localhost:8080/ (ApiBaseUrl in wwwroot/appsettings.json). The API allows the frontend's addresses (Cors:Origins in appsettings.json)
- Decision (live demo): On GitHub Pages there is no API, so pages.yml writes "Demo": true to appsettings.json. Then Program.cs gives the pages DemoBooksClient and DemoAuthClient instead of the API clients. They use BookService and the fake repositories from Core in the browser, so the rules are the same as in the API, and the pages don't know the difference
- Decision (live demo): The demo starts with two accounts (librarian and reader, password demo) and five books, one loaned by the reader (DemoData). A banner shows the accounts, only in the demo
- Decision (live demo): There is no JWT in the demo. The token in TokenStore is the user id, and the password is stored as SHA-256 (the users only live in the tab, and BCrypt is too slow in the browser)
- Decision (live demo): The pages navigate without a slash first ("login", not "/login"), so the address stays under the base href (/BookKeeper/ on GitHub Pages)
- Limitation (live demo): Everything is in memory in the browser tab. Reloading the page starts the demo over, and two tabs are two separate libraries
- Limitation (live demo): Only the error a page can reach in the demo is turned into a message: deleting a loaned book. Loaning a loaned book or returning another user's loan can't happen there, because the pages only show available books and the user's own loans

- Limitation: An unknown id gives 409 Conflict on loan, return and delete (no separate unknown id handling in the MVP, because the user picks a book from the list)
- Limitation: An empty title or author is accepted
- Limitation (assignment 3): Users registered before the AddUserRole migration have an empty role, and can't use the book endpoints. `docker compose down -v` starts with an empty database
- Decision (architecture review): All diagrams are Mermaid in Documentation/diagrams/, so GitHub draws them and they change in the same commit as the code. The Excalidraw flow is redrawn as main-flow.md
- Decision (architecture review): The JWT key and the database and pgAdmin passwords are read from environment variables: .env with Docker Compose, user-secrets with dotnet run. A new key replaces the one in the git history, and the API stops at startup without a valid key. See [the ADR](adr.md)
