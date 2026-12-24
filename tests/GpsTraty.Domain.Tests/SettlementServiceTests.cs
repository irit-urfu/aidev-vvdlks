using System.Collections.Generic;
using System.Diagnostics;
using GpsTraty.Domain.Models;
using GpsTraty.Domain.Services;

namespace GpsTraty.Domain.Tests;

public class SettlementServiceTests
{
    private readonly SettlementService _service = new();

    #region TC-01. Контрольный сценарий «Сочи 2026»

    [Fact]
    public void TC_01_Sochi2026_RUB_USD_Isolation_And_Virtual_Participant()
    {
        // Arrange
        var participants = new List<Participant>
        {
            new("p1", "Анна", ParticipantKind.Registered,
                new ParticipantProfile("p1", SettlementMode.Sbp, "+79991112233", "Т-Банк", true)),
            new("p2", "Борис", ParticipantKind.Registered,
                new ParticipantProfile("p2", SettlementMode.Sbp, "+79992223344", "Сбер", true)),
            new("p3", "Виктор", ParticipantKind.Registered,
                new ParticipantProfile("p3", SettlementMode.Sbp, "+79993334455", "Альфа-Банк", true)),
            new("p4", "Дарья", ParticipantKind.Virtual, null)
        };

        var sharesE1 = new List<ExpenseShare>
        {
            new("p1", 1500.00m),
            new("p2", 1500.00m),
            new("p3", 1500.00m),
            new("p4", 1500.00m)
        };

        var sharesE2 = new List<ExpenseShare>
        {
            new("p1", 333.34m),
            new("p2", 333.33m),
            new("p3", 333.33m)
        };

        var sharesE3 = new List<ExpenseShare>
        {
            new("p2", 40.00m),
            new("p3", 40.00m),
            new("p4", 40.00m)
        };

        var expenses = new List<Expense>
        {
            new("e1", "p1", "Такси из аэропорта", 6000.00m, Currency.RUB, DateOnly.FromDateTime(DateTime.UtcNow), sharesE1),
            new("e2", "p1", "Обед в кафе", 1000.00m, Currency.RUB, DateOnly.FromDateTime(DateTime.UtcNow), sharesE2),
            new("e3", "p2", "Экскурсия", 120.00m, Currency.USD, DateOnly.FromDateTime(DateTime.UtcNow), sharesE3)
        };

        // Act
        var summary = _service.Calculate(participants, expenses, "p1");

        // Assert
        Assert.Equal("p1", summary.ViewerParticipantId);

        // RUB contour
        Assert.Equal(Currency.RUB, summary.Rub.Currency);
        Assert.Equal(5166.66m, summary.Rub.ViewerNetBalance);
        Assert.Equal(5166.66m, summary.Rub.NetBalancesByParticipant["p1"]);
        Assert.Equal(-1833.33m, summary.Rub.NetBalancesByParticipant["p2"]);
        Assert.Equal(-1833.33m, summary.Rub.NetBalancesByParticipant["p3"]);
        Assert.Equal(-1500.00m, summary.Rub.NetBalancesByParticipant["p4"]);

        // Check sum of balances == 0
        decimal rubSum = 0m;
        foreach (var v in summary.Rub.NetBalancesByParticipant.Values) rubSum += v;
        Assert.Equal(0.00m, rubSum);

        Assert.Equal(3, summary.Rub.Transfers.Count);

        // Transfer 1: p2 -> p1
        var t1 = summary.Rub.Transfers[0];
        Assert.Equal("p2", t1.DebtorParticipantId);
        Assert.Equal("Борис", t1.DebtorName);
        Assert.Equal("p1", t1.CreditorParticipantId);
        Assert.Equal("Анна", t1.CreditorName);
        Assert.Equal(1833.33m, t1.Amount);
        Assert.Equal(Currency.RUB, t1.Currency);
        Assert.Equal(SettlementMode.Sbp, t1.SettlementMode);
        Assert.Null(t1.RecipientPhoneE164);
        Assert.Null(t1.RecipientBankName);

        // Transfer 2: p3 -> p1
        var t2 = summary.Rub.Transfers[1];
        Assert.Equal("p3", t2.DebtorParticipantId);
        Assert.Equal("Виктор", t2.DebtorName);
        Assert.Equal("p1", t2.CreditorParticipantId);
        Assert.Equal("Анна", t2.CreditorName);
        Assert.Equal(1833.33m, t2.Amount);
        Assert.Equal(Currency.RUB, t2.Currency);
        Assert.Equal(SettlementMode.Sbp, t2.SettlementMode);
        Assert.Null(t2.RecipientPhoneE164);
        Assert.Null(t2.RecipientBankName);

        // Transfer 3: p4 -> p1 (virtual => Cash)
        var t3 = summary.Rub.Transfers[2];
        Assert.Equal("p4", t3.DebtorParticipantId);
        Assert.Equal("Дарья", t3.DebtorName);
        Assert.Equal("p1", t3.CreditorParticipantId);
        Assert.Equal("Анна", t3.CreditorName);
        Assert.Equal(1500.00m, t3.Amount);
        Assert.Equal(Currency.RUB, t3.Currency);
        Assert.Equal(SettlementMode.Cash, t3.SettlementMode);
        Assert.Null(t3.RecipientPhoneE164);
        Assert.Null(t3.RecipientBankName);

        // USD contour
        Assert.Equal(Currency.USD, summary.Usd.Currency);
        Assert.Equal(0.00m, summary.Usd.ViewerNetBalance);
        Assert.Equal(0.00m, summary.Usd.NetBalancesByParticipant["p1"]);
        Assert.Equal(80.00m, summary.Usd.NetBalancesByParticipant["p2"]);
        Assert.Equal(-40.00m, summary.Usd.NetBalancesByParticipant["p3"]);
        Assert.Equal(-40.00m, summary.Usd.NetBalancesByParticipant["p4"]);

        decimal usdSum = 0m;
        foreach (var v in summary.Usd.NetBalancesByParticipant.Values) usdSum += v;
        Assert.Equal(0.00m, usdSum);

        Assert.Equal(2, summary.Usd.Transfers.Count);

        // USD Transfer 1: p3 -> p2
        var ut1 = summary.Usd.Transfers[0];
        Assert.Equal("p3", ut1.DebtorParticipantId);
        Assert.Equal("Виктор", ut1.DebtorName);
        Assert.Equal("p2", ut1.CreditorParticipantId);
        Assert.Equal("Борис", ut1.CreditorName);
        Assert.Equal(40.00m, ut1.Amount);
        Assert.Equal(Currency.USD, ut1.Currency);
        Assert.Equal(SettlementMode.Sbp, ut1.SettlementMode);
        Assert.Null(ut1.RecipientPhoneE164);
        Assert.Null(ut1.RecipientBankName);

        // USD Transfer 2: p4 -> p2 (virtual => Cash)
        var ut2 = summary.Usd.Transfers[1];
        Assert.Equal("p4", ut2.DebtorParticipantId);
        Assert.Equal("Дарья", ut2.DebtorName);
        Assert.Equal("p2", ut2.CreditorParticipantId);
        Assert.Equal("Борис", ut2.CreditorName);
        Assert.Equal(40.00m, ut2.Amount);
        Assert.Equal(Currency.USD, ut2.Currency);
        Assert.Equal(SettlementMode.Cash, ut2.SettlementMode);
        Assert.Null(ut2.RecipientPhoneE164);
        Assert.Null(ut2.RecipientBankName);
    }

