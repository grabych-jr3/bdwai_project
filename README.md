# System zgłoszeń dla akademika

Aplikacja internetowa do obsługi zgłoszeń awarii i usterek w akademiku. Projekt zaliczeniowy z przedmiotu *Bazy danych w aplikacjach internetowych* (docelowa ocena: 4.5).

## 1. Opis systemu

### Cel

System umożliwia mieszkańcom akademika zgłaszanie awarii (hydraulika, elektryka, internet, meble itd.), a administracji – przypisywanie zgłoszeń pracownikom, śledzenie postępu prac i tworzenie raportów.

### Użytkownicy i role

Użytkownicy logują się adresem e-mail i hasłem (strona `/login`). API zwraca token JWT, który frontend dołącza do każdego żądania w nagłówku `Authorization: Bearer <token>`. Uprawnienia wynikające z roli są **egzekwowane w API** (atrybuty `[Authorize]` na kontrolerach oraz reguły własności zgłoszeń w `TicketService`); interfejs dodatkowo ukrywa akcje, które dla danej roli zakończyłyby się błędem 403.

| Rola | Co może zrobić |
|------|----------------|
| Mieszkaniec (`Resident`) | Rejestruje się samodzielnie (konto musi zatwierdzić administrator), widzi własne zgłoszenia, dodaje nowe zgłoszenia (pokój jest brany z jego profilu), edytuje własne zgłoszenie dopóki ma status New, komentuje własne zgłoszenia, które nie są rozwiązane ani odrzucone. Tylko mieszkaniec może tworzyć zgłoszenia. |
| Pracownik (`Staff`) | Widzi zgłoszenia przypisane do siebie („Moje zadania”) oraz nowe, jeszcze nieprzypisane zgłoszenia („Do wzięcia”); może wziąć nowe zgłoszenie dla siebie („Biorę to zgłoszenie”), rozpoczyna realizację, oznacza zgłoszenie jako rozwiązane, komentuje zgłoszenia przypisane do siebie. |
| Administrator (`Admin`) | Widzi wszystkie zgłoszenia (sam ich nie tworzy), przypisuje pracownika (ręcznie lub automatycznie) i może przepisać zgłoszenie w stanie Assigned na innego pracownika, odrzuca, edytuje, usuwa (status New/Rejected) zgłoszenia, przegląda raporty, zarządza budynkami, pokojami i kategoriami (strona „Budynki i kategorie”), zatwierdza lub odrzuca rejestracje i przegląda listę użytkowników. |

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

### Rejestracja mieszkańca i zatwierdzanie kont

Nowy mieszkaniec nie musi czekać na konto założone przez administratora:

1. Na stronie logowania klika „Nie masz konta? Zarejestruj się” (`/register`) i podaje imię, nazwisko, e-mail, hasło oraz wybiera budynek i pokój (lista budynków jest publiczna: `GET /api/buildings` nie wymaga logowania i zwraca tylko nazwy budynków i numery pokoi).
2. `POST /api/auth/register` tworzy konto mieszkańca z `IsApproved = false` i odpowiada 201 z komunikatem „Konto zostało utworzone i oczekuje na zatwierdzenie przez administratora.”
3. Dopóki konto nie jest zatwierdzone, logowanie (po sprawdzeniu hasła) kończy się odpowiedzią 403 „Konto oczekuje na zatwierdzenie przez administratora.” – komunikat jest widoczny na stronie logowania.
4. Administrator na stronie „Użytkownicy” widzi oczekujące rejestracje (imię i nazwisko, e-mail, pokój) i je zatwierdza (`POST /api/users/{id}/approve`) lub odrzuca (`DELETE /api/users/{id}/reject` – konto jest usuwane; dotyczy tylko kont niezatwierdzonych, inaczej 409). Strona pokazuje też wszystkich użytkowników z rolą i statusem konta.

Reguły walidacji rejestracji: imię i nazwisko 2–50 znaków, poprawny i unikalny e-mail (zajęty → 409), hasło min. 8 znaków z co najmniej jedną literą i jedną cyfrą, pokój musi istnieć (inaczej 404). Konta z danych testowych są zatwierdzone (`IsApproved` domyślnie `true`).

Frontend zapisuje sesję (token, czas wygaśnięcia, dane użytkownika) w `localStorage`. Po odświeżeniu strony token jest weryfikowany przez `GET /api/auth/me`; wygasły lub nieprawidłowy token jest odrzucany, a użytkownik wraca na stronę logowania z komunikatem „Sesja wygasła – zaloguj się ponownie”. Wylogowanie („Wyloguj” w nagłówku) usuwa sesję.

### Uprawnienia – akcje i role

„własne” = zgłoszenia, których autorem jest zalogowany mieszkaniec; „przypisane” = zgłoszenia przypisane do zalogowanego pracownika; „do wzięcia” = zgłoszenia w stanie New, którym nie przypisano jeszcze pracownika. Niedozwolona akcja zwraca 403, brak tokenu – 401.

