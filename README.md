# OnlineStore — Web API (Лабораторні роботи №11–15, Варіант 1)

**Предметна область:** Інтернет-магазин — керування замовленнями (`Orders`) та заявками на повернення товарів (`Returns`).
**Команда / Виконавець:** Індивідуальне виконання (1 студент, Варіант 1).
**Версія релізу:** `v1.0.0`

---

## 1. Функціональність та бізнес-правила

### Модуль замовлень (`Orders` — ЛР №11–12)
- Створення замовлень (`Order` 1→N `OrderLine`), перегляд списку з фільтрацією `?status=`, перегляд за ID, оплата та скасування.
- Доменні інваріанти: оплату можна провести лише для створеного замовлення з позиціями; повторна оплата або оплата скасованого замовлення повертає `409 Conflict`.

### Новий модуль заявок на повернення (`Returns` — ЛР №13–15)
- Сутності: `ReturnRequest` 1→N `ReturnItem` із посиланням на оплачене замовлення `OrderId`.
- Можливості: створення заявки, додавання позицій повернення, перегляд списку (`?status=Pending|Approved|Rejected`), перегляд деталей, схвалення (`approve`) та відхилення (`reject`).
- Основні бізнес-правила:
  1. Не можна схвалити заявку без позицій (`400 Bad Request`).
  2. Не можна повторно змінити остаточний статус (`Approved` / `Rejected`) або додати позиції до завершеної заявки (`409 Conflict`).
  3. Заявку на повернення можна створити лише для існуючого (`404 Not Found`) оплаченого (`409 Conflict`) замовлення.

## 2. Структура проєкту

```text
OnlineStore/
├── OnlineStore.slnx
├── .github/workflows/dotnet.yml   # CI workflow (GitHub Actions)
├── docs/
│   ├── project-plan.md            # План, ER-схема, MVP, розподіл задач (ЛР №13)
│   ├── api-contract.md            # Детальний контракт Returns API (ЛР №13)
│   ├── issues.md                  # Шаблони Git Issues (ЛР №13)
│   ├── lab14-notes.md             # Нотатки та контрольні питання ЛР №14
│   └── release-v1.0.0.md          # Опис релізу v1.0.0 та чеклист захисту (ЛР №15)
├── src/
│   ├── OnlineStore.Domain/        # Доменні сутності, інваріанти, події
│   └── OnlineStore.Api/           # ASP.NET Core Minimal API, EF Core 10, SQLite, Migrations
└── tests/
    └── OnlineStore.Tests/         # xUnit модульні та інтеграційні тести (16 тестів)
```

## 3. Залежності та локальний запуск

