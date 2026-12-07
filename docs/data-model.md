# Модель данных: «GPS Траты»

Логическая модель построена по словарю [`vision.md`](./vision.md) и требованиям `ФТ-01` – `ФТ-12`, `БП-1` – `БП-7`. Схема ниже задаёт контракт сущностей и реляционных ограничений, а не утверждает конкретный поставщик SQL-БД. Любые изменения полей, связей или ограничений согласуются через Архитектора и Заказчика до изменения кода.

## 1. Логическая модель

```mermaid
erDiagram
  TRIP ||--|{ PARTICIPANT : "включает"
  PARTICIPANT ||--o| PARTICIPANT_PROFILE : "имеет"
  TRIP ||--o{ EXPENSE : "содержит"
  PARTICIPANT ||--o{ EXPENSE : "оплачивает"
  EXPENSE ||--|{ EXPENSE_SHARE : "распределяется на"
  PARTICIPANT ||--o{ EXPENSE_SHARE : "несёт долю"

  TRIP {
    uuid id PK
    string title "1..100 символов"
    uuid admin_participant_id FK
    datetime created_at
  }
  PARTICIPANT {
    uuid id PK
    uuid trip_id FK
    string display_name "уникально в поездке"
    string kind "registered | virtual"
    string identity_subject "nullable; для зарегистрированного"
    datetime created_at
  }
  PARTICIPANT_PROFILE {
    uuid participant_id PK, FK
    string settlement_mode "sbp | cash"
    string phone_e164 "nullable"
    string bank_name "nullable"
    bool consent_given
    datetime updated_at
  }
  EXPENSE {
    uuid id PK
    uuid trip_id FK
    uuid payer_participant_id FK
    string title
    decimal amount "numeric(12,2), > 0"
    string currency "RUB | USD"
    string division_mode "equal | manual"
    date expense_date
    datetime created_at
  }
  EXPENSE_SHARE {
    uuid id PK
    uuid trip_id FK
    uuid expense_id FK
    uuid participant_id FK
    decimal share_amount "numeric(12,2), >= 0"
    bool is_remainder_recipient
  }
```

| Сущность | Назначение и ограничения | Требования |
|---|---|---|
| `Trip` (Поездка) | Название длиной `1..100`; имеет ровно одного администратора из собственного состава участников | ФТ-01, ФТ-04 |
| `Participant` (Участник) | Принадлежит одной поездке; имя уникально в поездке; тип `registered` или `virtual`. Виртуальный участник не имеет `identity_subject`, не может быть плательщиком | ФТ-01 – ФТ-04, БП-3, БП-6 |
| `ParticipantProfile` (Профиль) | Не более одного профиля участника. Способ `sbp` требует E.164, банк и согласие; виртуальному участнику профиль с безналичными реквизитами не создаётся | ФТ-05, ФТ-12, БП-4, БП-7 |
| `Expense` (Расход) | Принадлежит поездке; плательщик — зарегистрированный участник той же поездки; сумма положительная, до двух знаков; валюта только RUB/USD | ФТ-06, ФТ-09, ФТ-10, БП-1, БП-3 |
| `ExpenseShare` (Доля) | Уникальна для пары расход/участник; сумма неотрицательна. Сумма всех долей расхода равна сумме расхода; доли после создания неизменяемы | ФТ-07 – ФТ-09, БП-2, БП-5 |

`identity_subject` — ссылка на субъект аутентификации, не секрет и не средство аутентификации. Конкретный провайдер и его идентификатор должны быть согласованы отдельно. Сальдо и оптимизированные переводы вычисляются из расходов и долей и как отдельные записи не хранятся.

## 2. Связи и бизнес-ограничения

- Поездка содержит администратора и ноль или более других участников; при создании администратора добавляют в поездку в той же транзакции.
- Расход содержит плательщика и одну или более долей. Плательщик и каждый участник доли должны принадлежать этой же поездке.
- Участник может иметь ноль или один профиль; реквизиты возвращаются только по правилу БП-7.
- Нельзя удалить участника, на которого ссылается расход как на плательщика или участника доли (БП-6). Внешние ключи используют `RESTRICT/NO ACTION`, а сервис возвращает согласованную ошибку.
- Сумму долей нельзя проверить обычным `CHECK` по одной строке: прикладной слой валидирует её до записи, сохраняет расход и все доли одной транзакцией и не предоставляет операции изменения сохранённых долей.
- Для равного деления доменная логика рассчитывает суммы в целых минимальных денежных единицах/`decimal`, перед записью проверяет точную сходимость. Получатель остатка один; он соответствует БП-2.
- Балансы и переводы группируются строго по `currency`; между RUB и USD нет преобразования.

## 3. SQL-схема

Ниже — ориентир SQL-совместимой схемы с типами, поддерживаемыми распространёнными реляционными СУБД. Синтаксис индексов и deferred constraints может потребовать адаптации после выбора движка в ADR; это не миграция, которую можно запускать без такого решения.

