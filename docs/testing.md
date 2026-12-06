# План тестирования: «GPS Траты» (Блок 4: `SettlementService`)

Документ составлен до написания кода реализации по требованиям `docs/spec.md` (`ФТ-11`, `ФТ-12`, `НФТ-03`), программному контракту `docs/api.md` и моделям `docs/data-model.md`. Все проверки выполняются на уровне модульных тестов (`Unit`, фреймворк `xUnit`, класс `SettlementServiceTests` в `tests/GpsTraty.Domain.Tests/SettlementServiceTests.cs`).

---

## Матрица покрытия требований

| Сценарий | Тип случая | Проверяемые требования | Уровень проверки |
|---|---|---|---|
| **TC-01** | Основной (контрольный пример «Сочи 2026») | `ФТ-11`, `ФТ-12`, `БП-1`, `БП-4` | Unit |
| **TC-02** | Основной (приватность платёжных реквизитов) | `ФТ-12`, `БП-7` | Unit |
| **TC-03** | Основной (сокращение транзитивной цепочки долгов) | `ФТ-11` | Unit |
| **TC-04** | Граничный (пустой список расходов и сведённый баланс) | `ФТ-11` | Unit |
| **TC-05** | Граничный (отсутствие согласия на раскрытие реквизитов) | `ФТ-12`, `БП-4`, `БП-7` | Unit |
| **TC-06** | Ошибочный (нарушение входных инвариантов контракта) | `docs/api.md` §3, `БП-2`, `БП-3` | Unit |
| **TC-07** | Граничный / нагрузочный (15 участников, 200 расходов) | `НФТ-03`, `ФТ-11` | Unit |
| **TC-08** | Алгоритмический (детерминированный жадный порядок, не глобальный минимум) | `ФТ-11`, `НФТ-03` | Unit |

---

## TC-01. Контрольный сценарий «Сочи 2026»: раздельный расчёт RUB/USD и виртуальный участник
- **Проверяемые требования:** `ФТ-11`, `ФТ-12`, `БП-1`, `БП-4` (основной сценарий).
- **Уровень проверки:** Unit.
- **Тестовые данные:**
  - Участники (`participants`):
    1. `Id = "p1"`, `DisplayName = "Анна"`, `Kind = ParticipantKind.Registered`, `Profile = new ParticipantProfile("p1", SettlementMode.Sbp, "+79991112233", "Т-Банк", ConsentGiven: true)`;
    2. `Id = "p2"`, `DisplayName = "Борис"`, `Kind = ParticipantKind.Registered`, `Profile = new ParticipantProfile("p2", SettlementMode.Sbp, "+79992223344", "Сбер", ConsentGiven: true)`;
    3. `Id = "p3"`, `DisplayName = "Виктор"`, `Kind = ParticipantKind.Registered`, `Profile = new ParticipantProfile("p3", SettlementMode.Sbp, "+79993334455", "Альфа-Банк", ConsentGiven: true)`;
    4. `Id = "p4"`, `DisplayName = "Дарья"`, `Kind = ParticipantKind.Virtual`, `Profile = null`.
  - Расходы (`expenses`):
    1. `Id = "e1"`, `PayerParticipantId = "p1"`, `Title = "Такси из аэропорта"`, `Amount = 6000.00m`, `Currency = Currency.RUB`, `Shares = [ ("p1", 1500.00m), ("p2", 1500.00m), ("p3", 1500.00m), ("p4", 1500.00m) ]`;
    2. `Id = "e2"`, `PayerParticipantId = "p1"`, `Title = "Обед в кафе"`, `Amount = 1000.00m`, `Currency = Currency.RUB`, `Shares = [ ("p1", 333.34m), ("p2", 333.33m), ("p3", 333.33m) ]`;
    3. `Id = "e3"`, `PayerParticipantId = "p2"`, `Title = "Экскурсия"`, `Amount = 120.00m`, `Currency = Currency.USD`, `Shares = [ ("p2", 40.00m), ("p3", 40.00m), ("p4", 40.00m) ]`.
  - Запрашивающий участник: `viewerParticipantId = "p1"` (`Анна`).