### Необхідні інструменти
- [.NET 10 SDK](https://dotnet.microsoft.com/download/dotnet/10.0)
- `dotnet-ef` версії `10.*` (`dotnet tool install --global dotnet-ef --version "10.*"`)

### Крок 1. Відновлення пакетів та застосування міграцій SQLite

```bash
dotnet restore
dotnet ef database update --project src/OnlineStore.Api
```

### Крок 2. Збірка та запуск тестів

```bash
dotnet build --configuration Release --no-restore
dotnet test --configuration Release --no-build
```

### Крок 3. Запуск Web API

```bash
dotnet run --project src/OnlineStore.Api
```

- Базова адреса (Development): `http://localhost:5011`
- OpenAPI-документ: `http://localhost:5011/openapi/v1.json`
- Готові запити для демонстрації: [src/OnlineStore.Api/OnlineStore.Api.http](src/OnlineStore.Api/OnlineStore.Api.http)

## 4. Приклади HTTP-запитів

### Створення й оплата замовлення
```bash
curl -X POST http://localhost:5011/orders \
  -H "Content-Type: application/json" \
  -d '{"customerId":"11111111-1111-1111-1111-111111111111","items":[{"productName":"Mechanical Keyboard","price":2499.00,"quantity":1}]}'

curl -X POST http://localhost:5011/orders/<ORDER_ID>/pay
```

### Створення, наповнення та схвалення заявки на повернення
```bash
# Створити заявку на повернення (201 Created)
curl -X POST http://localhost:5011/returns \
  -H "Content-Type: application/json" \
  -d '{"orderId":"<ORDER_ID>","reason":"Defective key switch"}'

# Спроба схвалити порожню заявку (400 Bad Request)
curl -X POST http://localhost:5011/returns/<RETURN_ID>/approve \
  -H "Content-Type: application/json" -d '{"note":"Empty check"}'

# Додати позицію до повернення (200 OK)
curl -X POST http://localhost:5011/returns/<RETURN_ID>/items \
  -H "Content-Type: application/json" \
  -d '{"productName":"Mechanical Keyboard","unitPrice":2499.00,"quantity":1}'

# Схвалити заявку (200 OK)
curl -X POST http://localhost:5011/returns/<RETURN_ID>/approve \
  -H "Content-Type: application/json" -d '{"note":"Defect verified"}'

# Повторна зміна фінального статусу (409 Conflict)
curl -X POST http://localhost:5011/returns/<RETURN_ID>/reject \
  -H "Content-Type: application/json" -d '{"note":"Too late"}'

# Отримати схвалені заявки (200 OK, дані зберігаються після перезапуску API)
curl http://localhost:5011/returns?status=Approved
```

## 5. CI (GitHub Actions) та Release `v1.0.0`

Файл [.github/workflows/dotnet.yml](.github/workflows/dotnet.yml) автоматично виконує `dotnet restore`, `dotnet build --configuration Release --no-restore` і `dotnet test --configuration Release --no-build` на кожен `push` або `pull_request` у гілку `main`.

Щоб опублікувати реліз на GitHub після `git push origin main --tags`, створіть GitHub Release для тега `v1.0.0`, використавши текст із [docs/release-v1.0.0.md](docs/release-v1.0.0.md).

## 6. Відповіді на контрольні питання (Лабораторна №15)

1. **Що таке Continuous Integration і для чого її використовують?** CI — практика автоматичної збірки й тестування проєкту після кожного коміту або Pull Request для раннього виявлення помилок інтеграції.
2. **Коли запускається workflow у вашому репозиторії?** На подіях `push` у гілку `main` та `pull_request`, спрямованому в `main`.
3. **Що роблять `dotnet restore`, `dotnet build` і `dotnet test`?** `restore` завантажує NuGet-залежності; `build` компілює проєкти (у `Release`); `test` виконує автоматизовані тести xUnit і повертає ненульовий код виходу у разі провалу.
4. **Як GitHub Actions повідомляє про помилку?** Позначає крок і job червоним статусом (`failed`), зупиняє пайплайн, показує логи помилки у вкладці Actions і блокує статус-чек у Pull Request.
5. **Яке призначення `README`?** Дати новому розробнику чи викладачу повну інструкцію: про що проєкт, які залежності потрібні, як застосувати міграції, запустити API, тести та відтворити запити.
6. **Чим Git tag відрізняється від GitHub Release?** Git tag — це позначка конкретного коміту в Git (`v1.0.0`), а GitHub Release — сторінка випуску поверх тега з описом змін (release notes), артефактами й посиланнями для завантаження.
7. **Які правила предметної області реалізує ваш проєкт?** Оплата лише створеного непорожнього замовлення без повторної оплати; створення повернення лише для оплаченого замовлення; заборона схвалення порожньої заявки на повернення та заборона повторної зміни остаточного статусу (`Approved`/`Rejected`).
8. **Яку функціональність реалізували особисто ви?** Увесь цикл модуля повернень (`ReturnRequest`/`ReturnItem`, EF Core міграція `AddReturnsModule`, 6 маршрутів `/returns`, 16 автотестів, GitHub Actions CI, документація та реліз `v1.0.0`).
9. **Які обмеження залишилися у версії `v1.0.0`?** Немає фронтенд-інтерфейсу, автентифікації/ролей користувачів, зовнішньої інтеграції з платіжним шлюзом та перевірки кількості поверненого товару проти сумарної кількості за кількома частковими поверненнями.