| Akcja | Mieszkaniec | Pracownik | Administrator |
|-------|:-----------:|:---------:|:-------------:|
| Logowanie, `GET /api/auth/me` | tak | tak | tak |
| Rejestracja (`POST /api/auth/register`) | anonimowo (powstaje konto mieszkańca) | – | – |
| Lista i szczegóły zgłoszeń | własne | przypisane + nowe nieprzypisane (do wzięcia) | wszystkie |
| Utworzenie zgłoszenia | tak (jako on sam) | nie | nie |
| Edycja zgłoszenia | własne, tylko status New | nie | status inny niż Resolved/Rejected |
| Usunięcie zgłoszenia (New/Rejected) | nie | nie | tak |
| Przypisanie pracownika (New) i przepisanie na innego (Assigned) | nie | nie | tak |
| Wzięcie nowego, nieprzypisanego zgłoszenia (`take`) | nie | tak | nie (przypisuje ręcznie) |
| Rozpoczęcie realizacji / rozwiązanie | nie | przypisane | tak |
| Odrzucenie zgłoszenia | nie | nie | tak |
| Komentarze – odczyt | własne | przypisane i do wzięcia | wszystkie |
| Komentarze – dodanie (nie do Resolved/Rejected) | własne | tylko przypisane do siebie (najpierw trzeba zgłoszenie wziąć) | wszystkie |
| Budynki (z pokojami) – odczyt | tak (także bez logowania) | tak | tak |
| Kategorie – odczyt | tak | tak | tak |
| Budynki i kategorie – dodawanie | nie | nie | tak |
| Usuwanie budynku, dodawanie i usuwanie pokoi | nie | nie | tak |
| Lista użytkowników, zatwierdzanie i odrzucanie rejestracji, raporty | nie | nie | tak |

### Główne funkcjonalności

- zgłoszenia z kategorią, priorytetem (Low / Medium / Urgent), budynkiem i pokojem;
- lista zgłoszeń z filtrami (status, priorytet, budynek, kategoria) i wyszukiwaniem tekstowym;
- szczegóły zgłoszenia: komentarze oraz historia zmian statusu;
- przypisywanie pracownika przez administratora (ręczne albo automatyczne – do najmniej obciążonego), przepisanie zgłoszenia na innego pracownika oraz samodzielne branie nowych zgłoszeń przez pracowników;
- edycja i usuwanie zgłoszeń, walidacja danych i czytelne komunikaty błędów;
- raport zbiorczy (według statusu, budynku, kategorii ze średnim czasem realizacji i pracowników);
- raport miesięczny (zgłoszone i rozwiązane w miesiącu, średni czas realizacji, odsetek zgłoszeń pilnych) oraz macierz budynek × kategoria;
- logowanie (JWT), role z uprawnieniami egzekwowanymi w API, jednolite komunikaty błędów po polsku i logi aplikacji (Serilog);
- strona „Budynki i kategorie”: dodawanie budynków i kategorii, usuwanie budynków (tylko gdy nie ma w nich mieszkańców ani zgłoszeń), dodawanie i usuwanie pokoi;
- samodzielna rejestracja mieszkańców z zatwierdzaniem kont przez administratora.

### Proces zgłoszenia

```
New -> Assigned -> InProgress -> Resolved
 \        \
  +--------+--> Rejected
```

| Krok | Przejście | Wykonuje |
|------|-----------|----------|
| Zgłoszenie | → New | Mieszkaniec |
| Przypisanie | New → Assigned | Administrator (`sp_AssignTicket`) albo pracownik, który bierze zgłoszenie dla siebie (`POST /api/tickets/{id}/take`, też przez `sp_AssignTicket`) |
| Przepisanie | Assigned → Assigned (inny pracownik) | Administrator (`sp_AssignTicket`) |
| Rozpoczęcie prac | Assigned → InProgress | Przypisany pracownik |
| Rozwiązanie | InProgress → Resolved | Przypisany pracownik lub administrator (`PATCH /api/tickets/{id}/status`, procedura `sp_ResolveTicket`) |
| Odrzucenie | New / Assigned → Rejected | Administrator |

Wzięcie zgłoszenia jest możliwe tylko dla zgłoszenia w stanie New bez pracownika; jeśli ktoś był szybszy, API zwraca 409. Przepisać można tylko zgłoszenie w stanie New lub Assigned (nie InProgress). Statusy Resolved i Rejected są końcowe: takich zgłoszeń nie można edytować ani komentować. Wszystkie inne przejścia są odrzucane przez API kodem 409.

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
│   │   ├── Controllers/          # Auth, Tickets, Buildings, Rooms, Categories, Users, Reports
│   │   ├── Services/             # logika biznesowa, wywołania procedur, zapytania raportów (ReportQueries) i listy zgłoszeń (TicketQueries)
│   │   │   └── Auth/             # logowanie, rejestracja, generowanie JWT, bieżący użytkownik
│   │   ├── Entities/             # encje i enumy
│   │   ├── Data/                 # AppDbContext, Configurations/, Seed/
│   │   ├── Dtos/                 # DTO i walidacja (DataAnnotations)
│   │   ├── Middleware/           # GlobalExceptionHandler, ProblemResponse, ApiValidation (ProblemDetails)
│   │   ├── Migrations/           # InitialCreate, AddDatabaseObjects, AddUserPasswordHash,
│   │   │                         #   AddUserApproval, AllowTicketReassignment, RemoveClosedStatus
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
        bit IsApproved "false do zatwierdzenia przez admina, domyślnie true"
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
- `Users.IsApproved` (`bit`, NOT NULL, domyślnie `1`) – czy administrator zatwierdził konto; dodane migracją `AddUserApproval`. Konta z danych testowych są zatwierdzone, samodzielnie zarejestrowani mieszkańcy dostają `0` do czasu zatwierdzenia.
- Usuwanie budynków i pokoi jest ograniczone regułami aplikacji (klucze obce są `RESTRICT`): budynek lub pokój z mieszkańcami albo zgłoszeniami nie może zostać usunięty (409).
- Dodatkowe indeksy na `Tickets`: `Status`, `(AssigneeId, Status)`, `CategoryId`, `RoomId`.