- **Действие:** вызов `service.Calculate(participants, expenses, "p1")`.
- **Ожидаемый результат:**
  - `summary.ViewerParticipantId == "p1"`.
  - Контур `summary.Rub`:
    - `Currency == Currency.RUB`;
    - `ViewerNetBalance == 5166.66m`;
    - `NetBalancesByParticipant`: `"p1" => 5166.66m`, `"p2" => -1833.33m`, `"p3" => -1833.33m`, `"p4" => -1500.00m` (сумма значений равна `0.00m`);
    - `Transfers` содержит ровно **3 элемента** (порядок по убыванию суммы перевода):
      1. `DebtorParticipantId == "p2"`, `DebtorName == "Борис"`, `CreditorParticipantId == "p1"`, `CreditorName == "Анна"`, `Amount == 1833.33m`, `Currency == Currency.RUB`, `SettlementMode == SettlementMode.Sbp`, `RecipientPhoneE164 == null`, `RecipientBankName == null` (так как запрашивающий `"p1"` не является должником);
      2. `DebtorParticipantId == "p3"`, `DebtorName == "Виктор"`, `CreditorParticipantId == "p1"`, `CreditorName == "Анна"`, `Amount == 1833.33m`, `Currency == Currency.RUB`, `SettlementMode == SettlementMode.Sbp`, `RecipientPhoneE164 == null`, `RecipientBankName == null`;
      3. `DebtorParticipantId == "p4"`, `DebtorName == "Дарья"`, `CreditorParticipantId == "p1"`, `CreditorName == "Анна"`, `Amount == 1500.00m`, `Currency == Currency.RUB`, `SettlementMode == SettlementMode.Cash`, `RecipientPhoneE164 == null`, `RecipientBankName == null`.
  - Контур `summary.Usd` (без конвертации в `RUB`):
    - `Currency == Currency.USD`;
    - `ViewerNetBalance == 0.00m`;
    - `NetBalancesByParticipant`: `"p1" => 0.00m`, `"p2" => 80.00m`, `"p3" => -40.00m`, `"p4" => -40.00m`;
    - `Transfers` содержит ровно **2 элемента**:
      1. `DebtorParticipantId == "p3"`, `DebtorName == "Виктор"`, `CreditorParticipantId == "p2"`, `CreditorName == "Борис"`, `Amount == 40.00m`, `Currency == Currency.USD`, `SettlementMode == SettlementMode.Sbp`, `RecipientPhoneE164 == null`, `RecipientBankName == null`;
      2. `DebtorParticipantId == "p4"`, `DebtorName == "Дарья"`, `CreditorParticipantId == "p2"`, `CreditorName == "Борис"`, `Amount == 40.00m`, `Currency == Currency.USD`, `SettlementMode == SettlementMode.Cash`, `RecipientPhoneE164 == null`, `RecipientBankName == null`.

---

## TC-02. Приватность платёжных реквизитов получателя (`БП-7`)
- **Проверяемые требования:** `ФТ-12`, `БП-7` (основной сценарий безопасности).
- **Уровень проверки:** Unit.
- **Тестовые данные:**
  - Участники `"p1"`..`"p4"` и расходы `"e1"`..`"e3"` из `TC-01`, дополнительно участник `"p5"`: `DisplayName = "Елена"`, `Kind = ParticipantKind.Registered`, `Profile = null`.
  - Два вызова: от имени должника `viewerParticipantId = "p2"` (`Борис`) и от имени наблюдателя без долгов `viewerParticipantId = "p5"` (`Елена`).
- **Действие:** вызов `service.Calculate(participants, expenses, "p2")` и `service.Calculate(participants, expenses, "p5")`.
- **Ожидаемый результат:**
  - При `viewerParticipantId = "p2"` (`Борис`):
    - `Rub.ViewerNetBalance == -1833.33m`, `Usd.ViewerNetBalance == 80.00m`;
    - в переводе `"p2" -> "p1"` на `1833.33m` (`RUB`), где `"p2"` является должником: `SettlementMode == SettlementMode.Sbp`, `RecipientPhoneE164 == "+79991112233"`, `RecipientBankName == "Т-Банк"`;
    - в переводе `"p3" -> "p1"` на `1833.33m` (`RUB`), где `"p2"` не является должником: `SettlementMode == SettlementMode.Sbp`, `RecipientPhoneE164 == null`, `RecipientBankName == null`;
    - в переводе `"p4" -> "p1"` на `1500.00m` (`RUB`): `SettlementMode == SettlementMode.Cash`, `RecipientPhoneE164 == null`, `RecipientBankName == null`.
  - При `viewerParticipantId = "p5"` (`Елена`):
    - `Rub.ViewerNetBalance == 0.00m`, `Usd.ViewerNetBalance == 0.00m`;
    - во всех элементах `Rub.Transfers` и `Usd.Transfers` поля `RecipientPhoneE164` и `RecipientBankName` равны `null`.

---

