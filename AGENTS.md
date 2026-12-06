# AGENTS.md

Инструкция для агентов по навигации, сборке и проверке репозитория **АС «GPS Траты»**.

## 1. Стек и зависимости

- **Платформа и язык:** C# 12 / .NET 8 (`net8.0`), библиотека классов (`classlib`).
- **Тестирование:** `xUnit` (`xunit`, `xunit.runner.visualstudio`, `Microsoft.NET.Test.Sdk`).
- **Настройки компиляции:** в обоих `.csproj` включены `<Nullable>enable</Nullable>` и `<TreatWarningsAsErrors>true</TreatWarningsAsErrors>`.

## 2. Структура проекта

```text
GpsTraty.sln
├── AGENTS.md                        # Команды сборки, тестов и навигация
├── docs/
│   ├── adr/                         # Архитектурные решения (ADR-001)
│   ├── architecture.md              # Архитектура, поток данных и запреты
│   ├── api.md                       # Контракт SettlementService и ошибки
│   ├── data-model.md                # Модели данных и ограничения
│   ├── spec.md                      # Требования (ФТ, НФТ, БП)
│   ├── tasks.md                     # Общий план задач
│   └── testing.md                   # Тест-кейсы TC-01 – TC-08
├── tasks/
│   ├── T-000.md                     # Инициализация структуры решения
│   └── T-001.md                     # Реализация SettlementService (Блок 4)
├── src/
│   └── GpsTraty.Domain/
│       ├── GpsTraty.Domain.csproj
│       ├── Models/                  # Доменные модели и enum
│       └── Services/                # Сервис расчёта сальдо и переводов
└── tests/
    └── GpsTraty.Domain.Tests/
        ├── GpsTraty.Domain.Tests.csproj
        └── SettlementServiceTests.cs
```

## 3. Команды установки, сборки и проверок

Все команды выполняются из корня репозитория:

```bash
# Установка и восстановление зависимостей
dotnet restore GpsTraty.sln

# Сборка решения (предупреждения компилятора считаются ошибками)
dotnet build GpsTraty.sln --configuration Release --no-restore

# Запуск модульных тестов
dotnet test GpsTraty.sln --configuration Release --no-build
```

## 4. Правила работы агента

- **Документация:** архитектурные ограничения, словарь терминов и список запрещённых изменений заданы в `docs/architecture.md`; контракты и тесты — в `docs/api.md`, `docs/data-model.md` и `docs/testing.md`.
- **Порядок разработки (TDD):** сначала выполняются тесты по `docs/testing.md` и фиксируется их падение (`Red`), затем пишется реализация (`Green`).
- **Границы:** не менять контракты в `docs/` самостоятельно, не добавлять веб-сервер, БД и пустые файлы-заглушки.