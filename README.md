# System zgłoszeń dla akademika

Aplikacja internetowa do obsługi zgłoszeń awarii i usterek w akademiku. Projekt zaliczeniowy z przedmiotu *Bazy danych w aplikacjach internetowych* (docelowa ocena: 4.5).

## 1. Opis systemu

### Cel

System umożliwia mieszkańcom akademika zgłaszanie awarii (hydraulika, elektryka, internet, meble itd.), a administracji – przypisywanie zgłoszeń pracownikom, śledzenie postępu prac i tworzenie raportów.

### Użytkownicy i role

Użytkownicy logują się adresem e-mail i hasłem (strona `/login`). API zwraca token JWT, który frontend dołącza do każdego żądania w nagłówku `Authorization: Bearer <token>`. Uprawnienia wynikające z roli są **egzekwowane w API** (atrybuty `[Authorize]` na kontrolerach oraz reguły własności zgłoszeń w `TicketService`); interfejs dodatkowo ukrywa akcje, które dla danej roli zakończyłyby się błędem 403.

| Rola | Co może zrobić |
|------|----------------|
| Mieszkaniec (`Resident`) | Widzi własne zgłoszenia, dodaje nowe zgłoszenia (pokój jest brany z jego profilu), edytuje własne zgłoszenie dopóki ma status New, komentuje własne zgłoszenia, zamyka własne zgłoszenie ze statusem Resolved. |
| Pracownik (`Staff`) | Widzi zgłoszenia przypisane do siebie („Moje zadania”), rozpoczyna realizację, oznacza zgłoszenie jako rozwiązane, komentuje przypisane zgłoszenia. |
| Administrator (`Admin`) | Widzi wszystkie zgłoszenia, dodaje zgłoszenia w imieniu mieszkańca, przypisuje pracownika (ręcznie lub automatycznie), odrzuca, edytuje, usuwa (status New/Rejected) i zamyka zgłoszenia, przegląda raporty, zarządza słownikami (budynki, kategorie) i listą użytkowników. |

### Logowanie i konta demonstracyjne

Wszystkie konta z danych testowych mają to samo hasło demonstracyjne: **`Haslo123!`** (to aplikacja studencka, hasło jest celowo jawne). Na stronie logowania znajduje się lista kont – kliknięcie adresu e-mail wypełnia formularz.

| E-mail | Rola | Hasło |
|--------|------|-------|
| anna.kowalska@uken-akademik.pl | Administrator | `Haslo123!` |
| piotr.nowak@uken-akademik.pl | Pracownik | `Haslo123!` |
| marek.wisniewski@uken-akademik.pl | Pracownik | `Haslo123!` |
| ewa.zielinska@uken-akademik.pl | Pracownik | `Haslo123!` |
| jakub.lewandowski@uken-akademik.pl | Mieszkaniec | `Haslo123!` |
| katarzyna.wojcik@uken-akademik.pl | Mieszkaniec | `Haslo123!` |
| michal.kaminski@uken-akademik.pl | Mieszkaniec | `Haslo123!` |
| natalia.dabrowska@uken-akademik.pl | Mieszkaniec | `Haslo123!` |
| tomasz.szymanski@uken-akademik.pl | Mieszkaniec | `Haslo123!` |

Hasła są przechowywane jako hash (`PasswordHasher` z ASP.NET Core Identity) w kolumnie `Users.PasswordHash`. Błędny e-mail i błędne hasło dają tę samą odpowiedź 401 („Nieprawidłowy e-mail lub hasło”), żeby nie ujawniać, które konta istnieją.

Frontend zapisuje sesję (token, czas wygaśnięcia, dane użytkownika) w `localStorage`. Po odświeżeniu strony token jest weryfikowany przez `GET /api/auth/me`; wygasły lub nieprawidłowy token jest odrzucany, a użytkownik wraca na stronę logowania z komunikatem „Sesja wygasła – zaloguj się ponownie”. Wylogowanie („Wyloguj” w nagłówku) usuwa sesję.

### Uprawnienia – akcje i role

„własne” = zgłoszenia, których autorem jest zalogowany mieszkaniec; „przypisane” = zgłoszenia przypisane do zalogowanego pracownika. Niedozwolona akcja zwraca 403, brak tokenu – 401.

| Akcja | Mieszkaniec | Pracownik | Administrator |
|-------|:-----------:|:---------:|:-------------:|
| Logowanie, `GET /api/auth/me` | tak | tak | tak |
| Lista i szczegóły zgłoszeń | własne | przypisane | wszystkie |
| Utworzenie zgłoszenia | tak (jako on sam) | nie | tak (w imieniu mieszkańca, `reporterId`) |
| Edycja zgłoszenia | własne, tylko status New | nie | status inny niż Closed/Rejected |
| Usunięcie zgłoszenia (New/Rejected) | nie | nie | tak |
| Przypisanie pracownika | nie | nie | tak |
| Rozpoczęcie realizacji / rozwiązanie | nie | przypisane | tak |
| Odrzucenie zgłoszenia | nie | nie | tak |
| Zamknięcie zgłoszenia (Resolved) | własne | nie | tak |
| Komentarze (odczyt, dodanie; nie do Closed) | własne | przypisane | wszystkie |
| Budynki i kategorie – odczyt | tak | tak | tak |
| Budynki i kategorie – dodawanie | nie | nie | tak |
| Lista użytkowników, raporty | nie | nie | tak |

