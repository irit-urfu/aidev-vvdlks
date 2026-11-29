# Контракт API: «GPS Траты» (Блок 4: Расчёт сальдо и переводов)

## 0. Общие соглашения и обоснование формата интерфейса
- **Отсутствие HTTP API в текущей итерации:** в рамках Блока 4 (`ФТ-11`, `ФТ-12`, `НФТ-03`) компонент реализуется как изолированный доменный сервис `SettlementService` (библиотека C# / .NET) без веб-сервера и HTTP-транспорта. Внешний REST API (`/api/v1`) подключается на этапе интеграции блоков поверх данного программного контракта.
- **Денежные суммы:** передаются и возвращаются в типе `decimal` с точностью до 2 знаков после запятой (`0.01`). Допустимые валюты: `Currency.RUB`, `Currency.USD` (`БП-1`).
- **Словарь:** используются только утверждённые термины из `docs/vision.md` (*«поездка»*, *«участник»*, *«расход»*, *«доля»*, *«сальдо»*, *«перевод»*). Запрещённые слова-синонимы в именах параметров и текстах ошибок не применяются.

---

## 1. Программный интерфейс сервиса

- **Пространство имён:** `GpsTraty.Domain.Services`
- **Класс:** `public sealed class SettlementService`
- **Операция (сигнатура метода):**
  ```csharp
  public SettlementSummary Calculate(
      IReadOnlyList<Participant> participants,
      IReadOnlyList<Expense> expenses,
      string viewerParticipantId)
  ```
- **Связь с требованиями:** реализует `ФТ-11` (раздельный расчёт сальдо и минимизация переводов по `RUB` и `USD`), `ФТ-12` (правила раскрытия реквизитов получателя) и `НФТ-03` (время расчёта $\le 200\text{ мс}$ для 15 участников и 200 расходов).

### Входные параметры
| Параметр | Тип | Обязательность | Описание и ограничения |
|---|---|---|---|
| `participants` | `IReadOnlyList<Participant>` | Да | Список всех участников поездки (не `null`, не пустой; идентификаторы `Id` уникальны). |
| `expenses` | `IReadOnlyList<Expense>` | Да | Список зафиксированных расходов поездки (не `null`; может быть пустым при отсутствии расходов). |
| `viewerParticipantId` | `string` | Да | Идентификатор участника, для которого формируется ведомость; должен присутствовать в `participants`. |

### Возвращаемый ответ (`SettlementSummary`)
Полное описание полей моделей вынесено в `docs/data-model.md`. Операция возвращает объект `SettlementSummary`:
- `ViewerParticipantId` — идентификатор запрашивающего участника;
- `Rub` (`CurrencySettlement`) — личное сальдо запрашивающего (`ViewerNetBalance`), словарь сальдо всех участников (`NetBalancesByParticipant`) и сокращённый список переводов (`Transfers`) в валюте `RUB`;
- `Usd` (`CurrencySettlement`) — аналогичный расчёт в валюте `USD` без конвертации валют (`БП-1`).

---

## 2. Правила формирования ответа (`ФТ-11`, `ФТ-12`)

1. **Изоляция валют (`ФТ-11`, `БП-1`):** сальдо и переводы по `RUB` и `USD` вычисляются полностью независимо.
2. **Нулевая сумма сальдо (`ФТ-11`):** внутри каждой валюты сумма значений `NetBalancesByParticipant` по всем участникам строго равна `0.00m`. Если у участника не было оплат и долей в данной валюте, его сальдо равно `0.00m`.
3. **Минимизация переводов (`ФТ-11`):** каждый перевод в списке `Transfers` имеет `Amount > 0.00m`. Участники с сальдо `0.00m` не участвуют в переводах.
4. **Видимость платёжных реквизитов (`ФТ-12`, `БП-4`, `БП-7`):**
   - Если получатель (`CreditorParticipantId`) имеет тип `ParticipantKind.Virtual`, либо у него отсутствует профиль (`Profile == null`), либо `Profile.SettlementMode == SettlementMode.Cash`, либо `Profile.ConsentGiven == false`, то в элементе `TransferItem` возвращается `SettlementMode = SettlementMode.Cash`, `RecipientPhoneE164 = null`, `RecipientBankName = null`.
   - Если у получателя `Kind == ParticipantKind.Registered`, `Profile.SettlementMode == SettlementMode.Sbp` и `Profile.ConsentGiven == true`:
     - при `viewerParticipantId == DebtorParticipantId` возвращаются `SettlementMode = SettlementMode.Sbp`, `RecipientPhoneE164 = Profile.PhoneE164`, `RecipientBankName = Profile.BankName`;
     - при `viewerParticipantId != DebtorParticipantId` возвращаются `SettlementMode = SettlementMode.Sbp`, `RecipientPhoneE164 = null`, `RecipientBankName = null` (реквизиты не раскрываются участникам без задолженности перед получателем).

---

## 3. Ошибки и исключения при нарушении контракта

При передаче некорректных входных данных метод выбрасывает `ArgumentNullException` (для аргументов со значением `null`) или `ArgumentException` с описанием причины на русском языке:

| Условие ошибки | Тип исключения | Описание ошибки (без запрещённых слов) |
|---|---|---|
| `participants`, `expenses` или `viewerParticipantId` равны `null` | `ArgumentNullException` | Обязательный параметр не передан. |
| Список `participants` пуст или содержит дубликаты `Participant.Id` | `ArgumentException` | Список участников пуст или содержит повторяющиеся идентификаторы. |
| `viewerParticipantId` не найден в `participants` | `ArgumentException` | Участник, запрашивающий расчёт сальдо, не найден в составе поездки. |
| В `expenses` есть дубликаты `Expense.Id` | `ArgumentException` | Список расходов содержит повторяющиеся идентификаторы. |
| `Expense.Amount <= 0` или содержит более 2 знаков после запятой | `ArgumentException` | Сумма расхода должна быть больше 0 и иметь точность до 0.01. |
| `Expense.PayerParticipantId` не найден в `participants` или указывает на виртуального участника (`Virtual`) | `ArgumentException` | Плательщиком расхода может быть только зарегистрированный участник поездки (`БП-3`). |
| `Expense.Shares` пуст, содержит неизвестного участника или `ShareAmount < 0` (более 2 знаков после запятой) | `ArgumentException` | Доли расхода содержат некорректного участника или недопустимую сумму. |
| Сумма `ShareAmount` по всем долям расхода не равна `Expense.Amount` | `ArgumentException` | Сумма долей участников не совпадает с общей суммой расхода (`БП-2`). |
| У участника с `SettlementMode.Sbp` и `ConsentGiven == true` не заполнен телефон в формате `+7XXXXXXXXXX` или банк | `ArgumentException` | Некорректные платёжные реквизиты СБП у участника (`ФТ-05`). |