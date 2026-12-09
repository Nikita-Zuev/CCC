# Лабораторна робота №11 — Розробка REST API за допомогою ASP.NET Core

**Варіант 1: Інтернет-магазин (`OnlineStore`)**

## Що реалізовано

- **`src/OnlineStore.Domain`** — предметна область (`Order`, `OrderItem`, `Product`, `OrderStatus`), доменні події (`OrderPaid`, `OrderCancelled`), потокобезпечний in-memory репозиторій `InMemoryOrderRepository`, сервіс сповіщень `INotificationService` та прикладний сервіс `OrderApplicationService` з лабораторної №10.
- **`src/OnlineStore.Api`** — ASP.NET Core Minimal API з OpenAPI (`/openapi/v1.json`), DTO (`CreateOrderRequest`, `CreateOrderItemRequest`, `OrderResponse`, `OrderItemResponse`), DI-реєстрацією сервісів та маршрутами:
  - `GET /health` — перевірка доступності API (`200 OK`)
  - `GET /orders` та `GET /orders?status=Paid` — список замовлень із підтримкою фільтрації за статусом (`200 OK` / `400 Bad Request`)
  - `GET /orders/{id}` — отримання одного замовлення (`200 OK` / `404 Not Found`)
  - `POST /orders` — створення замовлення через `CreateOrderRequest` (`201 Created` / `400 Bad Request`)
  - `POST /orders/{id}/pay` — оплата замовлення (`200 OK` / `404 Not Found` / `409 Conflict` при повторній оплаті або скасованому замовленні)
  - `POST /orders/{id}/cancel` — скасування замовлення (`200 OK` / `404 Not Found` / `409 Conflict`)
  - `src/OnlineStore.Api/OnlineStore.Api.http` — готовий набір HTTP-запитів для демонстрації.
- **`tests/OnlineStore.Tests`** — інтеграційні тести `WebApplicationFactory<Program>` для всіх маршрутів, OpenAPI, фільтрації, сповіщень і кодів відповіді (`200`, `201`, `400`, `404`, `409`).

## Запуск і перевірка

```bash
dotnet test
dotnet run --project src/OnlineStore.Api
```

Після запуску в середовищі `Development` OpenAPI-документ доступний за адресою:
`http://localhost:5011/openapi/v1.json`

## Відповіді на контрольні питання

1. **Що таке HTTP API та endpoint?** HTTP API — програмний інтерфейс для взаємодії клієнта й сервера поверх протоколу HTTP; endpoint — конкретна комбінація HTTP-методу та маршруту (наприклад, `POST /orders/{id}/pay`).
2. **Коли використовують GET і POST?** `GET` застосовують для безпечного читання ресурсів без зміни стану; `POST` — для створення нових ресурсів або виконання бізнес-дій.
3. **Для чого потрібні 200, 201, 400, 404 та 409?** `200 OK` — успішний запит; `201 Created` — ресурс створено; `400 Bad Request` — помилкові вхідні дані; `404 Not Found` — ресурс не знайдено; `409 Conflict` — конфлікт із поточним станом ресурсу (наприклад, повторна оплата).
4. **Що таке route parameter?** Сегмент URL-шаблону (наприклад, `{id:guid}`), значення якого витягується з адреси й передається в обробник маршруту.
5. **У чому особливості Minimal API?** Лаконічний опис маршрутів через `MapGet`/`MapPost` без окремих класів контролерів, швидкий старт і пряма підтримка DI та OpenAPI.
6. **Для чого створюють request DTO?** Щоб відокремити контракт HTTP-запиту від внутрішньої доменної моделі, контролювати допустимі поля та виконувати валідацію.
7. **Чому не слід надавати клієнту прямий доступ до domain entities?** Щоб запобігти обходу бізнес-інваріантів, неконтрольованій зміні статусів/колекцій (over-posting) та витоку внутрішньої структури.
8. **Як DI використовується в обробниках запитів?** Сервіси реєструються в `builder.Services`, а ASP.NET Core автоматично підставляє їх як параметри лямбда-обробника маршруту.
9. **Що таке OpenAPI?** Стандартний машиночитаний опис (JSON/YAML) маршрутів, DTO, параметрів і відповідей HTTP API (`/openapi/v1.json`).
10. **Чому дані в оперативній пам’яті зникають після перезапуску?** Бо RAM очищується при завершенні процесу сервера; для постійного збереження потрібна БД (лабораторна №12).
11. **Як відтворити HTTP-запит для захисту лабораторної роботи?** Через файл `.http` (`OnlineStore.Api.http`) у VS Code / Visual Studio / Rider, або через `curl` / Postman.