    #endregion

    #region TC-02. Приватность платёжных реквизитов получателя

    [Fact]
    public void TC_02_PaymentRequisitesPrivacy()
    {
        // Arrange
        var participants = new List<Participant>
        {
            new("p1", "Анна", ParticipantKind.Registered,
                new ParticipantProfile("p1", SettlementMode.Sbp, "+79991112233", "Т-Банк", true)),
            new("p2", "Борис", ParticipantKind.Registered,
                new ParticipantProfile("p2", SettlementMode.Sbp, "+79992223344", "Сбер", true)),
            new("p3", "Виктор", ParticipantKind.Registered,
                new ParticipantProfile("p3", SettlementMode.Sbp, "+79993334455", "Альфа-Банк", true)),
            new("p4", "Дарья", ParticipantKind.Virtual, null),
            new("p5", "Елена", ParticipantKind.Registered, null)
        };

        var sharesE1 = new List<ExpenseShare>
        {
            new("p1", 1500.00m), new("p2", 1500.00m),
            new("p3", 1500.00m), new("p4", 1500.00m)
        };
        var sharesE2 = new List<ExpenseShare>
        {
            new("p1", 333.34m), new("p2", 333.33m), new("p3", 333.33m)
        };
        var sharesE3 = new List<ExpenseShare>
        {
            new("p2", 40.00m), new("p3", 40.00m), new("p4", 40.00m)
        };

        var expenses = new List<Expense>
        {
            new("e1", "p1", "Такси из аэропорта", 6000.00m, Currency.RUB, DateOnly.FromDateTime(DateTime.UtcNow), sharesE1),
            new("e2", "p1", "Обед в кафе", 1000.00m, Currency.RUB, DateOnly.FromDateTime(DateTime.UtcNow), sharesE2),
            new("e3", "p2", "Экскурсия", 120.00m, Currency.USD, DateOnly.FromDateTime(DateTime.UtcNow), sharesE3)
        };

        // Act — debtor viewer (p2)
        var summaryDebtor = _service.Calculate(participants, expenses, "p2");

        // Assert — debtor viewer
        Assert.Equal(-1833.33m, summaryDebtor.Rub.ViewerNetBalance);
        Assert.Equal(80.00m, summaryDebtor.Usd.ViewerNetBalance);

        // Find transfer p2 -> p1 in RUB
        var directTransfer = Assert.Single(
            summaryDebtor.Rub.Transfers,
            t => t.DebtorParticipantId == "p2" && t.CreditorParticipantId == "p1");
        Assert.Equal(SettlementMode.Sbp, directTransfer.SettlementMode);
        Assert.Equal("+79991112233", directTransfer.RecipientPhoneE164);
        Assert.Equal("Т-Банк", directTransfer.RecipientBankName);

        // Act — non-debtor viewer (p5)
        var summaryObserver = _service.Calculate(participants, expenses, "p5");

        // Assert — observer: all requisites null
        Assert.Equal(0.00m, summaryObserver.Rub.ViewerNetBalance);
        Assert.Equal(0.00m, summaryObserver.Usd.ViewerNetBalance);

        foreach (var t in summaryObserver.Rub.Transfers)
        {
            Assert.Null(t.RecipientPhoneE164);
            Assert.Null(t.RecipientBankName);
        }
        foreach (var t in summaryObserver.Usd.Transfers)
        {
            Assert.Null(t.RecipientPhoneE164);
            Assert.Null(t.RecipientBankName);
        }
    }

