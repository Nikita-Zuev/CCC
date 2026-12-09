# Git Issues — План задач мініпроєкту (Лабораторна №13)

Нижче наведено 3 базові задачі (Issues) із відповідальними, описом і критеріями приймання для перенесення у вкладку **GitHub Issues** репозиторію.

---

## Issue #1: Проєктування моделі збереження та міграції EF Core для повернень
- **Відповідальний:** Студент (Варіант 1)
- **Мітки:** `database`, `ef-core`, `lab-14`
- **Гілка:** `feature/domain-rules`
- **Опис:**
  Створити сутності збереження `ReturnRequestRow` та `ReturnItemRow` зі зв’язком `1 -> N` і зовнішнім ключем на `Orders`, додати їх у `OnlineStoreDbContext` та згенерувати міграцію EF Core (`AddReturnsModule`).
- **Критерії приймання:**
  - [ ] У `OnlineStoreDbContext` додано `DbSet<ReturnRequestRow>` і `DbSet<ReturnItemRow>`.
  - [ ] Налаштовано первинні й зовнішні ключі (FK `ReturnRequestRowId`, FK `OrderId`).
  - [ ] Міграція успішно створюється (`dotnet ef migrations add`) та застосовується до SQLite (`dotnet ef database update`).
  - [ ] Інкапсуляція доменних класів у `OnlineStore.Domain` не порушена.

---

## Issue #2: Реалізація предметної логіки `ReturnRequest` та API-маршрутів `/returns`
- **Відповідальний:** Студент (Варіант 1)
- **Мітки:** `domain`, `api`, `lab-14`
- **Гілка:** `feature/api-endpoints`
- **Опис:**
  Реалізувати доменні класи `ReturnRequest` і `ReturnItem`, прикладний сервіс та 6 HTTP-маршрутів (`GET /returns`, `GET /returns/{id}`, `POST /returns`, `POST /returns/{id}/items`, `POST /returns/{id}/approve`, `POST /returns/{id}/reject`) із DTO та кодами `200`, `201`, `400`, `404`, `409`.
- **Критерії приймання:**
  - [ ] Реалізовано бізнес-правило: не можна схвалити порожню заявку (`400 Bad Request`).
  - [ ] Реалізовано бізнес-правило: не можна змінити остаточний статус `Approved`/`Rejected` (`409 Conflict`).
  - [ ] Заявка створюється лише для оплаченого замовлення (`404`/`409`).
  - [ ] Дані зберігаються у SQLite та доступні після перезапуску API.
  - [ ] Оновлено `.http`-файл для демонстрації всіх сценаріїв.

---

## Issue #3: Автоматизоване тестування (xUnit), CI (GitHub Actions) та реліз v1.0.0
- **Відповідальний:** Студент (Варіант 1)
- **Мітки:** `tests`, `ci`, `release`, `lab-14`, `lab-15`
- **Гілка:** `feature/data-and-tests`, `project/15-ci-release`
- **Опис:**
  Покрити модульною та інтеграційною перевіркою позитивні й негативні сценарії `ReturnRequest` (у тому числі збереження після перезапуску API), налаштувати GitHub Actions workflow `.github/workflows/dotnet.yml`, оновити `README.md` і підготувати реліз `v1.0.0`.
- **Критерії приймання:**
  - [ ] Написано не менше 4 (фактично 10+) модульних і інтеграційних тестів xUnit за схемою Arrange–Act–Assert.
  - [ ] `dotnet build --configuration Release` та `dotnet test --configuration Release` проходять без помилок.
  - [ ] Створено `.github/workflows/dotnet.yml` для `push`/`pull_request` у `main`.
  - [ ] Оновлено `README.md` та створено Git tag `v1.0.0`.
