ВышМаркет — ДЗ №4 по КПО
Асинхронное межсервисное взаимодействие: маркетплейс «ВышМаркет» с двумя микросервисами — Orders (заказы) и Payments (счета и оплаты). Создание заказа асинхронно запускает оплату через Kafka; даже при дублировании доставки деньги списываются ровно один раз (effectively exactly once).

Запуск
docker compose up --build
Поднимаются: Orders Service (:5020), Payments Service (:5021), API Gateway nginx (:8080), Kafka + Zookeeper, два Postgres (orders-db, payments-db). Миграции применяются автоматически при старте (MigrationRunner).

Swagger сервисов: http://localhost:5020/swagger, http://localhost:5021/swagger. Клиент ходит через gateway: http://localhost:8080/orders и http://localhost:8080/payments.

Сценарий использования (end-to-end)
POST /payments/accounts {"userId": "..."} — создали счёт (один на пользователя).
POST /payments/topup {"userId": "...", "amount": 1000} — пополнили.
POST /orders {"userId": "...", "amount": 150.50} — создали заказ. Ответ приходит сразу со статусом PendingPayment; оплата запускается асинхронно.
GET /orders?userId=... или GET /orders/{id}?userId=... — через секунду-две статус становится Paid (или PaymentFailed при нехватке средств/отсутствии счёта).
Архитектура
Два микросервиса по Clean Architecture (Models / UseCases / Infrastructure / Presentation / Host — как на семинарах), каждый со своей базой Postgres и фоновыми задачами. API Gateway — nginx, только routing: /orders → orders-service, /payments → payments-service. Сервисы не знают друг о друге: общение только через Kafka (topics orders.created, payments.results), у каждого своя consumer-группа и свой offset.

Orders Service
POST /orders — создание заказа. В ОДНОЙ транзакции БД: insert заказа + insert outbox-сообщения (Transactional Outbox). Фоновый OutboxProcessorJob раз в секунду публикует незобработанные outbox-сообщения в Kafka (orders.created, ключ — MessageId) и помечает их обработанными.
GET /orders?userId, GET /orders/{id}?userId — список/статус заказа.
Консьюмер payments.results: ручной коммит offset (EnableAutoCommit=false) — at-least-once; статус заказа обновляется идемпотентно (повторный PaymentResult не меняет финальный статус).
Payments Service
POST /payments/accounts — счёт (unique на user_id, повтор → 409), POST /payments/topup — пополнение атомарным инкрементом, GET /payments/balance — баланс.
Консьюмер orders.created: ручной коммит offset; обработка идемпотентна (Transactional Inbox): в одной транзакции — CAS-списание UPDATE accounts SET balance = balance - amount WHERE id = ... AND balance >= amount, запись Transaction (unique по order_id), запись ProcessedMessage (unique по message_id) и outbox-сообщение с результатом (Transactional Outbox). Фоновая задача публикует результаты в payments.results.
Паттерны отказоустойчивости (что защищает система)
At-least-once доставка: консьюмеры Kafka с EnableAutoCommit=false — offset коммитится только после успешной обработки. Упавший после обработки, но до коммита сервис получит сообщение повторно — и это нормально, потому что обработка идемпотентна.
Никаких потерь при сбое обработки: если обработка сообщения упала (БД недоступна, неожиданная ошибка), консьюмер НЕ пропускает его и НЕ коммитит offset мимо него: выполняется Seek назад на позицию упавшего сообщения, и после экспоненциальной паузы (100 мс → 5 с) попытка повторяется. Сообщение не может быть «похоронено» успешным коммитом следующего за ним. DI-scope создаётся в using — утечки ресурсов при бесконечных ретраях нет.
Effectively exactly once при списании — тройная защита:
Inbox: уникальный message_id — дубль сообщения игнорируется;
Unique order_id в transactions: брокер может доставить одно событие дважды с РАЗНЫМИ MessageId (например, outbox переопубликовал) — inbox такой дубль не отсечёт, поэтому перед списанием явно проверяется «за этот заказ уже списывали?» и дубль с чужим MessageId коротко замыкается без ошибок и бесконечных ретраев; констрейнт при этом остаётся последней линией защиты на случай гонки;
CAS-списание одной инструкцией: UPDATE ... WHERE balance >= amount — параллельные пополнения/списания не создают коллизий и не ломают учёт, отрицательный баланс невозможен.
Transactional Outbox (в обоих сервисах): бизнес-данные и сообщение фиксируются атомарно. Нет проблемы «записали в БД, но не отправили в Kafka» (и наоборот): фоновая задача гарантирует публикацию; если она упала после отправки, но до пометки — сообщение уйдёт повторно, получатель дедуплицирует.
Конкурентный захват outbox (масштабирование по горизонтали): фоновая задача берёт строки SELECT ... FOR UPDATE SKIP LOCKED внутри транзакции. Несколько реплик сервиса одновременно выгребают outbox, но каждый экземпляр захватывает только незалоченные строки — одна запись не публикуется дважды, никто не ждёт чужих блокировок. Проверено двумя живыми экземплярами Orders (20 заказов, 0 зависших записей, ровно 20 списаний).
Идемпотентные обработчики: повторная доставка PaymentResult не меняет финальный статус заказа; повторный order-created не списывает деньги второй раз.
Как проверить дедупликацию (демо-сценарий)
Создайте счёт, пополните на 1000.
Создайте заказ на 150.50 → статус станет Paid, баланс 849.50.
Симуляция дубля: остановите payments-service СРАЗУ после создания заказа (до обработки), затем запустите снова — сообщение будет прочитано повторно, но обработано один раз: баланс изменится ровно на 150.50, в transactions одна запись по order_id.
Дубль с чужим MessageId: отправьте в orders.created вручную (kafka-console-producer) то же событие о том же order_id, но с новым ключом-messageId — обработчик увидит уже существующее списание по order_id и молча проигнорирует: баланс не изменится.
kafka-console-consumer (или Kafbat UI) показывает повторную доставку — деньги списаны один раз.
Хранилища
Каждый сервис — своя база Postgres (схемы orders, payments). Миграции EF Core генерируются локально (dotnet ef migrations add InitialCreate -p .../Infrastructure.csproj), применяются при старте контейнера MigrationRunner-ом. Таблицы: orders, outbox_messages (×2), accounts, transactions, processed_messages.

Роль ИИ
ИИ использовался для комментариев, ридми,, Dockerfile, docker-compose, Postman, а также исправлении логических ошибок