## TC-03. Минимизация транзитивной цепочки переводов внутри валютного пула
- **Проверяемые требования:** `ФТ-11` (основной алгоритмический сценарий).
- **Уровень проверки:** Unit.
- **Тестовые данные:**
  - Участники:
    1. `"p1"` — `"Анна"`, `ParticipantKind.Registered`, `Profile = null`;
    2. `"p2"` — `"Борис"`, `ParticipantKind.Registered`, `Profile = null`;
    3. `"p3"` — `"Виктор"`, `ParticipantKind.Registered`, `Profile = null`.
  - Расходы (`Currency.RUB`):
    1. `"e1"`: `PayerParticipantId = "p1"`, `Amount = 1000.00m`, `Shares = [ ("p2", 1000.00m) ]`;
    2. `"e2"`: `PayerParticipantId = "p2"`, `Amount = 1000.00m`, `Shares = [ ("p3", 1000.00m) ]`.
  - Запрашивающий участник: `viewerParticipantId = "p1"`.
- **Действие:** вызов `service.Calculate(participants, expenses, "p1")`.
- **Ожидаемый результат:**
  - `Rub.ViewerNetBalance == 1000.00m`;
  - `Rub.NetBalancesByParticipant`: `"p1" => 1000.00m`, `"p2" => 0.00m`, `"p3" => -1000.00m`;
  - `Rub.Transfers` содержит ровно **1 перевод** (вместо двух последовательных):
    - `DebtorParticipantId == "p3"`, `DebtorName == "Виктор"`, `CreditorParticipantId == "p1"`, `CreditorName == "Анна"`, `Amount == 1000.00m`, `Currency == Currency.RUB`, `SettlementMode == SettlementMode.Cash`, `RecipientPhoneE164 == null`, `RecipientBankName == null`.
  - `Usd.Transfers` пуст (`Count == 0`).

---

## TC-04. Граничный случай: отсутствие расходов и сведённый баланс
- **Проверяемые требования:** `ФТ-11` (граничный случай нулевых долгов).
- **Уровень проверки:** Unit.
- **Тестовые данные:**
  - Участники: `"p1"` (`"Анна"`, `Registered`) и `"p2"` (`"Борис"`, `Registered`).
  - Набор А: `expenses` — пустой список (`Array.Empty<Expense>()`).
  - Набор Б: один расход `"e1"` на `500.00m` (`Currency.RUB`), `PayerParticipantId = "p1"`, `Shares = [ ("p1", 500.00m) ]` (плательщик оплатил расход только за себя).
  - Запрашивающий участник: `viewerParticipantId = "p1"`.
- **Действие:** вызов `service.Calculate(participants, expenses, "p1")` для набора А и набора Б.
- **Ожидаемый результат (для обоих наборов):**
  - `Rub.ViewerNetBalance == 0.00m`, `Usd.ViewerNetBalance == 0.00m`;
  - `Rub.NetBalancesByParticipant` содержит `"p1" => 0.00m`, `"p2" => 0.00m`;
  - `Usd.NetBalancesByParticipant` содержит `"p1" => 0.00m`, `"p2" => 0.00m`;
  - `Rub.Transfers` пуст (`Count == 0`), `Usd.Transfers` пуст (`Count == 0`).

---

## TC-05. Граничный случай: получатель без согласия на раскрытие реквизитов
- **Проверяемые требования:** `ФТ-12`, `БП-4`, `БП-7` (граничный случай приватности).
- **Уровень проверки:** Unit.
- **Тестовые данные:**
  - Участники:
    1. `"p1"` — `"Анна"`, `ParticipantKind.Registered`, `Profile = new ParticipantProfile("p1", SettlementMode.Sbp, "+79991112233", "Т-Банк", ConsentGiven: false)`;
    2. `"p2"` — `"Борис"`, `ParticipantKind.Registered`, `Profile = null`.
  - Расход `"e1"`: `PayerParticipantId = "p1"`, `Title = "Билеты"`, `Amount = 1000.00m`, `Currency = Currency.RUB`, `Shares = [ ("p1", 500.00m), ("p2", 500.00m) ]`.
  - Запрашивающий участник: `viewerParticipantId = "p2"` (`Борис`, является прямым должником).
- **Действие:** вызов `service.Calculate(participants, expenses, "p2")`.
- **Ожидаемый результат:**
  - `Rub.ViewerNetBalance == -500.00m`;
  - `Rub.Transfers` содержит 1 перевод `"p2" -> "p1"` на `500.00m`:
    - `SettlementMode == SettlementMode.Cash` (перевод по СБП невозможен без согласия на раскрытие данных);
    - `RecipientPhoneE164 == null`;
    - `RecipientBankName == null`.

