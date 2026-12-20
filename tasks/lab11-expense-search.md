# Поиск расходов по названию

Участник поездки находит расход по части названия в реестре `/home`. Критерии согласованы владельцем. [Issue №31 и подтверждение](https://github.com/irit-urfu/aidev-vvdlks/issues/31#issuecomment-7884013189)

Фича дополняет ФТ-10 и соблюдает НФТ-01. Поиск работает по названиям расходов текущей поездки без учёта регистра и крайних пробелов. Пустой запрос восстанавливает список. При отсутствии совпадений видно «Расходы не найдены». Валютные группы, итоги по всей поездке и кнопка добавления сохраняются.

Запрос хранится в компоненте `Home.razor`. Существующие доменные операции, контракты данных и хранение не меняются. Точки изменения — `src/GpsTraty.Web/Components/Pages/Home.razor` и `tests/GpsTraty.Web.Tests/HomeExpenseSearchTests.cs`.

Проверки охватывают совпадение в RUB и USD, обработку регистра и пробелов, очистку поля, отсутствие совпадений, пустую поездку и сохранение итогов. Для интерфейса проверить клавиатуру и ширины 320, 390, 430 px.

Команды проекта — `dotnet build GpsTraty.sln --configuration Release`, `dotnet test GpsTraty.sln --configuration Release --no-build --filter FullyQualifiedName~HomeExpenseSearchTests` и полный `dotnet test GpsTraty.sln --configuration Release --no-build`.