```sql
CREATE TABLE trips (
    id UUID PRIMARY KEY,
    title VARCHAR(100) NOT NULL,
    admin_participant_id UUID NOT NULL,
    created_at TIMESTAMP WITH TIME ZONE NOT NULL,
    CONSTRAINT ck_trips_title CHECK (CHAR_LENGTH(TRIM(title)) BETWEEN 1 AND 100)
);

CREATE TABLE participants (
    id UUID PRIMARY KEY,
    trip_id UUID NOT NULL REFERENCES trips(id),
    display_name VARCHAR(100) NOT NULL,
    kind VARCHAR(10) NOT NULL CHECK (kind IN ('registered', 'virtual')),
    identity_subject VARCHAR(255) NULL UNIQUE,
    created_at TIMESTAMP WITH TIME ZONE NOT NULL,
    CONSTRAINT uq_participant_name_per_trip UNIQUE (trip_id, display_name),
    CONSTRAINT uq_participant_trip_id UNIQUE (trip_id, id),
    CONSTRAINT ck_participant_identity CHECK (
        (kind = 'registered' AND identity_subject IS NOT NULL)
        OR (kind = 'virtual' AND identity_subject IS NULL)
    ),
    CONSTRAINT ck_participant_name CHECK (CHAR_LENGTH(TRIM(display_name)) BETWEEN 1 AND 100)
);

ALTER TABLE trips
    ADD CONSTRAINT fk_trip_admin_same_trip
    FOREIGN KEY (id, admin_participant_id)
    REFERENCES participants (trip_id, id)
    DEFERRABLE INITIALLY DEFERRED;

CREATE TABLE participant_profiles (
    participant_id UUID PRIMARY KEY REFERENCES participants(id) ON DELETE CASCADE,
    settlement_mode VARCHAR(10) NOT NULL CHECK (settlement_mode IN ('sbp', 'cash')),
    phone_e164 VARCHAR(16) NULL,
    bank_name VARCHAR(100) NULL,
    consent_given BOOLEAN NOT NULL DEFAULT FALSE,
    updated_at TIMESTAMP WITH TIME ZONE NOT NULL,
    CONSTRAINT ck_profile_sbp_fields CHECK (
        settlement_mode <> 'sbp'
        OR (phone_e164 IS NOT NULL AND bank_name IS NOT NULL
            AND CHAR_LENGTH(TRIM(bank_name)) > 0 AND consent_given = TRUE)
    )
);

CREATE TABLE expenses (
    id UUID PRIMARY KEY,
    trip_id UUID NOT NULL REFERENCES trips(id),
    payer_participant_id UUID NOT NULL,
    title VARCHAR(200) NOT NULL,
    amount NUMERIC(12, 2) NOT NULL CHECK (amount > 0),
    currency CHAR(3) NOT NULL CHECK (currency IN ('RUB', 'USD')),
    division_mode VARCHAR(10) NOT NULL CHECK (division_mode IN ('equal', 'manual')),
    expense_date DATE NOT NULL,
    created_at TIMESTAMP WITH TIME ZONE NOT NULL,
    CONSTRAINT uq_expense_trip_id UNIQUE (trip_id, id),
    CONSTRAINT fk_expense_payer_same_trip
        FOREIGN KEY (trip_id, payer_participant_id)
        REFERENCES participants (trip_id, id)
        ON DELETE RESTRICT,
    CONSTRAINT ck_expense_title CHECK (CHAR_LENGTH(TRIM(title)) > 0)
);

CREATE TABLE expense_shares (
    id UUID PRIMARY KEY,
    trip_id UUID NOT NULL,
    expense_id UUID NOT NULL,
    participant_id UUID NOT NULL,
    share_amount NUMERIC(12, 2) NOT NULL CHECK (share_amount >= 0),
    is_remainder_recipient BOOLEAN NOT NULL DEFAULT FALSE,
    CONSTRAINT uq_share_expense_participant UNIQUE (expense_id, participant_id),
    CONSTRAINT fk_share_expense_same_trip
        FOREIGN KEY (trip_id, expense_id)
        REFERENCES expenses (trip_id, id)
        ON DELETE RESTRICT,
    CONSTRAINT fk_share_participant_same_trip
        FOREIGN KEY (trip_id, participant_id)
        REFERENCES participants (trip_id, id)
        ON DELETE RESTRICT
);

CREATE INDEX ix_expenses_trip_date ON expenses (trip_id, expense_date);
CREATE INDEX ix_shares_participant ON expense_shares (participant_id);
```

Дополнительные проверки, выполняемые транзакционно сервисом:

1. Плательщик — участник с `kind = 'registered'`.
2. У расхода есть хотя бы одна доля, все участники долей принадлежат поездке.
3. `SUM(expense_shares.share_amount) = expenses.amount`.
4. Для равного режима выбранный получатель неделимого остатка соответствует БП-2; не более одной доли имеет `is_remainder_recipient = TRUE`.
5. Профиль `sbp` принадлежит зарегистрированному участнику, телефон соответствует E.164; проверка регулярным выражением выполняется приложением, так как синтаксис SQL-ограничения зависит от движка.
6. Имя участника сравнивается по нормализованному значению, чтобы не допускать повторов с отличием только регистра или крайних пробелов.

Создание поездки и администратора использует одну транзакцию с заранее назначенными UUID; отложенный внешний ключ администратора проверяется при её фиксации.

## 4. Словарь → модель

| Термин из `vision.md` | Представление |
|---|---|
| Поездка | `trips` |
| Участник | `participants` |
| Администратор | Участник с идентификатором `trips.admin_participant_id` |
| Профиль | `participant_profiles` |
| Расход | `expenses` |
| Доля | `expense_shares` |
| Валюта | `expenses.currency`; сальдо и переводы используют ту же валюту |
| Сальдо | Вычисляется; отдельно не хранится |
| Перевод | Вычисляется из сальдо; статус исполнения не хранится |
| Остаток | Вычисляемая часть доли с `is_remainder_recipient = TRUE`; отдельная сумма не хранится |

## 5. Проверка модели

- [ ] Все сущности, нужные подтверждённым ФТ, имеют связь и ограничения.
- [ ] Плательщик и должник принадлежат поездке расхода; виртуальный участник не становится плательщиком.
- [ ] Сумма долей проверяется внутри транзакции; сохранённые доли неизменяемы.
- [ ] Удаление участника с историческими ссылками запрещено.
- [ ] Реквизиты защищены правилом БП-7.
- [ ] Движок БД и точный синтаксис ограничений утверждены ADR до создания миграций.
