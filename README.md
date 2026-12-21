# System zgłoszeń dla akademika

Aplikacja internetowa do obsługi zgłoszeń awarii i usterek w akademiku. Projekt zaliczeniowy z przedmiotu *Bazy danych w aplikacjach internetowych* (docelowa ocena: 4.0).

## 1. Opis systemu

### Cel

System umożliwia mieszkańcom akademika zgłaszanie awarii (hydraulika, elektryka, internet, meble itd.), a administracji – przypisywanie zgłoszeń pracownikom, śledzenie postępu prac i tworzenie raportów.

### Użytkownicy i role

W wersji na ocenę 4.0 nie ma logowania. W nagłówku aplikacji wybiera się „aktualnego użytkownika”, a interfejs dopasowuje menu i dostępne akcje do jego roli. Tabela `Users` zawiera rolę, więc uwierzytelnianie (np. JWT) można dodać bez zmiany modelu danych. Uwaga: ograniczenia wynikające z roli są egzekwowane w interfejsie, a API ich nie sprawdza.

| Rola | Co może zrobić |
|------|----------------|
| Mieszkaniec (`Resident`) | Widzi własne zgłoszenia, dodaje nowe zgłoszenia, edytuje własne zgłoszenie dopóki ma status New, komentuje, potwierdza i zamyka rozwiązane zgłoszenie. |
| Pracownik (`Staff`) | Widzi zgłoszenia przypisane do siebie („Moje zadania”), rozpoczyna realizację, oznacza zgłoszenie jako rozwiązane, komentuje. |
| Administrator (`Admin`) | Widzi wszystkie zgłoszenia, dodaje zgłoszenia w imieniu mieszkańca, przypisuje pracownika (ręcznie lub automatycznie), odrzuca, edytuje, usuwa (status New/Rejected) i zamyka zgłoszenia, przegląda raport, zarządza słownikami (budynki, kategorie). |

### Główne funkcjonalności

- zgłoszenia z kategorią, priorytetem (Low / Medium / Urgent), budynkiem i pokojem;
- lista zgłoszeń z filtrami (status, priorytet, budynek, kategoria) i wyszukiwaniem tekstowym;
- szczegóły zgłoszenia: komentarze oraz historia zmian statusu;
- przypisywanie pracownika (ręczne albo automatyczne – do najmniej obciążonego);
- edycja i usuwanie zgłoszeń, walidacja danych i czytelne komunikaty błędów;
- raport zbiorczy (według statusu, budynku, kategorii ze średnim czasem realizacji i pracowników);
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
- Swagger (Swashbuckle) – dokumentacja API

## 3. Struktura repozytorium

```
.
├── docker-compose.yml            # SQL Server 2022
├── backend/
│   ├── DormTickets.sln
│   ├── DormTickets.Api/
│   │   ├── Controllers/          # Tickets, Buildings, Categories, Users, Reports
│   │   ├── Services/             # logika biznesowa, wywołania procedur
│   │   ├── Entities/             # encje i enumy
│   │   ├── Data/                 # AppDbContext, Configurations/, Seed/
│   │   ├── Dtos/                 # DTO i walidacja (DataAnnotations)
│   │   ├── Middleware/           # GlobalExceptionHandler (ProblemDetails)
│   │   └── Migrations/           # InitialCreate, AddDatabaseObjects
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

Wyjątki aplikacyjne: `NotFoundException` → 404, `ConflictException` → 409, `BadRequestException` → 400; błędy walidacji DataAnnotations zwracają 400; pozostałe błędy → 500.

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

2. Utwórz bazę: tabele, dane testowe, procedury, funkcję, trigger i widok:

   ```bash
   cd backend
   dotnet ef database update --project DormTickets.Api
   ```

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

## 7. API

Bazowy adres: `http://localhost:5080`. Statusy są przekazywane jako tekst (np. `"InProgress"`).

| Metoda | Trasa | Opis |
|--------|-------|------|
| GET | `/api/tickets` | Lista zgłoszeń; filtry: `status`, `priority`, `buildingId`, `categoryId`, `assigneeId`, `reporterId`, `search` |
| GET | `/api/tickets/{id}` | Szczegóły zgłoszenia z komentarzami i historią statusów |
| POST | `/api/tickets` | Nowe zgłoszenie (status New); zgłaszającym musi być mieszkaniec |
| PUT | `/api/tickets/{id}` | Edycja tytułu, opisu, kategorii i priorytetu (nie dla Closed/Rejected) |
| DELETE | `/api/tickets/{id}` | Usunięcie zgłoszenia ze statusem New lub Rejected |
| PATCH | `/api/tickets/{id}/status` | Zmiana statusu na InProgress, Resolved lub Rejected (zgodnie z dozwolonymi przejściami) |
| POST | `/api/tickets/{id}/assign` | Przypisanie (`sp_AssignTicket`); bez `staffId` wybierany jest najmniej obciążony pracownik |
| POST | `/api/tickets/{id}/close` | Zamknięcie zgłoszenia Resolved (`sp_CloseTicket`) |
| GET | `/api/tickets/{id}/comments` | Komentarze zgłoszenia |
| POST | `/api/tickets/{id}/comments` | Dodanie komentarza (nie do zgłoszenia Closed) |
| GET | `/api/buildings` | Budynki wraz z pokojami |
| POST | `/api/buildings` | Dodanie budynku (unikalna nazwa) |
| GET | `/api/categories` | Kategorie |
| POST | `/api/categories` | Dodanie kategorii (unikalna nazwa) |
| GET | `/api/users` | Użytkownicy; opcjonalny filtr `role` (Resident, Staff, Admin) |
| GET | `/api/reports/summary` | Podsumowanie: statusy, budynki, kategorie (ze średnim czasem realizacji), pracownicy |
| GET | `/api/reports/tickets` | Wiersze widoku `vw_TicketReport`; filtry: `buildingId`, `categoryId`, `from`, `to` |