    #endregion

    #region TC-03. Минимизация транзитивной цепочки переводов

    [Fact]
    public void TC_03_TransitiveDebtMinimization()
    {
        // Arrange
        var participants = new List<Participant>
        {
            new("p1", "Анна", ParticipantKind.Registered, null),
            new("p2", "Борис", ParticipantKind.Registered, null),
            new("p3", "Виктор", ParticipantKind.Registered, null)
        };

        var sharesE1 = new List<ExpenseShare> { new("p2", 1000.00m) };
        var sharesE2 = new List<ExpenseShare> { new("p3", 1000.00m) };

        var expenses = new List<Expense>
        {
            new("e1", "p1", "Расход 1", 1000.00m, Currency.RUB, DateOnly.FromDateTime(DateTime.UtcNow), sharesE1),
            new("e2", "p2", "Расход 2", 1000.00m, Currency.RUB, DateOnly.FromDateTime(DateTime.UtcNow), sharesE2)
        };

        // Act
        var summary = _service.Calculate(participants, expenses, "p1");

        // Assert
        Assert.Equal(1000.00m, summary.Rub.ViewerNetBalance);
        Assert.Equal(1000.00m, summary.Rub.NetBalancesByParticipant["p1"]);
        Assert.Equal(0.00m, summary.Rub.NetBalancesByParticipant["p2"]);
        Assert.Equal(-1000.00m, summary.Rub.NetBalancesByParticipant["p3"]);

        Assert.Single(summary.Rub.Transfers);

        var t = summary.Rub.Transfers[0];
        Assert.Equal("p3", t.DebtorParticipantId);
        Assert.Equal("Виктор", t.DebtorName);
        Assert.Equal("p1", t.CreditorParticipantId);
        Assert.Equal("Анна", t.CreditorName);
        Assert.Equal(1000.00m, t.Amount);
        Assert.Equal(Currency.RUB, t.Currency);
        Assert.Equal(SettlementMode.Cash, t.SettlementMode);
        Assert.Null(t.RecipientPhoneE164);
        Assert.Null(t.RecipientBankName);

        Assert.Empty(summary.Usd.Transfers);
    }

