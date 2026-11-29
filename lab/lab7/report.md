## 3. Промпты и ход работы (решения автора и действия агентов)

### Часть 1. Проектирование документов и заданий (внешняя сессия LLM)

1. **Выбор фичи и детализация `docs/architecture.md`:**
   - *Решение автора:* для ДЗ 7 выбран изолированный Блок 4 (`ФТ-11`, `ФТ-12`, `НФТ-03`) на стеке C# 12 / .NET 8 + xUnit вместо реализации веб-сервера и CRUD-операций.
   - *Промпт:*
     > На основе `docs/spec.md` выбери одну изолированную backend-фичу без необходимости поднимать весь сервис. Детализируй `docs/architecture.md` для этой фичи: опиши выбранный стек, участвующие слои и модули, поток данных, сквозные правила и список того, что агенту трогать запрещено.
2. **Выделение контрактов `docs/api.md`, модели `docs/data-model.md` и `ADR-001`:**
   - *Решение автора:* отказ от HTTP-эндпоинтов и БД в текущей итерации в пользу чистого доменного контракта `SettlementService.Calculate(...)` и фиксация решения в `docs/adr/001-tech-stack-and-in-memory-storage.md`.
   - *Промпт:*
     > Вынеси программный контракт фичи в `docs/api.md` (операции, параметры, ответы, ошибки, связь с ФТ) и структуры данных в `docs/data-model.md` (сущности, поля, типы C#, ограничения и связи) без дублирования в `architecture.md`. Явно обоснуй отсутствие HTTP API и изменений БД. Зафиксируй выбор стека, хранения в памяти и типа `decimal` в `docs/adr/001-tech-stack-and-in-memory-storage.md`.
3. **Составление плана тестирования до кода (`docs/testing.md`) и задач (`docs/tasks.md`, `tasks/T-000.md`, `tasks/T-001.md`):**
   - *Решение автора:* использовать эталонные контрольные данные поездки «Сочи 2026» из `docs/spec.md` и `docs/design.md` как основной тест-кейс `TC-01`, добавить граничные/ошибочные проверки `TC-02` – `TC-07`, а также уточнить детерминированный жадный алгоритм и добавить тест `TC-08`.
   - *Промпт:*
     > Составь `docs/testing.md` до написания кода: для `ФТ-11`, `ФТ-12` и `НФТ-03` задай тестовые данные, действие, точный ожидаемый результат и уровень проверки (основной, граничные и ошибочные случаи). Подготовь общий план `docs/tasks.md` и автономные файлы заданий `tasks/T-000.md` (структура проекта) и `tasks/T-001.md` (реализация `SettlementService` по TDD).

### Часть 2. Структура проекта, тесты до реализации и код (агент в IDE)

1. **Создание каркаса проекта (`tasks/T-000.md`):**
   - *Решение автора:* корневой файл `AGENTS.md` со структурой каталогов, командами сборки/тестов и ссылками на `docs/` составлен и зафиксирован автором вручную до запуска агента, чтобы правила задавал разработчик, а не сам агент. Агенту передано только развёртывание `.NET`-решения.
   - *Промпт:*
     > Выполни каркас проекта по `tasks/T-000.md` и `docs/architecture.md`:
     > 1. Создай в корне `GpsTraty.sln` и два проекта под `net8.0`: `src/GpsTraty.Domain` (`classlib`) и `tests/GpsTraty.Domain.Tests` (`xunit`) со ссылкой на `GpsTraty.Domain`.
     > 2. В обоих `.csproj` включи `<Nullable>enable</Nullable>` и `<TreatWarningsAsErrors>true</TreatWarningsAsErrors>`.
     > 3. Удали шаблонные `Class1.cs` и `UnitTest1.cs`, создай папки `src/GpsTraty.Domain/Models` и `src/GpsTraty.Domain/Services` без пустых `.cs`-файлов.
     > 4. Файл `AGENTS.md` в корне не меняй — команды сборки и правила уже зафиксированы в нём. Код моделей, сервиса и тестов из `T-001` не пиши.
     > 5. В конце проверь каркас командами из `AGENTS.md`: `dotnet restore GpsTraty.sln`, `dotnet build GpsTraty.sln --configuration Release --no-restore` и `dotnet test GpsTraty.sln --configuration Release --no-build`.
2. **Генерация тестов до реализации (`tasks/T-001.md`, этап Red):**
   - *Решение автора:* сначала сгенерировать модели данных, заглушку `SettlementService.Calculate(...)` с `NotImplementedException` и полный набор модульных тестов `TC-01` – `TC-08` в `tests/GpsTraty.Domain.Tests/SettlementServiceTests.cs`, запустить тесты, убедиться, что все они падают именно из-за отсутствия реализации, и зафиксировать их отдельным коммитом до написания рабочего кода.
   - *Промпт:*
     > Выполни строго ТОЛЬКО этап Red из `tasks/T-001.md`, опираясь на `AGENTS.md`, `docs/data-model.md`, `docs/api.md` и `docs/testing.md`:
     > 6. В `src/GpsTraty.Domain/Models/` создай перечисления (`Currency`, `ParticipantKind`, `SettlementMode`) и неизменяемые модели (`Participant`, `ParticipantProfile`, `Expense`, `ExpenseShare`, `SettlementSummary`, `CurrencySettlement`, `TransferItem`) строго по `docs/data-model.md`.
     > 7. В `src/GpsTraty.Domain/Services/SettlementService.cs` создай класс `public sealed class SettlementService` с методом `Calculate(...)` строго по сигнатуре из `docs/api.md`. Внутри метода оставь только `throw new NotImplementedException();` — бизнес-логику НЕ пиши.
     > 8. В `tests/GpsTraty.Domain.Tests/SettlementServiceTests.cs` реализуй все модульные тесты `TC-01` – `TC-08` из `docs/testing.md` (включая все подслучаи `TC-06a` – `TC-06g` и замер времени `<= 200` мс в `TC-07`).
     > 9. Соблюдай правила проекта: без предупреждений компилятора (`TreatWarningsAsErrors=true`), без типа `double`/`float`, без запрещённых слов из `docs/vision.md` и без оператора `!`.
     > 10. Выполни `dotnet build GpsTraty.sln --configuration Release` и `dotnet test GpsTraty.sln --configuration Release`, выведи полный результат запуска тестов и ОСТАНОВИСЬ до написания реализации.
3. **Реализация компонента (`tasks/T-001.md`, этап Green — следующий шаг):**
   - *Промпт:*
     > Выполни этап Green задачи `tasks/T-001.md`: реализуй логику `SettlementService.Calculate(...)` строго по `docs/api.md` и `docs/architecture.md` без изменения контрактов, моделей и ожиданий в тестах. Проверь отсутствие предупреждений компилятора, запрещённых слов из `docs/vision.md` и оператора `!`, затем запусти `dotnet test GpsTraty.sln --configuration Release`.
4. **Независимое ревью (отдельная сессия агента — следующий шаг):**
   - *Промпт:*
     > Проведи независимый аудит реализации `SettlementService` и тестов `SettlementServiceTests` по документам `docs/spec.md`, `docs/architecture.md`, `docs/api.md`, `docs/data-model.md`, `docs/testing.md` и `tasks/T-001.md`. Проверь: 1) несоответствия контрактам и бизнес-правилам (`БП-1`–`БП-4`, `БП-7`); 2) формальные тесты-заглушки или подгонку ожиданий под код; 3) наличие лишнего функционала вне границ `T-001`, предупреждений компилятора или запрещённой лексики.

---

## 4. Вывод тестов (до реализации и итоговый)

### 4.1. Начальный запуск тестов до реализации (этап Red)
- **Команда:** `dotnet test GpsTraty.sln --configuration Release`
- **Статус:** решение собралось без ошибок и предупреждений; все тесты (`TC-01` – `TC-08`, включая подслучаи `TC-06a` – `TC-06g`) упали с исключением `System.NotImplementedException` из-за отсутствия реализации метода `SettlementService.Calculate(...)`. Тесты зафиксированы отдельным коммитом в истории Git до коммита реализации.
