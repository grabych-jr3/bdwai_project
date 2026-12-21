# System zgłoszeń dla akademika

Aplikacja internetowa do obsługi zgłoszeń w akademiku. Mieszkańcy zgłaszają awarie i usterki, administrator przypisuje do nich pracowników, a pracownicy realizują zgłoszenia i na bieżąco je komentują.

## Technologie

- ASP.NET Core 10 (Web API)
- Entity Framework Core
- SQL Server 2022 w Dockerze
- React + TypeScript (Vite)

## Uruchomienie

1. Uruchom bazę danych:

   ```bash
   docker compose up -d
   ```

2. Uruchom backend:

   ```bash
   cd backend
   dotnet run --project DormTickets.Api
   ```

3. Uruchom frontend:

   ```bash
   cd frontend
   npm install
   npm run dev
   ```