    #endregion

    #region TC-04. Граничный случай: отсутствие расходов и сведённый баланс

    [Fact]
    public void TC_04_EmptyExpensesAndBalanced()
    {
        // Arrange — набор А: пустой список расходов
        var participantsA = new List<Participant>
        {
            new("p1", "Анна", ParticipantKind.Registered, null),
            new("p2", "Борис", ParticipantKind.Registered, null)
        };
        var emptyExpenses = new List<Expense>();

        // Act
        var summaryA = _service.Calculate(participantsA, emptyExpenses, "p1");

        // Assert — набор А
        Assert.Equal(0.00m, summaryA.Rub.ViewerNetBalance);
        Assert.Equal(0.00m, summaryA.Usd.ViewerNetBalance);
        Assert.Equal(0.00m, summaryA.Rub.NetBalancesByParticipant["p1"]);
        Assert.Equal(0.00m, summaryA.Rub.NetBalancesByParticipant["p2"]);
        Assert.Equal(0.00m, summaryA.Usd.NetBalancesByParticipant["p1"]);
        Assert.Equal(0.00m, summaryA.Usd.NetBalancesByParticipant["p2"]);
        Assert.Empty(summaryA.Rub.Transfers);
        Assert.Empty(summaryA.Usd.Transfers);

        // Arrange — набор Б: расход только на себя
        var sharesB = new List<ExpenseShare> { new("p1", 500.00m) };
        var expensesB = new List<Expense>
        {
            new("e1", "p1", "Расход на себя", 500.00m, Currency.RUB, DateOnly.FromDateTime(DateTime.UtcNow), sharesB)
        };

        // Act
        var summaryB = _service.Calculate(participantsA, expensesB, "p1");

        // Assert — набор Б
        Assert.Equal(0.00m, summaryB.Rub.ViewerNetBalance);
        Assert.Equal(0.00m, summaryB.Usd.ViewerNetBalance);
        Assert.Equal(0.00m, summaryB.Rub.NetBalancesByParticipant["p1"]);
        Assert.Equal(0.00m, summaryB.Rub.NetBalancesByParticipant["p2"]);
        Assert.Equal(0.00m, summaryB.Usd.NetBalancesByParticipant["p1"]);
        Assert.Equal(0.00m, summaryB.Usd.NetBalancesByParticipant["p2"]);
        Assert.Empty(summaryB.Rub.Transfers);
        Assert.Empty(summaryB.Usd.Transfers);
    }

    #endregion

    #region TC-05. Получатель без согласия на раскрытие реквизитов

    [Fact]
    public void TC_05_NoConsentForRequisitesDisclosure()
    {
        // Arrange
        var participants = new List<Participant>
        {
            new("p1", "Анна", ParticipantKind.Registered,
                new ParticipantProfile("p1", SettlementMode.Sbp, "+79991112233", "Т-Банк", false)),
            new("p2", "Борис", ParticipantKind.Registered, null)
        };

        var shares = new List<ExpenseShare>
        {
            new("p1", 500.00m),
            new("p2", 500.00m)
        };

        var expenses = new List<Expense>
        {
            new("e1", "p1", "Билеты", 1000.00m, Currency.RUB, DateOnly.FromDateTime(DateTime.UtcNow), shares)
        };

        // Act
        var summary = _service.Calculate(participants, expenses, "p2");

        // Assert
        Assert.Equal(-500.00m, summary.Rub.ViewerNetBalance);
        Assert.Single(summary.Rub.Transfers);

        var t = summary.Rub.Transfers[0];
        Assert.Equal("p2", t.DebtorParticipantId);
        Assert.Equal("p1", t.CreditorParticipantId);
        Assert.Equal(500.00m, t.Amount);
        Assert.Equal(SettlementMode.Cash, t.SettlementMode);
        Assert.Null(t.RecipientPhoneE164);
        Assert.Null(t.RecipientBankName);
    }