## 5. Obiekty bazy danych

Obiekty są tworzone w migracji `Migrations/*_AddDatabaseObjects.cs` (`migrationBuilder.Sql`), więc powstają automatycznie przy `dotnet ef database update`. Migracja `AllowTicketReassignment` zmienia `sp_AssignTicket` (`CREATE OR ALTER`); jej `Down` przywraca pierwotną wersję. Migracja `RemoveClosedStatus` zamienia status Closed na Resolved, porządkuje historię statusów, aktualizuje widok, zastępuje procedurę `sp_CloseTicket` procedurą `sp_ResolveTicket` i usuwa kolumnę `Tickets.ClosedAt`.

| Nazwa | Typ | Przeznaczenie | Użycie w aplikacji |
|-------|-----|---------------|--------------------|
| `sp_AssignTicket(@TicketId, @StaffId = NULL)` | procedura | W transakcji sprawdza, że zgłoszenie ma status New lub Assigned (przepisanie na innego pracownika – od migracji `AllowTicketReassignment`), ustawia `AssigneeId`, status Assigned i `AssignedAt`. Gdy `@StaffId` jest NULL, wybiera pracownika z najmniejszą liczbą zgłoszeń Assigned/InProgress. | `POST /api/tickets/{id}/assign` (administrator) i `POST /api/tickets/{id}/take` (pracownik) → `TicketService.AssignAsync` / `TakeAsync` → `SqlTicketProcedures` |
| `sp_ResolveTicket(@TicketId, @StaffId)` | procedura | W transakcji sprawdza, że zgłoszenie ma status InProgress, a `@StaffId` to przypisany pracownik lub administrator; ustawia status Resolved i `ResolvedAt`. | `PATCH /api/tickets/{id}/status` ze statusem Resolved → `TicketService.ChangeStatusAsync` → `SqlTicketProcedures` |
| `fn_AvgResolutionHours(@CategoryId)` | funkcja skalarna | Średni czas realizacji (w godzinach, `DECIMAL(10,2)`) zgłoszeń z ustawionym `ResolvedAt`; przy NULL liczy dla wszystkich kategorii. | `GET /api/reports/summary` (pole `AvgResolutionHours` w sekcji kategorii) przez `AppDbContext.AvgResolutionHours` w `ReportService` |
| `trg_Tickets_StatusHistory` | trigger AFTER INSERT, UPDATE na `Tickets` | Przy dodaniu zgłoszenia i każdej zmianie statusu zapisuje wiersz w `TicketStatusHistory` (stary i nowy status, czas). | Automatycznie; historia widoczna w `GET /api/tickets/{id}` i na stronie szczegółów |
| `vw_TicketReport` | widok | Łączy `Tickets`, `Rooms`, `Buildings`, `Categories` i `Users` (zgłaszający, pracownik); zawiera czas realizacji w godzinach. | `GET /api/reports/summary`, `GET /api/reports/tickets` (`ReportService`), strona „Raport” |

Migracja dodatkowo wpisuje do historii początkowy status zgłoszeń z danych testowych (powstały przed triggerem).

### Kody błędów procedur i mapowanie na HTTP

Procedury zgłaszają błędy przez `THROW`, a `GlobalExceptionHandler` zamienia je na odpowiedź `ProblemDetails`:

| Kod SQL | Znaczenie | Procedura | HTTP |
|---------|-----------|-----------|------|
| 50001 | Zgłoszenie nie istnieje | obie | 404 Not Found |
| 50002 | Przypisać można tylko zgłoszenie ze statusem New lub Assigned („Zgłoszenie można przypisać tylko w stanie Nowe lub Przypisane.”) | `sp_AssignTicket` | 409 Conflict |
| 50003 | Wskazany użytkownik nie jest pracownikiem | `sp_AssignTicket` | 400 Bad Request |
| 50004 | Brak dostępnych pracowników | `sp_AssignTicket` | 409 Conflict |
| 50005 | Rozwiązać można tylko zgłoszenie ze statusem InProgress („Zgłoszenie można oznaczyć jako rozwiązane tylko w stanie W realizacji.”) | `sp_ResolveTicket` | 409 Conflict |
| 50006 | Rozwiązać zgłoszenie może tylko przypisany pracownik lub administrator | `sp_ResolveTicket` | 403 Forbidden |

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

   **Uwaga (aktualizacja z poprzedniej wersji):** doszły migracje `AddUserApproval` (kolumna `Users.IsApproved`, rejestracja i zatwierdzanie kont) oraz `AllowTicketReassignment` (nowa wersja procedury `sp_AssignTicket`). Po pobraniu nowego kodu trzeba ponownie wykonać `dotnet ef database update --project DormTickets.Api`; bez tego API zwróci błąd 500 (brak kolumny `IsApproved`), a pracownicy i administrator nie będą mogli przepisywać zgłoszeń.

   **Uwaga (usunięcie statusu Closed):** doszła migracja `RemoveClosedStatus`. Po pobraniu nowego kodu trzeba wykonać `dotnet ef database update --project DormTickets.Api`. Zgłoszenia ze statusem Closed stają się Resolved. Cofnięcie migracji nie przywraca ich dawnego statusu ani dat zamknięcia (poza zgłoszeniem z danych testowych).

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
- ważne działania: utworzenie, edycja i usunięcie zgłoszenia, zmiana statusu (stary i nowy status), przypisanie, dodanie komentarza, wzięcie zgłoszenia przez pracownika, dodanie lub usunięcie budynku, pokoju i kategorii, rejestracja mieszkańca, zatwierdzenie i odrzucenie rejestracji – zawsze z Id użytkownika wykonującego akcję;
- odrzucone żądania (400, 403, 404, 409) jako Warning z kodem i komunikatem;
- nieobsłużone wyjątki (500) jako Error z pełnym śladem stosu.

## 7. API

Bazowy adres: `http://localhost:5080`. Statusy są przekazywane jako tekst (np. `"InProgress"`). Wszystkie endpointy poza `POST /api/auth/login`, `POST /api/auth/register` i `GET /api/buildings` wymagają nagłówka `Authorization: Bearer <token>`.

### 7.1. Endpointy

| Metoda | Trasa | Wymagana rola | Opis |
|--------|-------|---------------|------|
| POST | `/api/auth/login` | brak (anonimowo) | Logowanie: body `{ "email", "password" }`, odpowiedź `{ token, expiresAt, user }`; błędne dane → 401, konto niezatwierdzone (po poprawnym haśle) → 403 |
| POST | `/api/auth/register` | brak (anonimowo) | Rejestracja mieszkańca: body `{ firstName, lastName, email, password, roomId }`; tworzy konto niezatwierdzone, odpowiedź 201 `{ message }`; 400 (walidacja, słabe hasło), 404 (brak pokoju), 409 (zajęty e-mail) |
| GET | `/api/auth/me` | dowolny zalogowany | Dane zalogowanego użytkownika |
| GET | `/api/tickets` | dowolny zalogowany | Lista zgłoszeń (mieszkaniec – własne, pracownik – przypisane, administrator – wszystkie); filtry: `status`, `priority`, `buildingId`, `categoryId`, `assigneeId`, `reporterId`, `search`; pracownik dodatkowo `scope=mine` (domyślnie, przypisane do niego) lub `scope=available` (New, nieprzypisane) |
| GET | `/api/tickets/{id}` | dowolny zalogowany (własne / przypisane / admin; pracownik także nowe nieprzypisane) | Szczegóły zgłoszenia z komentarzami i historią statusów |
| POST | `/api/tickets` | Resident | Nowe zgłoszenie (status New). Body: `title`, `description`, `categoryId`, `priority`. Zgłaszającym jest zalogowany mieszkaniec, pokój pochodzi z jego profilu |
| PUT | `/api/tickets/{id}` | Resident (własne, New), Admin | Edycja tytułu, opisu, kategorii i priorytetu (administrator: nie dla Resolved/Rejected) |
| DELETE | `/api/tickets/{id}` | Admin | Usunięcie zgłoszenia ze statusem New lub Rejected |
| PATCH | `/api/tickets/{id}/status` | Staff (przypisane), Admin | Zmiana statusu na InProgress, Resolved lub Rejected (Rejected tylko administrator) zgodnie z dozwolonymi przejściami; Resolved wykonuje `sp_ResolveTicket` |
| POST | `/api/tickets/{id}/assign` | Admin | Przypisanie zgłoszenia New lub przepisanie zgłoszenia Assigned (`sp_AssignTicket`); bez `staffId` wybierany jest najmniej obciążony pracownik; inny status → 409 |
| POST | `/api/tickets/{id}/take` | Staff | Pracownik bierze nowe, nieprzypisane zgłoszenie (zostaje Assigned do niego); zgłoszenie już przypisane lub w innym stanie → 409 |
| GET | `/api/tickets/{id}/comments` | dowolny zalogowany (własne / przypisane / admin) | Komentarze zgłoszenia |
| POST | `/api/tickets/{id}/comments` | Resident (własne), Staff (tylko przypisane do siebie), Admin | Dodanie komentarza, body `{ "content" }`; autorem jest zalogowany użytkownik; nie do zgłoszenia Resolved ani Rejected |
| GET | `/api/buildings` | brak (anonimowo; potrzebne w formularzu rejestracji) | Budynki wraz z pokojami |
| POST | `/api/buildings` | Admin | Dodanie budynku (unikalna nazwa) |
| DELETE | `/api/buildings/{id}` | Admin | Usunięcie budynku razem z jego (pustymi) pokojami w jednej transakcji → 204; 404 gdy brak budynku; 409 „Nie można usunąć budynku, w którym są mieszkańcy lub zgłoszenia.” |
| POST | `/api/buildings/{id}/rooms` | Admin | Dodanie pokoju: `{ number (1–10 znaków), floor (0–30) }` → 201 `RoomDto`; 404 brak budynku; 409 duplikat numeru w budynku |
| DELETE | `/api/rooms/{id}` | Admin | Usunięcie pokoju → 204; 404 gdy brak pokoju; 409 gdy są w nim mieszkańcy lub zgłoszenia |
| GET | `/api/categories` | dowolny zalogowany | Kategorie |
| POST | `/api/categories` | Admin | Dodanie kategorii (unikalna nazwa) |
| GET | `/api/users` | Admin | Użytkownicy (z polem `isApproved`); opcjonalny filtr `role` (Resident, Staff, Admin) |
| GET | `/api/users/pending` | Admin | Rejestracje oczekujące na zatwierdzenie |
| POST | `/api/users/{id}/approve` | Admin | Zatwierdzenie konta → 204 (404 gdy brak użytkownika) |
| DELETE | `/api/users/{id}/reject` | Admin | Odrzucenie rejestracji (usunięcie niezatwierdzonego konta) → 204; konto już zatwierdzone → 409 |
| GET | `/api/reports/summary` | Admin | Podsumowanie: statusy, budynki (`total`, `open` = New/Assigned/InProgress, `resolved`), kategorie (ze średnim czasem realizacji), pracownicy |
| GET | `/api/reports/tickets` | Admin | Wiersze widoku `vw_TicketReport`; filtry: `buildingId`, `categoryId`, `from`, `to` |
| GET | `/api/reports/monthly?year=` | Admin | Raport miesięczny wybranego roku (domyślnie bieżącego): 12 miesięcy, w każdym liczba zgłoszeń utworzonych i rozwiązanych, średni czas realizacji (godziny, `null` gdy brak danych) i odsetek zgłoszeń pilnych |
| GET | `/api/reports/matrix` | Admin | Macierz budynek × kategoria: listy budynków i kategorii oraz niepuste komórki `{ buildingId, categoryId, count }` |

