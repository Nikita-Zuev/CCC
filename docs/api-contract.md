# API-контракт модуля повернень (`Returns API`)

Усі маршрути нового модуля використовують базовий префікс `/returns` та працюють у форматі JSON.

## Перелік маршрутів

| HTTP Method | Route | Призначення | Request DTO | Коди відповідей |
| :--- | :--- | :--- | :--- | :--- |
| `GET` | `/returns` | Список усіх заявок на повернення (підтримує `?status=Pending\|Approved\|Rejected`) | — | `200 OK`, `400 Bad Request` |
| `GET` | `/returns/{id:guid}` | Отримати одну заявку з усіма позиціями | — | `200 OK`, `404 Not Found` |
| `POST` | `/returns` | Створити нову заявку на повернення для оплаченого замовлення | `CreateReturnRequestDto` | `201 Created`, `400 Bad Request`, `404 Not Found`, `409 Conflict` |
| `POST` | `/returns/{id:guid}/items` | Додати товарну позицію до заявки в статусі `Pending` | `AddReturnItemRequestDto` | `200 OK`, `400 Bad Request`, `404 Not Found`, `409 Conflict` |
| `POST` | `/returns/{id:guid}/approve` | Схвалити заявку (вимагає ≥ 1 позиції та статус `Pending`) | `ResolveReturnRequestDto?` | `200 OK`, `400 Bad Request`, `404 Not Found`, `409 Conflict` |
| `POST` | `/returns/{id:guid}/reject` | Відхилити заявку в статусі `Pending` | `ResolveReturnRequestDto?` | `200 OK`, `400 Bad Request`, `404 Not Found`, `409 Conflict` |

## Приклади запитів і відповідей

### `POST /returns`
Request:
```json
{
  "orderId": "11111111-1111-1111-1111-111111111111",
  "reason": "Defective key switch",
  "items": [
    {
      "productName": "Mechanical Keyboard",
      "unitPrice": 2499.00,
      "quantity": 1
    }
  ]
}
```
Success (`201 Created`, header `Location: /returns/{id}`):
```json
{
  "id": "22222222-2222-2222-2222-222222222222",
  "orderId": "11111111-1111-1111-1111-111111111111",
  "reason": "Defective key switch",
  "status": "Pending",
  "decisionNote": null,
  "refundTotal": 2499.00,
  "createdAtUtc": "2026-12-09T09:00:00Z",
  "resolvedAtUtc": null,
  "items": [
    {
      "productName": "Mechanical Keyboard",
      "unitPrice": 2499.00,
      "quantity": 1,
      "total": 2499.00
    }
  ]
}
```

### Помилкові сценарії
- `400 Bad Request`: порожня причина повернення, кількість `<= 0`, ціна `<= 0`, невалідний параметр `status`, або спроба схвалити заявку без позицій.
- `404 Not Found`: неіснуючий `orderId` при створенні або неіснуючий `id` заявки.
- `409 Conflict`: створення заявки для неоплаченого/скасованого замовлення; повторна зміна статусу вже схваленої (`Approved`) або відхиленої (`Rejected`) заявки; додавання позиції до завершеної заявки.
