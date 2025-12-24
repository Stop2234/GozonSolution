# DZ4 — Микросервисы Orders + Payments + API Gateway (C# / .NET 8) + RabbitMQ + PostgreSQL

Проект реализует сценарий оформления заказа с асинхронной оплатой через брокер сообщений RabbitMQ.

- Доставка сообщений: **at-least-once**
- Гарантия «списание денег строго 1 раз»: **Transactional Inbox (дедуп по EnvelopeId)**
- Надёжная публикация событий: **Transactional Outbox**

## Архитектура

Сервисы:
- **API Gateway (YARP)** — проксирует запросы на сервисы
- **OrdersService**
  - REST: создание/просмотр заказов
  - БД: таблицы `Tickets` (заказы), `DispatchBox` (outbox)
  - Фон: `OrdersOutboxPump` публикует `ChargeOrderRequested` в RabbitMQ
  - Консьюмер: `ChargeResultConsumer` читает `ChargeOrderResult` и обновляет статус заказа
- **PaymentsService**
  - REST: кошелёк (создать, пополнить, баланс)
  - БД: `Wallets`, `Inbox` (дедуп), `DispatchBox` (outbox)
  - Консьюмер: `ChargeRequestConsumer` читает `ChargeOrderRequested`, списывает деньги (1 раз), пишет результат в outbox
  - Фон: `PaymentsOutboxPump` публикует `ChargeOrderResult` в RabbitMQ

Очереди RabbitMQ:
- `q.charge.requests` — запросы на списание денег
- `q.charge.results` — результат оплаты (успех/ошибка)

Статусы заказа:
- `NEW` — только создан
- `FINISHED` — оплата успешна
- `CANCELLED` — оплата отклонена (нет денег / нет кошелька)

## Требования

- .NET SDK 8 (для локальной разработки)
- Docker Desktop
- (опционально) VS Code / Visual Studio

## Запуск через Docker

В корне репозитория:

```powershell
docker compose up --build

Скрины работы есть в отдельной папке репозитория

Orders: http://localhost:8080/orders/swagger

Payments: http://localhost:8080/payments/swagger