### Główne funkcjonalności

- zgłoszenia z kategorią, priorytetem (Low / Medium / Urgent), budynkiem i pokojem;
- lista zgłoszeń z filtrami (status, priorytet, budynek, kategoria) i wyszukiwaniem tekstowym;
- szczegóły zgłoszenia: komentarze oraz historia zmian statusu;
- przypisywanie pracownika (ręczne albo automatyczne – do najmniej obciążonego);
- edycja i usuwanie zgłoszeń, walidacja danych i czytelne komunikaty błędów;
- raport zbiorczy (według statusu, budynku, kategorii ze średnim czasem realizacji i pracowników);
- raport miesięczny (zgłoszone i rozwiązane w miesiącu, średni czas realizacji, odsetek zgłoszeń pilnych) oraz macierz budynek × kategoria;
- logowanie (JWT), role z uprawnieniami egzekwowanymi w API, jednolite komunikaty błędów po polsku i logi aplikacji (Serilog);
- słowniki: dodawanie budynków i kategorii.

### Proces zgłoszenia

```
New -> Assigned -> InProgress -> Resolved -> Closed
 \        \
  +--------+--> Rejected
```

| Krok | Przejście | Wykonuje |
|------|-----------|----------|
| Zgłoszenie | → New | Mieszkaniec (lub administrator w jego imieniu) |
| Przypisanie | New → Assigned | Administrator (`sp_AssignTicket`) |
| Rozpoczęcie prac | Assigned → InProgress | Przypisany pracownik |
| Rozwiązanie | InProgress → Resolved | Przypisany pracownik |
| Zamknięcie | Resolved → Closed | Administrator lub zgłaszający mieszkaniec (`sp_CloseTicket`) |
| Odrzucenie | New / Assigned → Rejected | Administrator |

Wszystkie inne przejścia są odrzucane przez API kodem 409.

## 2. Technologie

