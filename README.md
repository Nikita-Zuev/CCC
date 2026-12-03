# Лабораторна робота №10

Варіант 1 — інтернет-магазин. Реалізовано `OrderApplicationService`, інтерфейс `INotificationService` та дві реалізації: консольну й in-memory. Залежності передаються через конструктор і реєструються в Generic Host DI-контейнері. Сервіс використовує `ILogger<OrderApplicationService>` для двох `Information` та `Warning` у помилковому сценарії.

## SOLID

- SRP: `Order` перевіряє правила замовлення, `OrderApplicationService` координує оплату, а notification-сервіси відповідають лише за доставку повідомлення.
- DIP/OCP: прикладний сервіс залежить від `INotificationService`; реалізацію можна замінити на `InMemoryNotificationService` без зміни сервісу.
- Service Locator не використовується в предметних класах; `GetRequiredService` викликається лише в точці входу.

## Запуск

```bash
dotnet test
dotnet run --project src/Lab10.App
```

Створено на основі доменної моделі `Lab09Variant1`.