Raport miesięczny liczy zgłoszenia według miesiąca utworzenia, a rozwiązane według miesiąca rozwiązania. Odpowiedź ma postać `{ "year": 2026, "months": [ { "month", "ticketsCreated", "ticketsResolved", "avgResolutionHours", "urgentPercent" }, ... ] }`.

### 7.2. Obsługa błędów

Wszystkie błędy mają format `ProblemDetails` (RFC 7807, `application/problem+json`) z polskim tytułem (`title`) i opisem (`detail`) oraz polami `status`, `instance` i `traceId`. Błędy walidacji zawierają dodatkowo słownik `errors` (nazwa pola → lista komunikatów). Dotyczy to też błędów generowanych przez JWT (401/403) i samego frameworka (np. 404 dla nieistniejącej trasy). Obsługą wyjątków zajmuje się `GlobalExceptionHandler`.

| Kod | Kiedy | Przykład |
|-----|-------|----------|
| 400 Bad Request | niepoprawne dane, błąd walidacji modelu, niepoprawny JSON, naruszenie reguły (np. przypisanie do użytkownika, który nie jest pracownikiem) | `POST /api/tickets` z tytułem „abc”: `{"title":"Niepoprawne dane","status":400,"errors":{"Title":["Tytuł musi mieć od 5 do 150 znaków."]}}` |
| 401 Unauthorized | brak, wygasły lub niepoprawny token; błędne dane logowania | `{"title":"Brak uwierzytelnienia","status":401,"detail":"Zaloguj się, aby uzyskać dostęp do tego zasobu."}`; przy logowaniu: `"detail":"Nieprawidłowy e-mail lub hasło"` |
| 403 Forbidden | rola lub własność zgłoszenia nie pozwala na operację; logowanie na niezatwierdzone konto | mieszkaniec otwiera cudze zgłoszenie: `{"title":"Brak dostępu","status":403,"detail":"Nie masz dostępu do tego zgłoszenia."}` |
| 404 Not Found | brak zgłoszenia, kategorii, użytkownika lub trasy | `{"title":"Nie znaleziono zasobu","status":404,"detail":"Nie znaleziono zgłoszenia o id 999."}` |
| 409 Conflict | niedozwolone przejście statusu, duplikat nazwy, operacja niemożliwa w danym stanie | `{"title":"Konflikt","status":409,"detail":"Zmiana statusu z New na Resolved jest niedozwolona."}` |
| 500 Internal Server Error | nieoczekiwany błąd (szczegóły tylko w logu) | `{"title":"Błąd serwera","status":500,"detail":"Wystąpił nieoczekiwany błąd."}` |

Poprawne odpowiedzi to m.in. 200 (odczyt, zmiana), 201 (utworzenie: zgłoszenie, komentarz, budynek, pokój, kategoria, rejestracja) i 204 (usunięcie). Frontend wyświetla komunikat z `detail` / `errors`; przy 401 wylogowuje użytkownika („Sesja wygasła – zaloguj się ponownie”), a przy 403 pokazuje „Brak uprawnień do tej operacji”.