    #endregion

    #region TC-06. Ошибочные случаи: нарушение входных инвариантов контракта

    [Fact]
    public void TC_06a_NullArguments()
    {
#pragma warning disable CS8625
        Assert.ThrowsAny<ArgumentNullException>(() =>
            _service.Calculate(null, new List<Expense>(), "p1"));

        Assert.ThrowsAny<ArgumentNullException>(() =>
            _service.Calculate(new List<Participant>(), null, "p1"));

        Assert.ThrowsAny<ArgumentNullException>(() =>
            _service.Calculate(new List<Participant>(), new List<Expense>(), null));
#pragma warning restore CS8625
    }

    [Fact]
    public void TC_06b_EmptyOrDuplicateParticipants()
    {
        // Пустой список
        Assert.ThrowsAny<ArgumentException>(() =>
            _service.Calculate(new List<Participant>(), new List<Expense>(), "p1"));

        // Дубликаты Id
        var participantsWithDupes = new List<Participant>
        {
            new("p1", "Анна", ParticipantKind.Registered, null),
            new("p1", "Анна2", ParticipantKind.Registered, null)
        };

        Assert.ThrowsAny<ArgumentException>(() =>
            _service.Calculate(participantsWithDupes, new List<Expense>(), "p1"));
    }

    [Fact]
    public void TC_06c_ViewerNotFound()
    {
        var participants = new List<Participant>
        {
            new("p1", "Анна", ParticipantKind.Registered, null)
        };

        Assert.ThrowsAny<ArgumentException>(() =>
            _service.Calculate(participants, new List<Expense>(), "unknown_id"));
    }

    [Fact]
    public void TC_06d_VirtualPayer()
    {
        var participants = new List<Participant>
        {
            new("p4", "Дарья", ParticipantKind.Virtual, null)
        };

        var shares = new List<ExpenseShare> { new("p4", 100.00m) };
        var expenses = new List<Expense>
        {
            new("e1", "p4", "Расход", 100.00m, Currency.RUB, DateOnly.FromDateTime(DateTime.UtcNow), shares)
        };

        Assert.ThrowsAny<ArgumentException>(() =>
            _service.Calculate(participants, expenses, "p4"));
    }

    [Fact]
    public void TC_06e_ShareAmountSumMismatch()
    {
        var participants = new List<Participant>
        {
            new("p1", "Анна", ParticipantKind.Registered, null),
            new("p2", "Борис", ParticipantKind.Registered, null)
        };

        var shares = new List<ExpenseShare>
        {
            new("p1", 2000.00m),
            new("p2", 2800.00m) // сумма = 4800.00m, а не 5000.00m
        };
        var expenses = new List<Expense>
        {
            new("e1", "p1", "Расход", 5000.00m, Currency.RUB, DateOnly.FromDateTime(DateTime.UtcNow), shares)
        };

        Assert.ThrowsAny<ArgumentException>(() =>
            _service.Calculate(participants, expenses, "p1"));
    }

