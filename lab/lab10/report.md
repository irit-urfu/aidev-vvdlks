
## Обязательные сценарии MVP

MVP определяется метриками М-1 и М-2 ([docs/vision.md](vscode-webview://04gv771hfc2mof484s26l1c3ktmc00r5o02mpssmvarf0737o2a9/docs/vision.md)) и включает ровно три пользовательских сценария ([docs/product.md](vscode-webview://04gv771hfc2mof484s26l1c3ktmc00r5o02mpssmvarf0737o2a9/docs/product.md), §2 и §4) и 12 подтверждённых ФТ ([docs/spec.md](vscode-webview://04gv771hfc2mof484s26l1c3ktmc00r5o02mpssmvarf0737o2a9/docs/spec.md), §3.1):

**С-1. Внести расход и распределить доли (главный)** — ФТ-03, ФТ-06–ФТ-09

- С-1.1–С-1.6: ввод суммы, валюты RUB/USD, назначения, зарегистрированного плательщика, деление «Поровну» с автоматическим расчётом долей и фиксацией расхода в реестре;
- С-1а: инлайн-добавление участника прямо из формы без сброса черновика;
- С-1б: ручное деление со счётчиком «Осталось распределить»;
- С-1в: блокировка сохранения при сумме ≤ 0, пустом описании или несходящихся долях;
- ключевые проверки: И-1 (остаток 0.01 ₽ на плательщика при 1 000.01 ₽ на троих, БП-2), И-3 (блокировка при 4 800.00 ₽ из 5 000.00 ₽), БП-5 (неизменяемость долей после сохранения).

**С-2. Просмотреть баланс и скопировать реквизиты (момент ценности)** — ФТ-11, ФТ-12

- С-2.1–С-2.5: личный итог раздельно в RUB и USD, раскрытие телефона E.164 и банка получателя, копирование номера;
- С-2а: состояние «Все взаиморасчеты сведены» при нулевом балансе;
- С-2б: статус «Расчет наличными при встрече» для виртуальных участников и профилей без реквизитов (БП-4, БП-7);
- ключевые проверки: М-2 (сумма сальдо в каждом контуре строго 0.00, сокращение переводов ≥ 40 %), И-2, БП-7 (реквизиты видны только должникам получателя), НФТ-03 (расчёт ≤ 200 мс на 15 участниках и 200 расходах).

**С-3. Удалить участника без трат** — ФТ-01, ФТ-02, ФТ-04, ФТ-05

- удаление участника без проводок; С-3а / И-4: блокировка удаления при наличии расходов с текстом ошибки (БП-6);
- инфраструктура сценариев: создание поездки с администратором (ФТ-01), виртуальный участник только должником (ФТ-02, БП-3), профиль с реквизитами E.164, банком и согласием (ФТ-05, БП-7).

**ФТ-10. Реестр расходов** — карточки с датой, плательщиком, описанием, валютой, суммой и персональной долей, Zero State; входит в MVP как Срез 3.

Плюс обязательные НФТ: НФТ-01 (нет горизонтальной прокрутки 320–430 px, зоны нажатия ≥ 44×44 px), НФТ-02 (LCP ≤ 2.0 с), НФТ-03 (≤ 200 мс), НФТ-04 (рендер ≤ 100 мс), НФТ-05 (HTTPS/TLS).

## Состояние реализации на текущий момент (обновлено после ДЗ 10 Часть 2)

|Срез / задача|ФТ|Статус по [docs/tasks.md](vscode-webview://04gv771hfc2mof484s26l1c3ktmc00r5o02mpssmvarf0737o2a9/docs/tasks.md)|Факт в коде|
|---|---|---|---|
|T-000 Каркас|—|готов|решение и тестовые проекты собираются|
|Срез 1 / T-002|ФТ-01, 02, 04, 05|готов|[TripService.cs](src/GpsTraty.Domain/Services/TripService.cs) + доменные тесты|
|T-001 (компонент среза 4)|ФТ-11, 12 (домен)|готов|[SettlementService.cs](src/GpsTraty.Domain/Services/SettlementService.cs), 48 тестов, НФТ-03|
|Срез 2 / T-003 (T-004, T-005)|ФТ-03, 06–09|готов|[ExpenseService.cs](src/GpsTraty.Domain/Services/ExpenseService.cs) + [ExpenseForm.razor](src/GpsTraty.Web/Components/Pages/ExpenseForm.razor) (экран Э-03)|
|Срез 3 / ФТ-10|ФТ-10|**готов**|[Home.razor](src/GpsTraty.Web/Components/Pages/Home.razor) — реестр расходов с датой (DateOnly), плательщиком, описанием, валютой, суммой, персональной долей, пустым состоянием, viewer selector, мульти-валютность RUB/USD|
|Срез 4 / ФТ-11, ФТ-12|ФТ-11, 12|**готов**|[SettlementDashboard.razor](src/GpsTraty.Web/Components/Pages/SettlementDashboard.razor) — сальдо RUB/USD, аккордеон переводов, копирование E.164, копирование ведомости|
|Группа / ФТ-04|ФТ-04|**готов**|[GroupTab.razor](src/GpsTraty.Web/Components/Pages/GroupTab.razor) — список участников, удаление свободного, подтверждение удаления, блокировка с расходами|
|Профиль / ФТ-05|ФТ-05|**готов**|[ProfileTab.razor](src/GpsTraty.Web/Components/Pages/ProfileTab.razor) — способ расчёта (СБП/наличными), E.164, банк, согласие на раскрытие|

**Все экраны MVP реализованы:** Э-02 (Home.razor — расходы + вкладка «Группа»), Э-03 (ExpenseForm.razor), Э-04 (SettlementDashboard.razor), Э-05 (ProfileTab.razor).

**Сборка и тесты:** Release-сборка `dotnet build GpsTraty.sln --configuration Release` — 0 предупреждений, 0 ошибок. Тесты `dotnet test GpsTraty.sln --configuration Release --no-build` — 54/54 (48 Domain + 6 Web).

**Граница завершения MVP:** все 12 подтверждённых ФТ (ФТ-01–ФТ-12) реализованы. Срезы 1–4 в [docs/tasks.md](docs/tasks.md) переведены в статус «готов». Выполнены критерии AGENTS.md: Release-сборка с нулём предупреждений, все тесты зелёные.

## Сознательно за пределами MVP (не расширять)

Зафиксировано в [docs/product.md](vscode-webview://04gv771hfc2mof484s26l1c3ktmc00r5o02mpssmvarf0737o2a9/docs/product.md) §4, [docs/spec.md](vscode-webview://04gv771hfc2mof484s26l1c3ktmc00r5o02mpssmvarf0737o2a9/docs/spec.md) §3.1 и §5, [docs/vision.md](vscode-webview://04gv771hfc2mof484s26l1c3ktmc00r5o02mpssmvarf0737o2a9/docs/vision.md) §4:

1. **ФТ-15 (отклонено):** автоматическая и ручная конвертация валют, курсы ЦБ, кросс-валютный зачёт RUB/USD — контуры строго изолированы (БП-1).
2. **ФТ-13 (гипотеза), ФТ-14 (открытый вопрос):** отправка текстовой ведомости в чат и её формат — в код MVP не берутся до проверки гипотезы.
3. Статусы фактической оплаты («Переведено / Получено») и арбитраж спорных платежей.
4. Интеграция с банковскими шлюзами, эквайринг, СБП API (переводы — вручную в банковских приложениях).
5. OCR / сканирование чеков.
6. Генерация и экспорт PDF-отчётов, печатные формы.
7. Push-уведомления и email-рассылки.
8. Нативные мобильные приложения (только адаптивный веб).
9. Отдельный REST API, БД, ORM, авторизация — запрещены ADR-002 на текущем этапе.

# Матрица полноты MVP «GPS Траты»

## Сводная матрица по обязательным ФТ (ФТ-01 – ФТ-12)

| ФТ | Сценарий / история | Задачи | Код | Проверки и доказательства | Фактический статус |
|---|---|---|---|---|---|
| **ФТ-01** Создание поездки, администратор | Инфраструктура С-1–С-3 | T-002 | [TripService.cs](src/GpsTraty.Domain/Services/TripService.cs) `CreateTrip` | `CreateTrip_InvalidTitle_Throws`, `CreateTrip_TitleLength_Boundaries`, `CreateTrip_SetsAdministratorAndEmptyExpenses` в [TripServiceTests.cs](tests/GpsTraty.Domain.Tests/TripServiceTests.cs); Red: 16 падений на заглушке; Green: 32/32, 0 предупреждений ([lab8/report.md](lab/lab8/report.md), коммиты `d2ff778`, `724e611`, `b6b8b71`) | **готово** (домен; UI Э-01 отсутствует — закрыт демо-поездкой `TripWorkspaceState` по ADR-002, принято заказчиком) |
| **ФТ-02** Виртуальный участник — только должник | С-1а, БП-3/БП-4 | T-002, сквозные проверки в T-004, T-001 | [TripService.cs](src/GpsTraty.Domain/Services/TripService.cs) `AddParticipant`, `ParticipantKind.Virtual` | `AddParticipant_RegisteredAndVirtual_AppliesKinds`, `AddParticipant_VirtualParticipant_DropsProfile`, `ValidateRegisteredPayer_VirtualParticipant_Throws`; сквозные: `SaveEqualSplit_RejectsRegisteredInlineParticipant`, `TC_06d_VirtualPayer`; прогоны 32/32 и 46/46 | **готово** |
| **ФТ-03** Inline-добавление участника из формы без потери черновика | С-1а | T-004 (домен), T-005 (UI) | [ExpenseService.cs](src/GpsTraty.Domain/Services/ExpenseService.cs) `SaveEqualSplit`/`SaveManualSplit`, [ExpenseForm.razor](src/GpsTraty.Web/Components/Pages/ExpenseForm.razor) | Unit: `SaveEqualSplit_AddsExpenseAndInlineVirtualParticipant`, `SaveEqualSplit_RejectsBlankInlineParticipantFields`, `SaveEqualSplit_RejectsInlineParticipantWithExistingId`; компонентные: `InlineParticipant_IsPersistedOnlyAfterExpenseSave`, `InvalidInlineParticipant_PreservesExpenseDraft`; Red-коммиты `6b81b23`, `8384f36`, `003b82e`, `5670a72`; Green `76012d6`, `e4141e6`; 46/46 + 6/6 ([lab9/report.md](lab/lab9/report.md)) | **готово** |
| **ФТ-04** Блокировка удаления участника с проводками | С-3, С-3а, И-4, БП-6 | T-002 | [TripService.cs](src/GpsTraty.Domain/Services/TripService.cs) `RemoveParticipant` | `RemoveParticipant_WithoutExpenseOrShare_RemovesParticipant`, `RemoveParticipant_WithPayerOrShare_ThrowsWithRequiredMessage` (текст «Нельзя удалить участника, пока по нему записаны расходы»), `RemoveParticipant_UnknownParticipant_Throws`; Green 32/32 | **готово** (домен; UI вкладки «Группа» Э-02 отсутствует) |
| **ФТ-05** Профиль: способ расчёта, E.164, банк, согласие | С-2б, БП-7 | T-002 | [TripService.cs](src/GpsTraty.Domain/Services/TripService.cs) `SetProfile`, [ParticipantProfile.cs](src/GpsTraty.Domain/Models/ParticipantProfile.cs) | `SetProfile_Cash_SavesWithoutPhoneAndBank`, `SetProfile_Sbp_WithValidData_Saves`, `SetProfile_Sbp_WithInvalidData_Throws`; Green 32/32 | **готово** (домен; UI Э-05 отсутствует) |
| **ФТ-06** Валидация расхода при сохранении | С-1в | T-004 | [ExpenseService.cs](src/GpsTraty.Domain/Services/ExpenseService.cs) | `SaveEqualSplit_RejectsAmountBelowOneMinorUnit`, `SaveEqualSplit_RejectsUnknownParticipantWithoutChangingTrip`, `SaveEqualSplit_NullTripThrowsArgumentNullException`, `SaveManualSplit_NullSharesThrowsArgumentNullException`, `SaveEqualSplit_RejectsRegisteredInlineParticipant`; Red `6b81b23`+`8384f36`+`003b82e` (14 падений на stub), Green `76012d6`, 46/46 | **готово** |
| **ФТ-07** Деление поровну, неделимый остаток | С-1.4–1.5, И-1, БП-2 | T-004 | [ExpenseService.cs](src/GpsTraty.Domain/Services/ExpenseService.cs) | `SaveEqualSplit_AssignsRemainderToPayerWhenPayerIsIncluded` (1000.01 → 333.35/333.33/333.33), `SaveEqualSplit_AssignsRemainderToFirstSelectedWhenPayerIsExcluded`, `SaveEqualSplit_OneMinorUnitAcrossThreeParticipantsPreservesTotal`; Red `da9584f` (упал на целевом assertion), Green-прогон 46/46 | **готово** |
| **ФТ-08** Ручное деление: блокировка при несходимости | С-1б, С-1в, И-3 | T-004, T-005 | [ExpenseService.cs](src/GpsTraty.Domain/Services/ExpenseService.cs), [ExpenseForm.razor](src/GpsTraty.Web/Components/Pages/ExpenseForm.razor) | Unit: `SaveManualSplit_RejectsSharesThatDoNotEqualExpenseAmount`, `SaveManualSplit_RejectsRepeatedParticipantShares`; компонентный: `ManualSplit_ShowsUnallocatedAmountAndDisablesSave` («Не распределено: 200.00 ₽» при 5000/4800); Red `bac30cb`, UI-фиксы `8b1ef2e`, `695199f` (oninput); браузерная проверка в Chromium подтверждена; 6/6 Web-тестов | **готово** |
| **ФТ-09** Неизменяемость сохранённых долей | С-1.6, БП-5 | T-004 | [ExpenseService.cs](src/GpsTraty.Domain/Services/ExpenseService.cs), read-only snapshot в [Expense.cs](src/GpsTraty.Domain/Models/Expense.cs) | `SaveManualSplit_StoresDefensiveReadOnlyShareSnapshot`, `SaveEqualSplit_RejectsUnknownParticipantWithoutChangingTrip` (атомарность); Green 46/46 | **готово** |
| **ФТ-10** Реестр расходов поездки | С-1.6 (отображение), Zero State | Срез 3 (не начат) | отсутствует — [Home.razor](src/GpsTraty.Web/Components/Pages/Home.razor) заглушка | проверки отсутствуют | **не реализовано** |
| **ФТ-11** Сальдо по RUB/USD, минимизация переводов | С-2.2, М-2, НФТ-03 | T-001 (домен), Срез 4 — UI (в работе) | [SettlementService.cs](src/GpsTraty.Domain/Services/SettlementService.cs) `Calculate` | Unit: `TC_01` (контрольный «Сочи 2026», суммы сальдо 0.00), `TC_03` (схлопывание цепочки 2→1 перевод), `TC_04` (пустой баланс), `TC_07` (15 участников, 200 расходов ≤ 200 мс), `TC_08` (детерминированный жадный порядок); Red подтверждён повторным прогоном коммита `004cf0d` (14 падений на `NotImplementedException`); Green: 14/14, 0 предупреждений ([lab7/report.md](lab/lab7/report.md)) | домен: **готово**; пользовательский сценарий (Э-04): **не реализовано** |
| **ФТ-12** Раскрытие реквизитов только должникам, «наличными» | С-2.3–2.5, С-2б, И-2, БП-4, БП-7 | T-001 (домен), Срез 4 — UI (в работе) | [SettlementService.cs](src/GpsTraty.Domain/Services/SettlementService.cs) (фильтрация `RecipientPhoneE164`/`RecipientBankName`, `SettlementMode.Cash`) | Unit: `TC_02` (должник видит реквизиты, наблюдатель p5 — нет), `TC_05` (нет согласия → Cash, реквизиты null), `TC_01` (виртуальный получатель → Cash); Green 14/14 | домен: **готово**; UI с кнопкой копирования (Э-04): **не реализовано** |

## Отдельно по НФТ (обязательны для финальной приёмки)

| НФТ | Проверка | Фактический статус |
|---|---|---|
| НФТ-01 (320–430 px, зоны ≥ 44×44) | Браузерная приёмка Э-03 на 320/390/430 px: `scrollWidth == innerWidth`, измерения `getBoundingClientRect()`, зафиксированы в [lab9/report.md](lab/lab9/report.md) | **готово** для Э-03; **не проверено** для остальных экранов (их нет) |
| НФТ-02 (LCP ≤ 2.0 с) | не измерялся — страницы поездки нет | **не проверено** |
| НФТ-03 (расчёт ≤ 200 мс) | `TC_07_PerformanceMaxLoad`, пройден в Green-прогоне 14/14 | **готово** |
| НФТ-04 (рендер ≤ 100 мс при 200 расходах) | реестр и экран сальдо отсутствуют | **не проверено** |
| НФТ-05 (HTTPS/TLS 1.2/1.3) | сетевого слоя и развёртывания нет | **не проверено** |

## План оставшихся работ по матрице полноты

План ограничен подтверждёнными требованиями MVP. Новые функции, REST API, база данных, ORM, авторизация и внешние интеграции не добавляются.

### Решения и уточнения до реализации

- По D-4 выбран маршрут продолжить существующий Blazor Web App с Interactive Server для оставшихся пользовательских экранов Э-02 и Э-04, а также необходимых операций профиля. До реализации оформить решение отдельным ADR и согласовать его последствия; не вводить REST API, базу данных или постоянное хранение.
- По D-3 до изменения `Expense` уточнить и зафиксировать в контракте, что означает дата расхода и откуда она берётся. После этого обновить модель и связанные контракты; не выбирать семантику даты молча.
- В матрице различать готовность доменной логики и завершённость пользовательского сценария. В частности, отсутствие UI Э-02 (вкладка «Группа») и Э-05 не позволяет считать С-3 и настройку профиля проверенными end-to-end только на основании unit-тестов. Ранее принятые исключения оставить только со ссылкой на решение человека.

### Последовательность

1. **Исходная проверка (D-5).** Зафиксировать коммит, ветку и тестовую среду; выполнить `dotnet restore GpsTraty.sln`, Release-сборку, полный прогон тестов и запуск приложения. Проверить доступные основные сценарии, записать реальные команды, результаты и сбои. Не считать незапущенную проверку пройденной.
2. **Сверка полноты.** Уточнить статусы всех ФТ-01–ФТ-12 по пользовательским сценариям, отдельно отметить доменную готовность, наличие UI и фактическую end-to-end проверку. Сверить обнаруженные расхождения с требованиями и принятыми решениями.
3. **Устранение несоответствий D-1 и D-2.** Включить `TreatWarningsAsErrors` в Web-проектах в соответствии с архитектурой и правилами проекта; дополнить README инструкцией клонирования/инициализации submodule `method`, чтобы закреплённая методика была доступна в чистом клоне.
4. **Контракт даты и архитектура.** После уточнения семантики даты обновить `docs/data-model.md` и затронутые контракты и проверки. Оформить ADR для расширения Blazor UI на оставшиеся экраны; архитектурные изменения согласовать до кода.
5. **Недостающие пользовательские сценарии.** До реализации добавить приёмочные проверки с ожидаемым Red-результатом. Реализовать ФТ-10: реестр расходов, дату, персональную долю и пустое состояние; затем подключить UI расчёта и раскрытия разрешённых реквизитов по ФТ-11–ФТ-12. Закрыть обнаруженные пробелы пользовательских операций группы и профиля, не подменяя их доменными тестами. Для эквивалентного рефакторинга искусственный Red-прогон не создавать.
6. **Финальная приёмка.** На одной зафиксированной версии повторить сборку, тесты, запуск и end-to-end сценарии. Проверить применимые НФТ, включая мобильные ширины и измеримые пороги; непроверенное перечислить отдельно. Провести независимый аудит матрицы и тестов, затем обновить README и демонстрационный маршрут.