## 8. Testy

Projekt `backend/DormTickets.Tests` zawiera 92 testy (xUnit, baza InMemory z danymi testowymi; procedury składowane, których InMemory nie obsługuje, zastępuje klasa `FakeTicketProcedures`, a zalogowanego użytkownika – `FakeCurrentUser`; `FakeTicketProcedures` odzwierciedla regułę procedury: przypisać można zgłoszenie New lub Assigned, a rozwiązać tylko InProgress, przez przypisanego pracownika lub administratora). Uruchomienie: `dotnet test` w katalogu `backend`.

### TicketServiceTests – logika zgłoszeń (14)

| Test | Co sprawdza |
|------|-------------|
| `CreateAsync_WithValidData_CreatesTicketWithStatusNew` | Nowe zgłoszenie dostaje status New i zostaje zapisane |
| `CreateAsync_WithNonExistingCategory_ThrowsNotFound` | Nieistniejąca kategoria → `NotFoundException` (404) |
| `CreateAsync_AsAdmin_ThrowsForbidden` | Administrator nie może utworzyć zgłoszenia → `ForbiddenException` (403) |
| `CreateAsync_AsResident_UsesOwnRoomAndReporter` | Mieszkaniec zgłasza jako on sam, a pokój pochodzi z jego profilu |
| `ChangeStatusAsync_InProgressToResolved_SetsResolvedAt` | Przejście InProgress → Resolved ustawia `ResolvedAt` |
| `ChangeStatusAsync_ResolveByAssignee_SetsResolvedAt` | Przypisany pracownik rozwiązuje zgłoszenie, ustawiane jest `ResolvedAt` |
| `ChangeStatusAsync_ResolveByOtherStaff_ThrowsForbidden` | Inny pracownik nie rozwiąże zgłoszenia → 403 |
| `ChangeStatusAsync_ResolveWhenNotInProgress_ThrowsConflict` | Rozwiązać można tylko zgłoszenie w realizacji → 409 |
| `UpdateAsync_ResolvedTicket_ThrowsConflict` | Rozwiązanego zgłoszenia nie można edytować → 409 |
| `AddCommentAsync_OnResolvedTicket_ThrowsConflict` | Rozwiązanego zgłoszenia nie można komentować → 409 |
| `GetAllAsync_FiltersByStatusAndBuilding` | Filtrowanie listy po statusie i budynku |
| `AddCommentAsync_ToNonExistingTicket_ThrowsNotFound` | Komentarz do nieistniejącego zgłoszenia → 404 |
| `DeleteAsync_OfInProgressTicket_ThrowsConflict` | Nie można usunąć zgłoszenia w realizacji (409) |
| `AssignAsync_WithoutStaff_AssignsStaffMemberAndSetsStatusAssigned` | Automatyczne przypisanie ustawia pracownika, status Assigned i `AssignedAt` |

### AuthorizationTests – logowanie i role (8)

| Test | Co sprawdza |
|------|-------------|
| `CreateEndpoint_IsAllowedForResidentsOnly` | `POST /api/tickets` ma atrybut `[Authorize(Roles = "Resident")]` |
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

### SqlTranslationTests – tłumaczenie zapytań na SQL (20)

Provider InMemory przyjmuje zapytania, których SQL Server nie potrafi przetłumaczyć (tak powstał błąd 500 w `GET /api/reports/summary`: `OrderBy` po projekcji do rekordu DTO wykonanej po `GroupBy`). Dlatego ta klasa buduje `AppDbContext` z providerem SQL Server **bez połączenia z bazą** i wymaga, żeby `ToQueryString()` zwróciło SQL. Zapytania raportów i listy zgłoszeń są zbudowane jako `IQueryable` w klasach `ReportQueries`, `ReportAggregations` i `TicketQueries`, więc testy sprawdzają dokładnie te same zapytania, które wykonuje aplikacja.

| Test | Co sprawdza |
|------|-------------|
| `Summary_ByStatus_Translates`, `Summary_ByBuilding_Translates`, `Summary_ByCategory_Translates`, `Summary_ByStaff_Translates` | Cztery zapytania podsumowania raportu (GROUP BY, funkcja `fn_AvgResolutionHours`) |
| `Rows_WithoutFilters_Translates`, `Rows_WithAllFilters_Translates` | Wiersze widoku `vw_TicketReport` bez filtrów i ze wszystkimi filtrami |
| `Monthly_Created_Translates`, `Monthly_Resolved_Translates`, `Matrix_Cells_Translates`, `Matrix_Axes_Translate` | Raport miesięczny i macierz budynek × kategoria |
| `Buildings_List_Translates`, `Buildings_InUseCheck_Translates` | Lista budynków z pokojami i sprawdzenie, czy budynek ma mieszkańców lub zgłoszenia |
| `Users_Pending_Translates`, `Login_UserLookup_Translates` | Lista oczekujących rejestracji i wyszukanie użytkownika przy logowaniu |
| `Tickets_List_Translates` (5 przypadków), `Tickets_AvailableScope_FiltersNewUnassigned` | Lista zgłoszeń dla każdej roli i zakresu `mine` / `available` ze wszystkimi filtrami |