    [Fact]
    public void TC_06f_InvalidExpenseAmount()
    {
        var participants = new List<Participant>
        {
            new("p1", "Анна", ParticipantKind.Registered, null)
        };

        // Amount == 0.00m
        var sharesZero = new List<ExpenseShare> { new("p1", 0.00m) };
        var expenseZero = new List<Expense>
        {
            new("e1", "p1", "Расход", 0.00m, Currency.RUB, DateOnly.FromDateTime(DateTime.UtcNow), sharesZero)
        };
        Assert.ThrowsAny<ArgumentException>(() =>
            _service.Calculate(participants, expenseZero, "p1"));

        // Amount < 0
        var expenseNegative = new List<Expense>
        {
            new("e1", "p1", "Расход", -50.00m, Currency.RUB, DateOnly.FromDateTime(DateTime.UtcNow), sharesZero)
        };
        Assert.ThrowsAny<ArgumentException>(() =>
            _service.Calculate(participants, expenseNegative, "p1"));

        // Amount has 3 decimal places
        var sharesThreeDec = new List<ExpenseShare> { new("p1", 100.123m) };
        var expenseThreeDec = new List<Expense>
        {
            new("e1", "p1", "Расход", 100.123m, Currency.RUB, DateOnly.FromDateTime(DateTime.UtcNow), sharesThreeDec)
        };
        Assert.ThrowsAny<ArgumentException>(() =>
            _service.Calculate(participants, expenseThreeDec, "p1"));
    }

    [Fact]
    public void TC_06g_InvalidSbpRequisites()
    {
        var participants = new List<Participant>
        {
            new("p1", "Анна", ParticipantKind.Registered,
                new ParticipantProfile("p1", SettlementMode.Sbp, "89991112233", "Т-Банк", true)),
            new("p2", "Борис", ParticipantKind.Registered, null)
        };

        var shares = new List<ExpenseShare> { new("p2", 100.00m) };
        var expenses = new List<Expense>
        {
            new("e1", "p1", "Расход", 100.00m, Currency.RUB, DateOnly.FromDateTime(DateTime.UtcNow), shares)
        };

        // Неверный формат телефона (не +7...)
        Assert.ThrowsAny<ArgumentException>(() =>
            _service.Calculate(participants, expenses, "p1"));

        // Пустой BankName
        var participantsEmptyBank = new List<Participant>
        {
            new("p1", "Анна", ParticipantKind.Registered,
                new ParticipantProfile("p1", SettlementMode.Sbp, "+79991112233", "", true)),
            new("p2", "Борис", ParticipantKind.Registered, null)
        };

        Assert.ThrowsAny<ArgumentException>(() =>
            _service.Calculate(participantsEmptyBank, expenses, "p1"));
    }

    #endregion

    #region TC-07. Производительность на максимальной нагрузке MVP

    [Fact]
    public void TC_07_PerformanceMaxLoad()
    {
        // Arrange: 15 registered participants
        var participants = new List<Participant>();
        for (int i = 1; i <= 15; i++)
        {
            // +7XXXXXXXXXX = 12 символов: +, 7, 10 цифр
            participants.Add(new(
                $"p{i}",
                $"Участник{i}",
                ParticipantKind.Registered,
                new ParticipantProfile($"p{i}", SettlementMode.Sbp, $"+7999{i:D7}", "Банк", true)));
        }

        // 200 expenses: 100 RUB + 100 USD
        var expenses = new List<Expense>();

        // Шаблоны долей для RUB: сумма строго равна 100.00m
        var rubShareTemplates = new List<ExpenseShare>
        {
            new("p2", 10.00m),
            new("p3", 20.00m),
            new("p4", 30.00m),
            new("p5", 40.00m) // 100 - 10 - 20 - 30 = 40
        };

        // Шаблоны долей для USD: сумма строго равна 50.00m
        var usdShareTemplates = new List<ExpenseShare>
        {
            new("p2", 10.00m),
            new("p3", 20.00m),
            new("p4", 20.00m) // 50 - 10 - 20 = 20
        };

        for (int i = 1; i <= 100; i++)
        {
            // БП-2: сумма долей строго равна Amount расхода
            var rubShares = new List<ExpenseShare>(rubShareTemplates);
            expenses.Add(new(
                $"erub{i}",
                "p1",
                $"Расход RUB {i}",
                100.00m,
                Currency.RUB,
                DateOnly.FromDateTime(DateTime.UtcNow),
                rubShares));
        }
        for (int i = 1; i <= 100; i++)
        {
            // БП-2: сумма долей строго равна Amount расхода
            var usdShares = new List<ExpenseShare>(usdShareTemplates);
            expenses.Add(new(
                $"eusd{i}",
                "p2",
                $"Расход USD {i}",
                50.00m,
                Currency.USD,
                DateOnly.FromDateTime(DateTime.UtcNow),
                usdShares));
        }

        // Act
        var stopwatch = Stopwatch.StartNew();
        var summary = _service.Calculate(participants, expenses, "p1");
        stopwatch.Stop();

        // Assert
        Assert.True(stopwatch.ElapsedMilliseconds <= 200,
            $"Время выполнения {stopwatch.ElapsedMilliseconds} мс превышает лимит 200 мс");

        decimal rubSum = 0m;
        foreach (var v in summary.Rub.NetBalancesByParticipant.Values) rubSum += v;
        Assert.Equal(0.00m, rubSum);

        decimal usdSum = 0m;
        foreach (var v in summary.Usd.NetBalancesByParticipant.Values) usdSum += v;
        Assert.Equal(0.00m, usdSum);
    }

