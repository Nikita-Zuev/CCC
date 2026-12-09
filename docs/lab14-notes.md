# Нотатки та контрольні питання — Лабораторна робота №14

## Реалізований модуль (`Returns`)

- Доменні класи `ReturnRequest`, `ReturnItem`, `ReturnStatus` (`src/OnlineStore.Domain/ReturnRequest.cs`) із повною інкапсуляцією й бізнес-правилами.
- Сутності збереження `ReturnRequestRow` та `ReturnItemRow` (`src/OnlineStore.Api/Data/ReturnRequestRow.cs`) зі зв’язком `1 -> N` і зовнішнім ключем на `Orders`, міграція `AddReturnsModule`.
- Прикладний сервіс `ReturnApplicationService` (`src/OnlineStore.Api/Services/ReturnApplicationService.cs`) та 6 маршрутів Minimal API (`src/OnlineStore.Api/Endpoints/ReturnEndpoints.cs`):
  - `GET /returns` (+ `?status=`)
  - `GET /returns/{id}`
  - `POST /returns`
  - `POST /returns/{id}/items`
  - `POST /returns/{id}/approve`
  - `POST /returns/{id}/reject`
- Модульні тести `ReturnRequestDomainTests` (без БД) та інтеграційні тести `ReturnsApiTests` (із реальним SQLite і перевіркою після перезапуску API).

## Відповіді на контрольні питання (Лабораторна №14)

1. **У якому класі реалізовано основне бізнес-правило і чому?** У доменному класі `ReturnRequest` (методи `Approve`, `Reject`, `AddItem`), щоб інваріанти виконувалися незалежно від HTTP-шару чи бази даних і могли тестуватися без вебсервера.
2. **Для чого використовується request DTO?** Щоб приймати лише дозволені поля від клієнта (`CreateReturnRequestDto`, `AddReturnItemRequestDto`, `ResolveReturnRequestDto`) і не відкривати внутрішню структуру домену чи БД.
3. **Чим 400 відрізняється від 409?** `400 Bad Request` позначає некоректні вхідні дані або порушення базових умов валідації (наприклад, порожня причина чи схвалення порожньої заявки), а `409 Conflict` — конфлікт із поточним станом ресурсу (наприклад, повторне схвалення вже завершеної заявки або повернення неоплаченого замовлення).
4. **Навіщо потрібна міграція EF Core?** Для версіонованого створення й оновлення таблиць (`ReturnRequests`, `ReturnItems`) та зовнішніх ключів у SQLite.
5. **Як перевірити збереження даних після перезапуску API?** Зупинити сервер після `POST /returns` і `POST /returns/{id}/approve`, запустити його повторно й виконати `GET /returns/{id}` — або запустити автотест `CreateAddItemsApprove_PersistsAcrossRestart_AndBlocksRepeatDecision`.
6. **Які позитивні та негативні сценарії покриті тестами?** Позитивні: створення заявки, додавання позиції, схвалення з подією, відхилення, фільтрація за статусом, збереження після рестарту. Негативні: схвалення без позицій (`400`), повторна зміна фінального статусу (`409`), додавання позиції до відхиленої заявки (`409`), невалідні аргументи (`400`), неіснуюче/неоплачене замовлення (`404`/`409`).
7. **Чому не слід змінювати private поля предметних класів заради EF Core?** Щоб уникнути обходу бізнес-правил через `public set`; для цього використано окремі класи збереження `*Row` і мапер `ReturnPersistenceMapper`.
8. **Як команда вирішувала конфлікти змін під час merge?** Розбиттям на незалежні гілки (`feature/domain-rules`, `feature/data-and-tests`, `feature/api-endpoints`), чітким API-контрактом із ЛР №13 та послідовним об’єднанням через PR у `main` із прогоном `dotnet test`.
