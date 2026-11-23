# Модель данных: «GPS Траты»

Модель построена по словарю `docs/vision.md` и требованиям `docs/spec.md` (`ФТ-01` – `ФТ-12`, `БП-1` – `БП-7`). Любые изменения таблиц, полей и ограничений согласуются только через Архитектора и с согласия Заказчика.

---

## 1. Логическая модель

```mermaid
erDiagram
  TRIP ||--o{ PARTICIPANT : "включает"
  PARTICIPANT ||--o| PARTICIPANT_PROFILE : "имеет профиль"
  TRIP ||--o{ EXPENSE : "содержит"
  PARTICIPANT ||--o{ EXPENSE : "оплачивает (только registered)"
  EXPENSE ||--|{ EXPENSE_SHARE : "делится на"
  PARTICIPANT ||--o{ EXPENSE_SHARE : "несёт долю"

  TRIP {
    string id PK "идентификатор поездки (ФТ-01)"
    string title "название 1..100 символов (ФТ-01)"
    string admin_participant_id FK "Р-1 Администратор (ФТ-01, ФТ-04)"
    datetime created_at "дата создания (ФТ-01)"
  }
  PARTICIPANT {
    string id PK "идентификатор участника (ФТ-01, ФТ-02)"
    string trip_id FK "поездка (ФТ-01)"
    string display_name "имя, уникально в поездке (ФТ-02, ФТ-03)"
    string kind "registered | virtual (БП-3, ФТ-02)"
    datetime created_at "дата добавления"
  }
  PARTICIPANT_PROFILE {
    string participant_id PK, FK "участник (ФТ-05)"
    string settlement_mode "sbp | cash (ФТ-05, БП-4)"
    string phone_e164 "телефон +7XXXXXXXXXX, nullable (ФТ-05)"
    string bank_name "комментарий с банком, nullable (ФТ-05)"
    bool consent_given "согласие на показ должникам (ФТ-05, БП-7)"
    datetime updated_at "дата обновления"
  }
  EXPENSE {
    string id PK "идентификатор расхода (ФТ-06)"
    string trip_id FK "поездка (ФТ-06, ФТ-10)"
    string payer_participant_id FK "плательщик, только registered (БП-3, ФТ-06)"
    string title "описание расхода (ФТ-06, ФТ-10)"
    decimal amount "сумма > 0, точность 0.01 (ФТ-06)"
    string currency "RUB | USD (БП-1, ФТ-06)"
    string division_mode "equal | manual (ФТ-07, ФТ-08)"
    date expense_date "дата расхода (ФТ-10)"
    datetime created_at "время фиксации (ФТ-09)"
  }
  EXPENSE_SHARE {
    string id PK "идентификатор доли (ФТ-07, ФТ-08)"
    string expense_id FK "расход (ФТ-09)"
    string participant_id FK "участник-должник (ФТ-07, ФТ-08)"
    decimal share_amount "доля >= 0, точность 0.01 (БП-2, БП-5)"
    bool is_remainder_recipient "получатель остатка 0.01 (ФТ-07, БП-2)"
  }