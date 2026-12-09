# Лабораторна робота №12 — Робота з базою даних через Entity Framework Core

**Варіант 1: Інтернет-магазин (`OnlineStore`)**

## Що реалізовано

- Підключено **Entity Framework Core 10** та **SQLite** (`Microsoft.EntityFrameworkCore.Sqlite`, `Microsoft.EntityFrameworkCore.Design`).
- Створено `OnlineStoreDbContext` (Scoped у DI) і дві пов’язані сутності збереження зі зв’язком **один-до-багатьох (`1 -> N`)**:
  - `OrderRow` (`Id`, `CustomerId`, `Status`, `CreatedAtUtc`, `PaidAtUtc`, `Lines`)
  - `OrderLineRow` (`Id`, `OrderRowId` FK, `ProductName`, `Quantity`, `UnitPrice`)
- Інкапсуляція доменних сутностей у `OnlineStore.Domain` збережена без відкриття `public set`; перетворення виконує `OrderPersistenceMapper`.
- Налаштовано рядок підключення `ConnectionStrings:Default` у `appsettings.json` (`Data Source=onlinestore.db`).
- Створено початкову міграцію `InitialCreate` у `src/OnlineStore.Api/Migrations/` та застосовано її до SQLite.
- Усі маршрути (`GET /orders`, `GET /orders?status=Paid`, `GET /orders/{id}`, `POST /orders`, `POST /orders/{id}/pay`, `POST /orders/{id}/cancel`) працюють асинхронно через `OnlineStoreDbContext` (`AsNoTracking()`, `Include`, `ToListAsync`, `FirstOrDefaultAsync`, `SaveChangesAsync`, `CancellationToken`).
- Виконано додаткове завдання: `AsNoTracking()` для запитів читання та фільтрація `?status=` через LINQ to Entities.
- Автотест `CreatedOrderAndMultipleLines_PersistAcrossApiRestart` підтверджує збереження замовлення й кількох його позицій у SQLite після повного перезапуску API.
- У `.gitignore` виключено `*.db`, `*.db-shm`, `*.db-wal`, але збережено каталог `Migrations/`.

## Команди запуску та міграцій

```bash
dotnet ef database update --project src/OnlineStore.Api
dotnet test
dotnet run --project src/OnlineStore.Api
```

## Відповіді на контрольні питання

1. **Що таке ORM та EF Core?** ORM (Object-Relational Mapping) зіставляє класи мови програмування з таблицями реляційної БД; EF Core — офіційна ORM для .NET.
2. **Для чого потрібні `DbContext` і `DbSet<T>`?** `DbContext` керує з’єднанням, відстеженням змін і транзакціями; `DbSet<T>` представляє таблицю/колекцію записів певного типу для LINQ-запитів і запису.
3. **Що таке первинний та зовнішній ключ?** Primary Key (PK) унікально ідентифікує рядок таблиці; Foreign Key (FK) посилається на PK батьківської таблиці й забезпечує цілісність зв’язку.
4. **Як описати зв’язок один-до-багатьох?** У батьківському класі (`OrderRow`) додати колекцію `List<OrderLineRow> Lines`, а в дочірньому (`OrderLineRow`) — властивість зовнішнього ключа `OrderRowId` і налаштувати `HasMany(...).WithOne(...).HasForeignKey(...)`.
5. **Яке призначення міграцій?** Версіонований код (C#), що описує зміни схеми БД та дозволяє відтворювати структуру таблиць у різних середовищах.
6. **Чим `migrations add` відрізняється від `database update`?** `migrations add` генерує файли міграції в коді проєкту, а `database update` виконує SQL-скрипти міграцій у самій базі даних.
7. **Які методи EF Core використовують для асинхронного читання?** `ToListAsync`, `FirstOrDefaultAsync`, `SingleOrDefaultAsync`, `AnyAsync`, `CountAsync`.
8. **Що виконує `SaveChangesAsync`?** Формує SQL-команди (`INSERT`/`UPDATE`/`DELETE`) для всіх відстежуваних змін у `DbContext` і виконує їх у транзакції асинхронно.
9. **Для чого використовують `Include`?** Для eager loading пов’язаних сутностей (наприклад, завантаження позицій `Lines` разом із замовленням `OrderRow` в одному запиті).
10. **Чому `DbContext` у Web API зазвичай реєструють як `Scoped`?** Бо `DbContext` не потокобезпечний; один екземпляр на один HTTP-запит ізолює відстеження змін та коректно звільняє ресурси після завершення запиту.
11. **Чому не варто відкривати всі setters у domain entities заради EF Core?** Щоб не порушити інкапсуляцію й бізнес-інваріанти домену (щоб не можна було обійти перевірки `Pay()` чи `AddItem()`).
12. **Які файли бази даних слід виключити з Git, а які залишити?** Слід залишити файли міграцій (`Migrations/`), а локальні файли БД (`*.db`, `*.db-shm`, `*.db-wal`) додати до `.gitignore`.