- ASP.NET Core 10 Web API (C#, kontrolery), Entity Framework Core (SQL Server, migracje code-first)
- SQL Server 2022 uruchamiany w Dockerze (tylko baza danych)
- React + TypeScript (Vite, React Router), zwykły CSS
- xUnit + EF Core InMemory (testy jednostkowe)
- Uwierzytelnianie JWT (`Microsoft.AspNetCore.Authentication.JwtBearer`), hashowanie haseł `PasswordHasher`
- Serilog – logi na konsolę i do plików
- Swagger (Swashbuckle) – dokumentacja API z możliwością autoryzacji tokenem

## 3. Struktura repozytorium

```
.
├── docker-compose.yml            # SQL Server 2022
├── backend/
│   ├── DormTickets.sln
│   ├── DormTickets.Api/
│   │   ├── Controllers/          # Auth, Tickets, Buildings, Categories, Users, Reports
│   │   ├── Services/             # logika biznesowa, wywołania procedur
│   │   │   └── Auth/             # logowanie, generowanie JWT, bieżący użytkownik
│   │   ├── Entities/             # encje i enumy
│   │   ├── Data/                 # AppDbContext, Configurations/, Seed/
│   │   ├── Dtos/                 # DTO i walidacja (DataAnnotations)
│   │   ├── Middleware/           # GlobalExceptionHandler, ProblemResponse, ApiValidation (ProblemDetails)
│   │   ├── Migrations/           # InitialCreate, AddDatabaseObjects, AddUserPasswordHash
│   │   └── logs/                 # pliki logów (tworzone przy uruchomieniu, poza repozytorium)
│   └── DormTickets.Tests/        # testy xUnit
├── frontend/                     # aplikacja React (Vite)
│   └── src/ (api, components, context, hooks, pages)
└── docs/
    ├── erd.mmd                   # źródło diagramu ERD (Mermaid)
    └── screenshots/              # zrzuty ekranu
```

## 4. Model danych

Diagram ERD (to samo źródło znajduje się w pliku [`docs/erd.mmd`](docs/erd.mmd)):

```mermaid
erDiagram
    Buildings ||--o{ Rooms : "ma pokoje"
    Rooms |o--o{ Users : "zamieszkuje"
    Rooms ||--o{ Tickets : "dotyczy pokoju"
    Categories ||--o{ Tickets : "klasyfikuje"
    Users ||--o{ Tickets : "zgłasza (ReporterId)"
    Users |o--o{ Tickets : "realizuje (AssigneeId)"
    Tickets ||--o{ TicketComments : "ma komentarze"
    Users ||--o{ TicketComments : "pisze (AuthorId)"
    Tickets ||--o{ TicketStatusHistory : "ma historię statusów"

    Buildings {
        int Id PK
        nvarchar100 Name UK
        nvarchar200 Address
    }
    Rooms {
        int Id PK
        int BuildingId FK
        nvarchar10 Number "UK razem z BuildingId"
        int Floor "CHECK 0..30"
    }
    Users {
        int Id PK
        nvarchar50 FirstName
        nvarchar50 LastName
        nvarchar100 Email UK
        nvarchar200 PasswordHash "hash hasła"
        nvarchar20 Role "Resident, Staff, Admin"
        int RoomId FK "nullable"
    }
    Categories {
        int Id PK
        nvarchar50 Name UK
    }
    Tickets {
        int Id PK
        nvarchar150 Title
        nvarchar2000 Description
        int CategoryId FK
        int RoomId FK
        int ReporterId FK
        int AssigneeId FK "nullable"
        nvarchar20 Priority "Low, Medium, Urgent"
        nvarchar20 Status
        datetime2 CreatedAt
        datetime2 AssignedAt "nullable"
        datetime2 ResolvedAt "nullable"
        datetime2 ClosedAt "nullable"
    }
    TicketComments {
        int Id PK
        int TicketId FK
        int AuthorId FK
        nvarchar1000 Content
        datetime2 CreatedAt
    }
    TicketStatusHistory {
        int Id PK
        int TicketId FK
        nvarchar20 OldStatus "nullable"
        nvarchar20 NewStatus
        datetime2 ChangedAt
    }
```

### Relacje

- `Buildings` 1 : N `Rooms` (`Rooms.BuildingId`)
- `Rooms` 1 : N `Users` (`Users.RoomId`, opcjonalna – wymagana tylko dla mieszkańców)
- `Rooms` 1 : N `Tickets` (`Tickets.RoomId`)
- `Categories` 1 : N `Tickets` (`Tickets.CategoryId`)
- `Users` 1 : N `Tickets` jako zgłaszający (`Tickets.ReporterId`, wymagane) oraz jako realizujący (`Tickets.AssigneeId`, opcjonalne)
- `Tickets` 1 : N `TicketComments`; `Users` 1 : N `TicketComments` (`AuthorId`)
- `Tickets` 1 : N `TicketStatusHistory`

### Ograniczenia

- Klucze główne: `Id` (IDENTITY) w każdej tabeli.
- Indeksy unikalne: `Buildings.Name`, `Categories.Name`, `Users.Email`, `Rooms(BuildingId, Number)`.
- Ograniczenia CHECK:
  - `CK_Rooms_Floor` – piętro w zakresie 0–30;
  - `CK_Users_ResidentHasRoom` – mieszkaniec musi mieć przypisany pokój;
  - `CK_Tickets_ResolvedAfterCreated` – `ResolvedAt` nie może być wcześniejsze niż `CreatedAt`.
- Zachowanie przy usuwaniu: wszystkie klucze obce mają `RESTRICT` (`NO ACTION`), z wyjątkiem `TicketComments.TicketId` i `TicketStatusHistory.TicketId`, które usuwają się kaskadowo wraz ze zgłoszeniem.
- Wartości domyślne: `CreatedAt` / `ChangedAt` = `SYSUTCDATETIME()`. Statusy, priorytety i role są przechowywane jako tekst.
- `Users.PasswordHash` – hash hasła (wymagane); dodane migracją `AddUserPasswordHash`.
- Dodatkowe indeksy na `Tickets`: `Status`, `(AssigneeId, Status)`, `CategoryId`, `RoomId`.

## 5. Obiekty bazy danych

Obiekty są tworzone w migracji `Migrations/*_AddDatabaseObjects.cs` (`migrationBuilder.Sql`), więc powstają automatycznie przy `dotnet ef database update`.

| Nazwa | Typ | Przeznaczenie | Użycie w aplikacji |
|-------|-----|---------------|--------------------|
| `sp_AssignTicket(@TicketId, @StaffId = NULL)` | procedura | W transakcji sprawdza, że zgłoszenie ma status New, ustawia `AssigneeId`, status Assigned i `AssignedAt`. Gdy `@StaffId` jest NULL, wybiera pracownika z najmniejszą liczbą zgłoszeń Assigned/InProgress. | `POST /api/tickets/{id}/assign` → `TicketService.AssignAsync` → `SqlTicketProcedures` |
| `sp_CloseTicket(@TicketId)` | procedura | W transakcji sprawdza, że zgłoszenie ma status Resolved, ustawia status Closed i `ClosedAt`. | `POST /api/tickets/{id}/close` → `TicketService.CloseAsync` → `SqlTicketProcedures` |
| `fn_AvgResolutionHours(@CategoryId)` | funkcja skalarna | Średni czas realizacji (w godzinach, `DECIMAL(10,2)`) zgłoszeń z ustawionym `ResolvedAt`; przy NULL liczy dla wszystkich kategorii. | `GET /api/reports/summary` (pole `AvgResolutionHours` w sekcji kategorii) przez `AppDbContext.AvgResolutionHours` w `ReportService` |
| `trg_Tickets_StatusHistory` | trigger AFTER INSERT, UPDATE na `Tickets` | Przy dodaniu zgłoszenia i każdej zmianie statusu zapisuje wiersz w `TicketStatusHistory` (stary i nowy status, czas). | Automatycznie; historia widoczna w `GET /api/tickets/{id}` i na stronie szczegółów |
| `vw_TicketReport` | widok | Łączy `Tickets`, `Rooms`, `Buildings`, `Categories` i `Users` (zgłaszający, pracownik); zawiera czas realizacji w godzinach. | `GET /api/reports/summary`, `GET /api/reports/tickets` (`ReportService`), strona „Raport” |

Migracja dodatkowo wpisuje do historii początkowy status zgłoszeń z danych testowych (powstały przed triggerem).

### Kody błędów procedur i mapowanie na HTTP

Procedury zgłaszają błędy przez `THROW`, a `GlobalExceptionHandler` zamienia je na odpowiedź `ProblemDetails`:

| Kod SQL | Znaczenie | Procedura | HTTP |
|---------|-----------|-----------|------|
| 50001 | Zgłoszenie nie istnieje | obie | 404 Not Found |
| 50002 | Przypisać można tylko zgłoszenie ze statusem New | `sp_AssignTicket` | 409 Conflict |
| 50003 | Wskazany użytkownik nie jest pracownikiem | `sp_AssignTicket` | 400 Bad Request |
| 50004 | Brak dostępnych pracowników | `sp_AssignTicket` | 409 Conflict |
| 50005 | Zamknąć można tylko zgłoszenie ze statusem Resolved | `sp_CloseTicket` | 409 Conflict |

Pozostałe wyjątki aplikacyjne i format odpowiedzi opisuje sekcja „Obsługa błędów” (7.2).

## 6. Uruchomienie

### Wymagania

- Docker Desktop
- .NET 10 SDK
- Node.js 20+
- narzędzie EF Core: `dotnet tool install --global dotnet-ef`

### Kroki

1. Uruchom bazę danych (z korzenia repozytorium) i poczekaj na stan `healthy` (sprawdzisz poleceniem `docker compose ps`):

   ```bash
   docker compose up -d
   ```

2. Przywróć pakiety NuGet i utwórz bazę: tabele, dane testowe, procedury, funkcję, trigger i widok (to także hasła kont demo):

   ```bash
   cd backend
   dotnet restore
   dotnet ef database update --project DormTickets.Api
   ```

   **Uwaga (aktualizacja z wersji 4.0):** doszła migracja `AddUserPasswordHash` (kolumna `Users.PasswordHash` i hasło demo `Haslo123!` dla kont z danych testowych). Po pobraniu nowego kodu trzeba ponownie wykonać `dotnet restore` oraz `dotnet ef database update --project DormTickets.Api`; bez tego logowanie nie zadziała.

3. Uruchom API (http://localhost:5080, Swagger: http://localhost:5080/swagger):

   ```bash
   dotnet run --project DormTickets.Api
   ```

4. W drugim terminalu uruchom frontend (http://localhost:5173; żądania `/api` są przekazywane do API przez proxy Vite):

   ```bash
   cd frontend
   npm install
   npm run dev
   ```

### Konfiguracja JWT

Sekcja `Jwt` w `backend/DormTickets.Api/appsettings.json` zawiera `Issuer`, `Audience` i `ExpiresMinutes` (ważność tokenu: 120 minut). **Klucz podpisu** `Jwt:Key` (min. 32 znaki) nie jest w `appsettings.json`; w środowisku Development jest ustawiony w `backend/DormTickets.Api/appsettings.Development.json` (klucz wyłącznie deweloperski). W innym środowisku należy go podać zmienną środowiskową `Jwt__Key`. Bez klucza aplikacja nie uruchomi się i zgłosi czytelny błąd.

W Swaggerze (http://localhost:5080/swagger, tylko w środowisku Development) wywołaj `POST /api/auth/login`, skopiuj wartość pola `token`, kliknij przycisk **Authorize** i wklej sam token (bez słowa „Bearer”). Od tej chwili Swagger dołącza nagłówek `Authorization: Bearer <token>` do wszystkich żądań.

### Połączenie z bazą

Connection string znajduje się w `backend/DormTickets.Api/appsettings.Development.json`:

```
Server=localhost,1433;Database=DormTickets;User Id=sa;Password=DormTickets!2026;TrustServerCertificate=True
```

Hasło użytkownika `sa` jest ustawione w `docker-compose.yml` (domyślnie `DormTickets!2026`, można je zmienić zmienną środowiskową `MSSQL_SA_PASSWORD`, wtedy trzeba je też zmienić w connection stringu).

### Reset bazy danych

```bash
cd backend
dotnet ef database drop --project DormTickets.Api
dotnet ef database update --project DormTickets.Api
```

### Testy

```bash
cd backend
dotnet test
```

### Logi

Aplikacja używa Serilog (konfiguracja w sekcji `Serilog` w `appsettings.json`). Logi trafiają na konsolę oraz do plików `logs/dormtickets-RRRRMMDD.log` (nowy plik każdego dnia, przechowywane 14 ostatnich). Ścieżka jest względna do katalogu roboczego uruchomionej aplikacji, np. `backend/DormTickets.Api/logs/`; katalog `logs/` jest ignorowany przez git. W Development poziom to Debug, w pozostałych środowiskach Information (biblioteki Microsoft i System: Warning). Co jest logowane:

- każde żądanie HTTP (metoda, ścieżka, kod odpowiedzi, czas, `UserId` z tokenu lub `anonymous`) – `UseSerilogRequestLogging`;
- udane logowania (Information: Id i rola użytkownika) i **nieudane próby logowania** (Warning, z podanym adresem e-mail; hasło nigdy nie jest logowane);
- ważne działania: utworzenie, edycja i usunięcie zgłoszenia, zmiana statusu (stary i nowy status), przypisanie, zamknięcie, dodanie komentarza, dodanie budynku lub kategorii – zawsze z Id użytkownika wykonującego akcję;
- odrzucone żądania (400, 403, 404, 409) jako Warning z kodem i komunikatem;
- nieobsłużone wyjątki (500) jako Error z pełnym śladem stosu.

## 7. API

Bazowy adres: `http://localhost:5080`. Statusy są przekazywane jako tekst (np. `"InProgress"`). Wszystkie endpointy poza `POST /api/auth/login` wymagają nagłówka `Authorization: Bearer <token>`.

### 7.1. Endpointy

| Metoda | Trasa | Wymagana rola | Opis |
|--------|-------|---------------|------|
| POST | `/api/auth/login` | brak (anonimowo) | Logowanie: body `{ "email", "password" }`, odpowiedź `{ token, expiresAt, user }`; błędne dane → 401 |
| GET | `/api/auth/me` | dowolny zalogowany | Dane zalogowanego użytkownika |
| GET | `/api/tickets` | dowolny zalogowany | Lista zgłoszeń (mieszkaniec – własne, pracownik – przypisane, administrator – wszystkie); filtry: `status`, `priority`, `buildingId`, `categoryId`, `assigneeId`, `reporterId`, `search` |
| GET | `/api/tickets/{id}` | dowolny zalogowany (własne / przypisane / admin) | Szczegóły zgłoszenia z komentarzami i historią statusów |
| POST | `/api/tickets` | Resident, Admin | Nowe zgłoszenie (status New). Body: `title`, `description`, `categoryId`, `priority`, `reporterId`. Mieszkaniec pomija `reporterId` (zgłasza jako on sam), administrator musi podać `reporterId` mieszkańca. Pokój pochodzi z profilu mieszkańca |
| PUT | `/api/tickets/{id}` | Resident (własne, New), Admin | Edycja tytułu, opisu, kategorii i priorytetu (administrator: nie dla Closed/Rejected) |
| DELETE | `/api/tickets/{id}` | Admin | Usunięcie zgłoszenia ze statusem New lub Rejected |
| PATCH | `/api/tickets/{id}/status` | Staff (przypisane), Admin | Zmiana statusu na InProgress, Resolved lub Rejected (Rejected tylko administrator) zgodnie z dozwolonymi przejściami |
| POST | `/api/tickets/{id}/assign` | Admin | Przypisanie (`sp_AssignTicket`); bez `staffId` wybierany jest najmniej obciążony pracownik |
| POST | `/api/tickets/{id}/close` | Resident (własne), Admin | Zamknięcie zgłoszenia Resolved (`sp_CloseTicket`) |
| GET | `/api/tickets/{id}/comments` | dowolny zalogowany (własne / przypisane / admin) | Komentarze zgłoszenia |
| POST | `/api/tickets/{id}/comments` | dowolny zalogowany (własne / przypisane / admin) | Dodanie komentarza, body `{ "content" }`; autorem jest zalogowany użytkownik; nie do zgłoszenia Closed |
| GET | `/api/buildings` | dowolny zalogowany | Budynki wraz z pokojami |
| POST | `/api/buildings` | Admin | Dodanie budynku (unikalna nazwa) |
| GET | `/api/categories` | dowolny zalogowany | Kategorie |
| POST | `/api/categories` | Admin | Dodanie kategorii (unikalna nazwa) |
| GET | `/api/users` | Admin | Użytkownicy; opcjonalny filtr `role` (Resident, Staff, Admin) |
| GET | `/api/reports/summary` | Admin | Podsumowanie: statusy, budynki, kategorie (ze średnim czasem realizacji), pracownicy |
| GET | `/api/reports/tickets` | Admin | Wiersze widoku `vw_TicketReport`; filtry: `buildingId`, `categoryId`, `from`, `to` |
| GET | `/api/reports/monthly?year=` | Admin | Raport miesięczny wybranego roku (domyślnie bieżącego): 12 miesięcy, w każdym liczba zgłoszeń utworzonych i rozwiązanych, średni czas realizacji (godziny, `null` gdy brak danych) i odsetek zgłoszeń pilnych |
| GET | `/api/reports/matrix` | Admin | Macierz budynek × kategoria: listy budynków i kategorii oraz niepuste komórki `{ buildingId, categoryId, count }` |

Raport miesięczny liczy zgłoszenia według miesiąca utworzenia, a rozwiązane według miesiąca rozwiązania. Odpowiedź ma postać `{ "year": 2026, "months": [ { "month", "ticketsCreated", "ticketsResolved", "avgResolutionHours", "urgentPercent" }, ... ] }`.

### 7.2. Obsługa błędów

Wszystkie błędy mają format `ProblemDetails` (RFC 7807, `application/problem+json`) z polskim tytułem (`title`) i opisem (`detail`) oraz polami `status`, `instance` i `traceId`. Błędy walidacji zawierają dodatkowo słownik `errors` (nazwa pola → lista komunikatów). Dotyczy to też błędów generowanych przez JWT (401/403) i samego frameworka (np. 404 dla nieistniejącej trasy). Obsługą wyjątków zajmuje się `GlobalExceptionHandler`.

| Kod | Kiedy | Przykład |
|-----|-------|----------|
| 400 Bad Request | niepoprawne dane, błąd walidacji modelu, niepoprawny JSON, naruszenie reguły (np. administrator bez `reporterId`, przypisanie do użytkownika, który nie jest pracownikiem) | `POST /api/tickets` z tytułem „abc”: `{"title":"Niepoprawne dane","status":400,"errors":{"Title":["Tytuł musi mieć od 5 do 150 znaków."]}}` |
| 401 Unauthorized | brak, wygasły lub niepoprawny token; błędne dane logowania | `{"title":"Brak uwierzytelnienia","status":401,"detail":"Zaloguj się, aby uzyskać dostęp do tego zasobu."}`; przy logowaniu: `"detail":"Nieprawidłowy e-mail lub hasło"` |
| 403 Forbidden | rola lub własność zgłoszenia nie pozwala na operację | mieszkaniec otwiera cudze zgłoszenie: `{"title":"Brak dostępu","status":403,"detail":"Nie masz dostępu do tego zgłoszenia."}` |
| 404 Not Found | brak zgłoszenia, kategorii, użytkownika lub trasy | `{"title":"Nie znaleziono zasobu","status":404,"detail":"Nie znaleziono zgłoszenia o id 999."}` |
| 409 Conflict | niedozwolone przejście statusu, duplikat nazwy, operacja niemożliwa w danym stanie | `{"title":"Konflikt","status":409,"detail":"Zmiana statusu z New na Closed jest niedozwolona."}` |
| 500 Internal Server Error | nieoczekiwany błąd (szczegóły tylko w logu) | `{"title":"Błąd serwera","status":500,"detail":"Wystąpił nieoczekiwany błąd."}` |

Poprawne odpowiedzi to m.in. 200 (odczyt, zmiana), 201 (utworzenie: zgłoszenie, komentarz, budynek, kategoria) i 204 (usunięcie). Frontend wyświetla komunikat z `detail` / `errors`; przy 401 wylogowuje użytkownika („Sesja wygasła – zaloguj się ponownie”), a przy 403 pokazuje „Brak uprawnień do tej operacji”.

## 8. Testy

Projekt `backend/DormTickets.Tests` zawiera 33 testy (xUnit, baza InMemory z danymi testowymi; procedury składowane, których InMemory nie obsługuje, zastępuje klasa `FakeTicketProcedures`, a zalogowanego użytkownika – `FakeCurrentUser`). Uruchomienie: `dotnet test` w katalogu `backend`.

### TicketServiceTests – logika zgłoszeń (10)

| Test | Co sprawdza |
|------|-------------|
| `CreateAsync_WithValidData_CreatesTicketWithStatusNew` | Nowe zgłoszenie dostaje status New i zostaje zapisane |
| `CreateAsync_WithNonExistingCategory_ThrowsNotFound` | Nieistniejąca kategoria → `NotFoundException` (404) |
| `CreateAsync_WhenReporterIsNotResident_ThrowsBadRequest` | Administrator wskazuje jako zgłaszającego pracownika → `BadRequestException` (400) |
| `CreateAsync_AsResident_UsesOwnRoomAndReporter` | Mieszkaniec zgłasza jako on sam, a pokój pochodzi z jego profilu |
| `ChangeStatusAsync_InProgressToResolved_SetsResolvedAt` | Przejście InProgress → Resolved ustawia `ResolvedAt` |
| `ChangeStatusAsync_NewToClosed_ThrowsConflict` | Niedozwolona zmiana statusu → `ConflictException` (409) |
| `GetAllAsync_FiltersByStatusAndBuilding` | Filtrowanie listy po statusie i budynku |
| `AddCommentAsync_ToNonExistingTicket_ThrowsNotFound` | Komentarz do nieistniejącego zgłoszenia → 404 |
| `DeleteAsync_OfInProgressTicket_ThrowsConflict` | Nie można usunąć zgłoszenia w realizacji (409) |
| `AssignAsync_WithoutStaff_AssignsStaffMemberAndSetsStatusAssigned` | Automatyczne przypisanie ustawia pracownika, status Assigned i `AssignedAt` |

### AuthorizationTests – logowanie i role (7)

| Test | Co sprawdza |
|------|-------------|
| `GetByIdAsync_ResidentReadingAnotherResidentsTicket_ThrowsForbidden` | Mieszkaniec nie otworzy cudzego zgłoszenia → 403 |
| `GetAllAsync_Resident_SeesOnlyOwnTickets` | Lista mieszkańca zawiera tylko jego zgłoszenia |
| `ChangeStatusAsync_StaffNotAssignedToTicket_ThrowsForbidden` | Pracownik nie zmieni statusu zgłoszenia przypisanego komuś innemu → 403 |
| `ChangeStatusAsync_AssignedStaff_CanStartWork` | Przypisany pracownik może rozpocząć realizację |
| `LoginAsync_WithWrongPassword_ThrowsUnauthorized` | Złe hasło → 401 „Nieprawidłowy e-mail lub hasło” |
| `LoginAsync_WithUnknownEmail_ThrowsUnauthorizedWithSameMessage` | Nieznany e-mail daje ten sam komunikat 401 |
| `LoginAsync_WithCorrectPassword_ReturnsTokenWithRoleClaim` | Poprawne logowanie zwraca token z `sub` i rolą w claimie `role` |

### ValidationTests – walidacja, przypadki graniczne i błędne (8 metod, 11 przypadków)

| Test | Co sprawdza |
|------|-------------|
| `TicketCreateDto_TitleLengthBoundaries` (4 przypadki) | Granice długości tytułu: 4 znaki – błąd, 5 – poprawny, 150 – poprawny, 151 – błąd (z polskim komunikatem) |
| `LoginDto_WithInvalidEmail_ReturnsPolishMessage` | Niepoprawny format e-maila → „Niepoprawny format adresu e-mail.” |
| `CreateAsync_WithWhitespaceOnlyTitle_ThrowsBadRequest` | Tytuł złożony z samych spacji → 400 |
| `CreateAsync_WithUndefinedPriority_ThrowsBadRequest` | Nieistniejąca wartość priorytetu → 400 |
| `AssignAsync_ToUserWhoIsNotStaff_ThrowsBadRequest` | Przypisanie do mieszkańca zamiast pracownika → 400 |
| `CreateCategory_WithExistingNameInDifferentCase_ThrowsConflict` | Duplikat nazwy kategorii (inna wielkość liter) → 409 |
| `CreateBuilding_WithExistingNameInDifferentCase_ThrowsConflict` | Duplikat nazwy budynku → 409 |
| `CreateCategory_WithWhitespaceOnlyName_ThrowsBadRequest` | Pusta nazwa kategorii → 400 |

### ReportAggregationTests – raporty (5)

| Test | Co sprawdza |
|------|-------------|
| `Monthly_ReturnsAllTwelveMonths` | Raport miesięczny zawsze zwraca miesiące 1–12 |
| `Monthly_CountsCreatedAndUrgentPercent` | Liczba utworzonych zgłoszeń i procent pilnych (1 z 3 = 33,3%) |
| `Monthly_CountsResolvedByResolutionMonthAndAveragesHours` | Rozwiązane liczone według miesiąca rozwiązania, średni czas w godzinach |
| `Monthly_IgnoresTicketsOfOtherYears_AndMonthsWithoutDataAreZero` | Zgłoszenia z innego roku pominięte; miesiące bez danych mają zera i `null` jako średnią |
| `Matrix_CountsTicketsPerBuildingAndCategory` | Macierz budynek × kategoria zawiera tylko niepuste komórki z poprawnymi liczbami |

## 9. Dane testowe

Dane są dodawane migracją `InitialCreate` (`HasData`); hasła kont demo (`Haslo123!`) ustawia migracja `AddUserPasswordHash`.

**Budynki:** Akademik Żaczek (al. 3 Maja 5), Akademik Bratniak (ul. Piastowska 47). **Pokoje:** Żaczek – 101, 102, 205; Bratniak – 12, 104, 301.

**Kategorie:** Hydraulika, Elektryka, Internet, Meble, Sprzątanie, Inne.

**Użytkownicy** (wszystkie adresy w domenie `uken-akademik.pl`):

| Rola | Imię i nazwisko | E-mail | Pokój |
|------|-----------------|--------|-------|
| Administrator | Anna Kowalska | anna.kowalska@uken-akademik.pl | – |
| Pracownik | Piotr Nowak | piotr.nowak@uken-akademik.pl | – |
| Pracownik | Marek Wiśniewski | marek.wisniewski@uken-akademik.pl | – |
| Pracownik | Ewa Zielińska | ewa.zielinska@uken-akademik.pl | – |
| Mieszkaniec | Jakub Lewandowski | jakub.lewandowski@uken-akademik.pl | Żaczek 101 |
| Mieszkaniec | Katarzyna Wójcik | katarzyna.wojcik@uken-akademik.pl | Żaczek 102 |
| Mieszkaniec | Michał Kamiński | michal.kaminski@uken-akademik.pl | Żaczek 205 |
| Mieszkaniec | Natalia Dąbrowska | natalia.dabrowska@uken-akademik.pl | Bratniak 12 |
| Mieszkaniec | Tomasz Szymański | tomasz.szymanski@uken-akademik.pl | Bratniak 301 |

**Zgłoszenia (10):** po 2 w statusie New (kran, ogrzewanie), 2 Assigned (gniazdko – Piotr Nowak, krzesło – Marek Wiśniewski), 2 InProgress (internet – Ewa Zielińska, odpływ prysznica – Piotr Nowak), 2 Resolved (żarówka, kuchnia), 1 Closed (szafa) oraz 1 Rejected (telewizor); do tego 8 komentarzy. Dzięki temu każdy krok procesu można pokazać na gotowych danych, np. po zalogowaniu jako Anna Kowalska przypisać zgłoszenie „Cieknący kran w łazience”, jako Piotr Nowak rozpocząć realizację zgłoszenia „Przepalone gniazdko przy biurku”, a jako Jakub Lewandowski zamknąć rozwiązane zgłoszenie „Zabrudzona kuchnia na piętrze”.

## 10. Zrzuty ekranu

Lista zgłoszeń (widok administratora):

![Lista zgłoszeń](docs/screenshots/lista-zgloszen.png)

Formularz nowego zgłoszenia:

![Nowe zgłoszenie](docs/screenshots/nowe-zgloszenie.png)

Szczegóły zgłoszenia (komentarze, historia statusów, akcje):

![Szczegóły zgłoszenia](docs/screenshots/szczegoly-zgloszenia.png)

Raport (zrzut sprzed dodania raportu miesięcznego i macierzy):

![Raport](docs/screenshots/raport.png)

Słowniki:

![Słowniki](docs/screenshots/slowniki.png)

Swagger:

![Swagger](docs/screenshots/swagger.png)

## 11. Spełnienie wymagań (oceny 3.0–4.5)

### Ocena 3.0

- [x] Co najmniej 3 tabele z relacjami – 7 tabel (`Data/Configurations`, migracja `InitialCreate`)
- [x] Klucze główne i obce, ograniczenia (UNIQUE, CHECK, długości) – sekcja 4
- [x] Działająca aplikacja ASP.NET Core z Entity Framework (`AppDbContext`, encje, migracje)
- [x] Odczyt i zapis danych, edycja oraz usuwanie – `TicketsController` (`PUT`, `DELETE`)
- [x] Walidacja danych i obsługa błędów – DataAnnotations w `Dtos/`, `GlobalExceptionHandler` (400/404/409/500)
- [x] Dane testowe – `Data/Seed/SeedData.cs`
- [x] Dokumentacja – ten plik, `docs/erd.mmd`

### Ocena 3.5

- [x] Co najmniej 4 tabele i 2 relacje – 7 tabel, 9 relacji
- [x] Pełny CRUD dla `Tickets` – `GET`, `POST`, `PUT`, `DELETE`
- [x] Co najmniej 5 endpointów – 21 (sekcja 7)
- [x] Filtrowanie i zmiana statusu – `GET /api/tickets` z filtrami, `PATCH /api/tickets/{id}/status`
- [x] Co najmniej 2 testy – 33 testy (`DormTickets.Tests`)

### Ocena 4.0

- [x] 2 procedury składowane – `sp_AssignTicket`, `sp_CloseTicket`
- [x] Funkcja – `fn_AvgResolutionHours`
- [x] Trigger – `trg_Tickets_StatusHistory`
- [x] Widok – `vw_TicketReport`
- [x] Pełny proces zgłoszenia – statusy New → Assigned → InProgress → Resolved → Closed oraz Rejected
- [x] Raport z kilku tabel – `GET /api/reports/summary` i `/api/reports/tickets`, strona „Raport”
- [x] Co najmniej 5 testów jednostkowych – 33 testy

### Ocena 4.5

- [x] Uwierzytelnianie i autoryzacja (JWT) – `AuthController` (`POST /api/auth/login`, `GET /api/auth/me`), `Services/Auth` (`AuthService`, `JwtTokenService`), kolumna `Users.PasswordHash` (migracja `AddUserPasswordHash`), konfiguracja w `Program.cs`; domyślna polityka wymaga zalogowania, wyjątek tylko dla logowania; strona `/login`, sesja i wylogowanie we frontendzie (`context/AuthProvider.tsx`)
- [x] Co najmniej 2 role z realnymi różnicami w uprawnieniach – Resident / Staff / Admin; `[Authorize(Roles = ...)]` na kontrolerach oraz reguły własności w `TicketService` (autor i pracownik brani z tokenu, nie z body); naruszenie → 403 (tabela w sekcji 1)
- [x] Rozbudowana walidacja i spójna obsługa błędów – DataAnnotations z polskimi komunikatami, walidacja w serwisach (istnienie kategorii i użytkowników, unikalność nazw, reguły statusów), `GlobalExceptionHandler` + `ApiValidation` + `ProblemResponse`: jednolity `ProblemDetails` dla 400/401/403/404/409/500 (sekcja 7.2)
- [x] Logowanie błędów i ważnych działań – Serilog: konsola + pliki `logs/dormtickets-*.log`, żądania HTTP, nieudane logowania, działania na zgłoszeniach z Id użytkownika, błędy w handlerze (sekcja „Logi”)
- [x] Cały proces dostępny z interfejsu – logowanie, tworzenie, przypisanie, realizacja, rozwiązanie, zamknięcie, odrzucenie, edycja, usunięcie i komentarze w React, z przyciskami dopasowanymi do roli (strony `TicketListPage`, `TicketFormPage`, `TicketDetailsPage`)
- [x] Co najmniej 6 testów, w tym przypadki błędne i graniczne – 33 testy (sekcja 8): granice tytułu 4/5/150/151, cudze zgłoszenie (403), pracownik nieprzypisany do zgłoszenia, złe hasło i nieznany e-mail, duplikaty nazw, puste teksty, nieprawidłowy priorytet
- [x] Bardziej złożony raport z agregacją – `GET /api/reports/monthly` (zgłoszone, rozwiązane, średni czas, % pilnych w podziale na miesiące) i `GET /api/reports/matrix` (budynek × kategoria); strona „Raport” z tabelą i wykresem słupkowym oraz macierzą z sumami