### BuildingManagementTests – budynki i pokoje (8)

| Test | Co sprawdza |
|------|-------------|
| `DeleteAsync_BuildingWithResidents_ThrowsConflict` | Budynek z mieszkańcami lub zgłoszeniami nie zostaje usunięty (409) |
| `DeleteAsync_EmptyBuilding_RemovesBuildingAndItsRooms` | Pusty budynek jest usuwany razem ze swoimi pokojami |
| `DeleteAsync_MissingBuilding_ThrowsNotFound` | Nieistniejący budynek → 404 |
| `AddRoomAsync_DuplicateNumberInBuilding_ThrowsConflict` | Duplikat numeru pokoju w budynku → 409 |
| `AddRoomAsync_SameNumberInAnotherBuilding_IsAllowed` | Ten sam numer w innym budynku jest dozwolony |
| `AddRoomAsync_FloorOutOfRange_ThrowsBadRequest` | Piętro 31 → 400 |
| `DeleteRoomAsync_RoomWithTickets_ThrowsConflict` | Pokój ze zgłoszeniami nie zostaje usunięty (409) |
| `DeleteRoomAsync_EmptyRoom_IsRemoved` | Pusty pokój jest usuwany |

### RegistrationTests – rejestracja i zatwierdzanie kont (15 przypadków)

| Test | Co sprawdza |
|------|-------------|
| `RegisterAsync_CreatesUnapprovedResident` | Rejestracja tworzy niezatwierdzonego mieszkańca z zahashowanym hasłem |
| `RegisterAsync_DuplicateEmail_ThrowsConflict` | Zajęty e-mail (także w innej wielkości liter) → 409 |
| `RegisterAsync_WeakPassword_ThrowsBadRequest` (4 przypadki) | Hasło za krótkie, bez cyfry albo bez litery → 400 |
| `RegisterAsync_UnknownRoom_ThrowsNotFound` | Nieistniejący pokój → 404 |
| `LoginAsync_BeforeApproval_ThrowsForbidden` | Logowanie przed zatwierdzeniem → 403 z komunikatem o oczekiwaniu |
| `LoginAsync_NotApprovedWithWrongPassword_ThrowsUnauthorized` | Przy złym haśle nadal 401 (stan konta nie jest ujawniany) |
| `ApproveAsync_ThenLogin_Succeeds` | Po zatwierdzeniu logowanie działa |
| `GetPendingAsync_ListsOnlyUnapprovedUsers` | Lista oczekujących zawiera tylko niezatwierdzone konta |
| `RejectAsync_PendingUser_DeletesAccount` | Odrzucenie usuwa konto |
| `RejectAsync_ApprovedUser_ThrowsConflict` | Zatwierdzonego konta nie można odrzucić (409) |
| `ApproveAsync_UnknownUser_ThrowsNotFound` | Nieistniejący użytkownik → 404 |
| `Model_InsertsExplicitFalseInsteadOfDatabaseDefault` | `IsApproved = false` jest zapisywane jawnie, a nie zastępowane domyślną wartością bazy (`true`) |

### StaffTakeTicketTests – branie i przepisywanie zgłoszeń (11)

| Test | Co sprawdza |
|------|-------------|
| `TakeAsync_NewTicket_AssignsItToCurrentStaff` | Pracownik bierze zgłoszenie New – zostaje Assigned do niego |
| `TakeAsync_AlreadyAssignedTicket_ThrowsConflict` | Zgłoszenie już przypisane → 409 |
| `TakeAsync_ByResident_ThrowsForbidden` | Mieszkaniec nie może brać zgłoszeń → 403 |
| `TakeAsync_MissingTicket_ThrowsNotFound` | Nieistniejące zgłoszenie → 404 |
| `GetByIdAsync_StaffCanViewAvailableNewTicket` | Pracownik widzi szczegóły nowego, nieprzypisanego zgłoszenia |
| `GetByIdAsync_StaffCannotViewTicketAssignedToAnotherStaff` | Zgłoszenie innego pracownika → 403 |
| `AddCommentAsync_StaffOnAvailableTicket_ThrowsForbiddenUntilTaken` | Komentować można dopiero po wzięciu zgłoszenia |
| `GetAllAsync_StaffDefaultScope_ReturnsOnlyOwnTickets` | Domyślna lista pracownika to jego zadania |
| `GetAllAsync_StaffAvailableScope_ReturnsOnlyNewUnassigned` | `scope=available` zwraca tylko nowe, nieprzypisane zgłoszenia |
| `AssignAsync_AdminReassignsAssignedTicket` | Administrator przepisuje zgłoszenie Assigned na innego pracownika |
| `AssignAsync_InProgressTicket_ThrowsConflict` | Zgłoszenia w realizacji nie można przepisać (409) |

## 9. Dane testowe

Dane są dodawane migracją `InitialCreate` (`HasData`); hasła kont demo (`Haslo123!`) ustawia migracja `AddUserPasswordHash`, a zatwierdzenie kont – migracja `AddUserApproval` (`IsApproved = 1`).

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