    #endregion

    #region TC-08. Детерминированный жадный алгоритм без глобального перебора

    [Fact]
    public void TC_08_DeterministicGreedyAlgorithm()
    {
        // Arrange
        var participants = new List<Participant>
        {
            new("p1", "p1", ParticipantKind.Registered, null),
            new("p2", "p2", ParticipantKind.Registered, null),
            new("p3", "p3", ParticipantKind.Registered, null),
            new("p4", "p4", ParticipantKind.Registered, null),
            new("p5", "p5", ParticipantKind.Registered, null)
        };

        var sharesE1 = new List<ExpenseShare>
        {
            new("p3", 6.00m),
            new("p4", 1.00m)
        };
        var sharesE2 = new List<ExpenseShare>
        {
            new("p4", 3.00m),
            new("p5", 3.00m)
        };

        var expenses = new List<Expense>
        {
            new("e1", "p1", "Расход 1", 7.00m, Currency.RUB, DateOnly.FromDateTime(DateTime.UtcNow), sharesE1),
            new("e2", "p2", "Расход 2", 6.00m, Currency.RUB, DateOnly.FromDateTime(DateTime.UtcNow), sharesE2)
        };

        // Act
        var summary = _service.Calculate(participants, expenses, "p1");

        // Assert
        Assert.Equal(7.00m, summary.Rub.NetBalancesByParticipant["p1"]);
        Assert.Equal(6.00m, summary.Rub.NetBalancesByParticipant["p2"]);
        Assert.Equal(-6.00m, summary.Rub.NetBalancesByParticipant["p3"]);
        Assert.Equal(-4.00m, summary.Rub.NetBalancesByParticipant["p4"]);
        Assert.Equal(-3.00m, summary.Rub.NetBalancesByParticipant["p5"]);

        Assert.Empty(summary.Usd.Transfers);

        Assert.Equal(4, summary.Rub.Transfers.Count);

        // Transfer 1: p3 -> p1, 6.00m
        var t1 = summary.Rub.Transfers[0];
        Assert.Equal("p3", t1.DebtorParticipantId);
        Assert.Equal("p1", t1.CreditorParticipantId);
        Assert.Equal(6.00m, t1.Amount);

        // Transfer 2: p4 -> p2, 4.00m
        var t2 = summary.Rub.Transfers[1];
        Assert.Equal("p4", t2.DebtorParticipantId);
        Assert.Equal("p2", t2.CreditorParticipantId);
        Assert.Equal(4.00m, t2.Amount);

        // Transfer 3: p5 -> p2, 2.00m
        var t3 = summary.Rub.Transfers[2];
        Assert.Equal("p5", t3.DebtorParticipantId);
        Assert.Equal("p2", t3.CreditorParticipantId);
        Assert.Equal(2.00m, t3.Amount);

        // Transfer 4: p5 -> p1, 1.00m
        var t4 = summary.Rub.Transfers[3];
        Assert.Equal("p5", t4.DebtorParticipantId);
        Assert.Equal("p1", t4.CreditorParticipantId);
        Assert.Equal(1.00m, t4.Amount);
    }

    #endregion
}