## 8. Testy

Projekt `backend/DormTickets.Tests` zawiera 9 testów jednostkowych `TicketService` (xUnit, baza InMemory z danymi testowymi; procedury składowane, których InMemory nie obsługuje, są zastąpione klasą `FakeTicketProcedures`).

| Test | Co sprawdza |
|------|-------------|
| `CreateAsync_WithValidData_CreatesTicketWithStatusNew` | Nowe zgłoszenie dostaje status New i zostaje zapisane |
| `CreateAsync_WithNonExistingCategory_ThrowsNotFound` | Nieistniejąca kategoria → `NotFoundException` |
| `CreateAsync_WhenReporterIsNotResident_ThrowsBadRequest` | Zgłaszającym nie może być pracownik → `BadRequestException` |
| `ChangeStatusAsync_InProgressToResolved_SetsResolvedAt` | Przejście InProgress → Resolved ustawia `ResolvedAt` |
| `ChangeStatusAsync_NewToClosed_ThrowsConflict` | Niedozwolona zmiana statusu → `ConflictException` |
| `GetAllAsync_FiltersByStatusAndBuilding` | Filtrowanie listy po statusie i budynku |
| `AddCommentAsync_ToNonExistingTicket_ThrowsNotFound` | Komentarz do nieistniejącego zgłoszenia → `NotFoundException` |
| `DeleteAsync_OfInProgressTicket_ThrowsConflict` | Nie można usunąć zgłoszenia w realizacji |
| `AssignAsync_WithoutStaff_AssignsStaffMemberAndSetsStatusAssigned` | Automatyczne przypisanie ustawia pracownika, status Assigned i `AssignedAt` |

## 9. Dane testowe

Dane są dodawane migracją `InitialCreate` (`HasData`).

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

**Zgłoszenia (10):** po 2 w statusie New (kran, ogrzewanie), 2 Assigned (gniazdko – Piotr Nowak, krzesło – Marek Wiśniewski), 2 InProgress (internet – Ewa Zielińska, odpływ prysznica – Piotr Nowak), 2 Resolved (żarówka, kuchnia), 1 Closed (szafa) oraz 1 Rejected (telewizor); do tego 8 komentarzy. Dzięki temu każdy krok procesu można pokazać na gotowych danych, np. jako Anna Kowalska przypisać zgłoszenie „Cieknący kran w łazience”, jako Piotr Nowak rozpocząć realizację zgłoszenia „Przepalone gniazdko przy biurku”, a jako Jakub Lewandowski zamknąć rozwiązane zgłoszenie „Zabrudzona kuchnia na piętrze”.

## 10. Zrzuty ekranu

Lista zgłoszeń (widok administratora):

![Lista zgłoszeń](docs/screenshots/lista-zgloszen.png)

Formularz nowego zgłoszenia:

![Nowe zgłoszenie](docs/screenshots/nowe-zgloszenie.png)

Szczegóły zgłoszenia (komentarze, historia statusów, akcje):

![Szczegóły zgłoszenia](docs/screenshots/szczegoly-zgloszenia.png)

Raport:

![Raport](docs/screenshots/raport.png)

Słowniki:

![Słowniki](docs/screenshots/slowniki.png)

Swagger:

![Swagger](docs/screenshots/swagger.png)

## 11. Spełnienie wymagań (ocena 4.0)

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
- [x] Co najmniej 5 endpointów – 17 (sekcja 7)
- [x] Filtrowanie i zmiana statusu – `GET /api/tickets` z filtrami, `PATCH /api/tickets/{id}/status`
- [x] Co najmniej 2 testy – 9 testów (`DormTickets.Tests`)

### Ocena 4.0

- [x] 2 procedury składowane – `sp_AssignTicket`, `sp_CloseTicket`
- [x] Funkcja – `fn_AvgResolutionHours`
- [x] Trigger – `trg_Tickets_StatusHistory`
- [x] Widok – `vw_TicketReport`
- [x] Pełny proces zgłoszenia – statusy New → Assigned → InProgress → Resolved → Closed oraz Rejected
- [x] Raport z kilku tabel – `GET /api/reports/summary` i `/api/reports/tickets`, strona „Raport”
- [x] Co najmniej 5 testów jednostkowych – 9 testów