**Zgłoszenia (10):** po 2 w statusie New (kran, ogrzewanie), 2 Assigned (gniazdko – Piotr Nowak, krzesło – Marek Wiśniewski), 2 InProgress (internet – Ewa Zielińska, odpływ prysznica – Piotr Nowak), 3 Resolved (żarówka, kuchnia, szafa) oraz 1 Rejected (telewizor); do tego 8 komentarzy. Dzięki temu każdy krok procesu można pokazać na gotowych danych, np. po zalogowaniu jako Anna Kowalska przypisać zgłoszenie „Cieknący kran w łazience”, jako Piotr Nowak rozpocząć realizację zgłoszenia „Przepalone gniazdko przy biurku”, a następnie oznaczyć jako rozwiązane jego zgłoszenie dotyczące odpływu prysznica.

## 10. Zrzuty ekranu

Lista zgłoszeń (widok administratora):

![Lista zgłoszeń](docs/screenshots/lista-zgloszen.png)

Formularz nowego zgłoszenia:

![Nowe zgłoszenie](docs/screenshots/nowe-zgloszenie.png)

Szczegóły zgłoszenia (komentarze, historia statusów, akcje):

![Szczegóły zgłoszenia](docs/screenshots/szczegoly-zgloszenia.png)

Raport:

![Raport](docs/screenshots/raport.png)

Budynki i kategorie:

![Budynki i kategorie](docs/screenshots/budynki-i-kategorie.png)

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
- [x] Co najmniej 5 endpointów – 28 (sekcja 7)
- [x] Filtrowanie i zmiana statusu – `GET /api/tickets` z filtrami, `PATCH /api/tickets/{id}/status`
- [x] Co najmniej 2 testy – 92 testy (`DormTickets.Tests`)

### Ocena 4.0

- [x] 2 procedury składowane – `sp_AssignTicket`, `sp_ResolveTicket`
- [x] Funkcja – `fn_AvgResolutionHours`
- [x] Trigger – `trg_Tickets_StatusHistory`
- [x] Widok – `vw_TicketReport`
- [x] Pełny proces zgłoszenia – statusy New → Assigned → InProgress → Resolved oraz Rejected
- [x] Raport z kilku tabel – `GET /api/reports/summary` i `/api/reports/tickets`, strona „Raport”
- [x] Co najmniej 5 testów jednostkowych – 92 testy

### Ocena 4.5

- [x] Uwierzytelnianie i autoryzacja (JWT) – `AuthController` (`POST /api/auth/login`, `GET /api/auth/me`), `Services/Auth` (`AuthService`, `JwtTokenService`), kolumna `Users.PasswordHash` (migracja `AddUserPasswordHash`), konfiguracja w `Program.cs`; domyślna polityka wymaga zalogowania, wyjątki tylko dla logowania, rejestracji i listy budynków; strona `/login`, sesja i wylogowanie we frontendzie (`context/AuthProvider.tsx`)
- [x] Co najmniej 2 role z realnymi różnicami w uprawnieniach – Resident / Staff / Admin; `[Authorize(Roles = ...)]` na kontrolerach oraz reguły własności w `TicketService` (autor i pracownik brani z tokenu, nie z body); naruszenie → 403 (tabela w sekcji 1)
- [x] Rozbudowana walidacja i spójna obsługa błędów – DataAnnotations z polskimi komunikatami, walidacja w serwisach (istnienie kategorii i użytkowników, unikalność nazw, reguły statusów), `GlobalExceptionHandler` + `ApiValidation` + `ProblemResponse`: jednolity `ProblemDetails` dla 400/401/403/404/409/500 (sekcja 7.2)
- [x] Logowanie błędów i ważnych działań – Serilog: konsola + pliki `logs/dormtickets-*.log`, żądania HTTP, nieudane logowania, działania na zgłoszeniach z Id użytkownika, błędy w handlerze (sekcja „Logi”)
- [x] Cały proces dostępny z interfejsu – rejestracja i zatwierdzanie kont, logowanie, tworzenie, przypisanie (przez administratora lub wzięcie przez pracownika), przepisanie, realizacja, rozwiązanie, odrzucenie, edycja, usunięcie i komentarze w React, z przyciskami dopasowanymi do roli (strony `TicketListPage`, `TicketFormPage`, `TicketDetailsPage`, `RegisterPage`, `UsersPage`, `FacilitiesPage`)
- [x] Co najmniej 6 testów, w tym przypadki błędne i graniczne – 92 testy (sekcja 8): granice tytułu 4/5/150/151, cudze zgłoszenie (403), pracownik nieprzypisany do zgłoszenia, złe hasło i nieznany e-mail, duplikaty nazw, puste teksty, nieprawidłowy priorytet, słabe hasło przy rejestracji, logowanie przed zatwierdzeniem, usuwanie budynku z mieszkańcami, wzięcie już przypisanego zgłoszenia oraz testy tłumaczenia zapytań na SQL Server
- [x] Bardziej złożony raport z agregacją – `GET /api/reports/monthly` (zgłoszone, rozwiązane, średni czas, % pilnych w podziale na miesiące) i `GET /api/reports/matrix` (budynek × kategoria); strona „Raport” z tabelą i wykresem słupkowym oraz macierzą z sumami