---

## TC-06. Ошибочные случаи: нарушение входных инвариантов контракта
- **Проверяемые требования:** `docs/api.md` §3, `БП-2`, `БП-3` (ошибочные сценарии).
- **Уровень проверки:** Unit.
- **Тестовые данные и ожидаемые исключения:**
  1. `TC-06a`: `participants = null` или `expenses = null` или `viewerParticipantId = null` — ожидается `ArgumentNullException`.
  2. `TC-06b`: `participants` пуст или содержит двух участников с одинаковым `Id = "p1"` — ожидается `ArgumentException`.
  3. `TC-06c`: `viewerParticipantId = "unknown_id"` (отсутствует в `participants`) — ожидается `ArgumentException`.
  4. `TC-06d`: плательщиком расхода (`PayerParticipantId = "p4"`) указан виртуальный участник (`Kind == ParticipantKind.Virtual`) — ожидается `ArgumentException`.
  5. `TC-06e`: сумма долей (`4800.00m`) не совпадает с общей суммой расхода (`5000.00m`) — ожидается `ArgumentException`.
  6. `TC-06f`: сумма расхода равна `0.00m`, `-50.00m` или имеет 3 знака после запятой (`100.123m`) — ожидается `ArgumentException`.
  7. `TC-06g`: у участника задан `SettlementMode.Sbp` и `ConsentGiven = true`, но `PhoneE164 = "89991112233"` (не формат `+7XXXXXXXXXX`) или `BankName = ""` — ожидается `ArgumentException`.
- **Действие:** вызов `service.Calculate(...)` для каждого некорректного набора данных.
- **Ожидаемый результат:** метод выбрасывает указанный тип исключения (`ArgumentNullException` или `ArgumentException`) без возврата частичного результата.

---

## TC-07. Производительность на максимальной нагрузке MVP (`НФТ-03`)
- **Проверяемые требования:** `НФТ-03`, `ФТ-11` (нагрузочный граничный сценарий).
- **Уровень проверки:** Unit.
- **Тестовые данные:**
  - 15 зарегистрированных участников (`"p1"`..`"p15"`);
  - 200 расходов (100 в валюте `Currency.RUB` и 100 в валюте `Currency.USD`), распределённых между участниками с точностью до `0.01m`;
  - Запрашивающий участник: `viewerParticipantId = "p1"`.
- **Действие:** замер времени выполнения `service.Calculate(participants, expenses, "p1")` с помощью `System.Diagnostics.Stopwatch`.
- **Ожидаемый результат:**
  - время выполнения одного расчёта составляет `<= 200` мс (`stopwatch.ElapsedMilliseconds <= 200`);
  - сумма всех значений в `Rub.NetBalancesByParticipant` строго равна `0.00m`;
  - сумма всех значений в `Usd.NetBalancesByParticipant` строго равна `0.00m`.

---

## TC-08. Детерминированный жадный алгоритм без глобального перебора
- **Проверяемые требования:** `ФТ-11`, `НФТ-03`.
- **Уровень проверки:** Unit.
- **Тестовые данные:**
  - Участники `p1`..`p5`, все `ParticipantKind.Registered`, с `Profile = null`.
  - Расход `"e1"`: плательщик `"p1"`, `Amount = 7.00m`, `Currency = Currency.RUB`, доли `[("p3", 6.00m), ("p4", 1.00m)]`.
  - Расход `"e2"`: плательщик `"p2"`, `Amount = 6.00m`, `Currency = Currency.RUB`, доли `[("p4", 3.00m), ("p5", 3.00m)]`.
  - Запрашивающий участник: `viewerParticipantId = "p1"`.
  - Получаемые сальдо: `p1 = +7.00m`, `p2 = +6.00m`, `p3 = -6.00m`, `p4 = -4.00m`, `p5 = -3.00m`.
- **Действие:** вызвать `service.Calculate(participants, expenses, "p1")`.
- **Ожидаемый результат:**
  - `Rub.NetBalancesByParticipant` равен указанным сальдо, а `Usd.Transfers` пуст.
  - `Rub.Transfers` содержит ровно 4 перевода в порядке формирования жадным алгоритмом:
    1. `p3 -> p1`, `6.00m`;
    2. `p4 -> p2`, `4.00m`;
    3. `p5 -> p2`, `2.00m`;
    4. `p5 -> p1`, `1.00m`.
  - Результат подтверждает зафиксированную стратегию, но не заявляет глобально минимальное число переводов.