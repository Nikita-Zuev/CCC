# Release v1.0.0 — OnlineStore Orders & Returns API

## Основні можливості випуску

- **ASP.NET Core 10 Minimal API** з OpenAPI (`/openapi/v1.json`) та чітким поділом шарів (`Domain` -> `Application Service` -> `Minimal API` + `EF Core 10` / `SQLite`).
- **Модуль замовлень (`/orders`)**: створення, перегляд, фільтрація `?status=`, оплата, скасування, збереження у SQLite (`Orders` 1→N `OrderLines`).
- **Модуль заявок на повернення (`/returns`)**:
  - `GET /returns` (+ `?status=Pending|Approved|Rejected`)
  - `GET /returns/{id}`
  - `POST /returns` (прив’язка до оплаченого замовлення)
  - `POST /returns/{id}/items`
  - `POST /returns/{id}/approve` (перевірка наявності позицій)
  - `POST /returns/{id}/reject` (незмінність остаточного статусу `409 Conflict`)
- **База даних SQLite + міграції EF Core**: `InitialCreate` та `AddReturnsModule`.
- **Автоматизоване тестування (16 тестів xUnit)**: модульні тести домену + інтеграційні тести HTTP API з перевіркою збереження даних після перезапуску сервера.
- **CI (GitHub Actions)**: автоматичне виконання `dotnet restore`, `dotnet build --configuration Release` та `dotnet test --configuration Release` у `.github/workflows/dotnet.yml`.

## Чеклист для захисту проєкту (5–7 хв)

1. Показати проблему та ER-схему сутностей у `docs/project-plan.md`.
2. Виконати 2 успішні запити (`POST /returns`, `POST /returns/{id}/approve`) та 1 запит із очікуваною помилкою (`400 Bad Request` на порожню заявку або `409 Conflict` на повторне рішення) через `OnlineStore.Api.http`.
3. Перезапустити API та показати збереження заявки у SQLite через `GET /returns/{id}`.
4. Показати `dotnet test` (16/16 passed) та зелений workflow `.github/workflows/dotnet.yml` у GitHub Actions.
5. Показати Git Issues (`docs/issues.md`), гілки/PR/коміти (`git log --graph --oneline --decorate`) та тег `v1.0.0` / GitHub Release.
