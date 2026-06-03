# MVP Stage 1

## Цель

Начинать надо **не с UI и не с блокировки**, а с маленького проверяемого ядра агента:

```text
config → usage → расчет времени → persistence → тесты
```

---

## Стек для старта

```text
.NET 9 или .NET 8 LTS
C#
xUnit
FluentAssertions
System.Text.Json
ASP.NET Core Minimal API
React + TypeScript + Vite позже
```

Для MVP лучше взять:

```text
.NET 8 LTS
```

Потому что это спокойнее для Windows Service и долгоживущего локального приложения.

---

## Структура solution

Создать solution так:

```text
/csharp/src
  /ChildBlocking.Agent.Core
  /ChildBlocking.Agent.Windows
  /ChildBlocking.Agent.Service
  /ChildBlocking.Agent.StatusUi
  /ChildBlocking.ParentHost
  /ChildBlocking.ParentUi
  /ChildBlocking.Shared

/csharp/tests
  /ChildBlocking.Agent.Core.Tests
  /ChildBlocking.ParentHost.Tests

/docs
```

На старте реально нужны только:

```text
ChildBlocking.Agent.Core
ChildBlocking.Agent.Windows
ChildBlocking.Agent.Service
ChildBlocking.Shared
ChildBlocking.Agent.Core.Tests
```

`ParentHost` и `React UI` лучше не трогать, пока агент не умеет считать время.

---

## Что где лежит

```text
ChildBlocking.Shared
  DTO, API contracts, common enums

ChildBlocking.Agent.Core
  бизнес-логика агента
  подсчет времени
  policy
  usage
  state machine
  storage interfaces
  platform interfaces

ChildBlocking.Agent.Windows
  Windows-реализация платформенных интерфейсов
  idle detection
  session detection
  LockWorkStation

ChildBlocking.Agent.Service
  hosted service / worker
  DI
  main loop
  local files
  Agent API

ChildBlocking.Agent.StatusUi
  UI ребенка
  позже

ParentHost
  mini-backend родителя
  позже

ParentUi
  React
  позже
```

---

## Шаг 1 — создать solution

```powershell
mkdir ChildBlocking
cd ChildBlocking

dotnet new sln -n ChildBlocking

mkdir csharp
mkdir csharp\src
mkdir csharp\tests
mkdir docs
```

Проекты:

```powershell
dotnet new classlib -n ChildBlocking.Shared -o csharp/src/ChildBlocking.Shared
dotnet new classlib -n ChildBlocking.Agent.Core -o csharp/src/ChildBlocking.Agent.Core
dotnet new classlib -n ChildBlocking.Agent.Windows -o csharp/src/ChildBlocking.Agent.Windows
dotnet new worker -n ChildBlocking.Agent.Service -o csharp/src/ChildBlocking.Agent.Service
dotnet new xunit -n ChildBlocking.Agent.Core.Tests -o csharp/tests/ChildBlocking.Agent.Core.Tests
```

Добавить в solution:

```powershell
dotnet sln add csharp/src/ChildBlocking.Shared
dotnet sln add csharp/src/ChildBlocking.Agent.Core
dotnet sln add csharp/src/ChildBlocking.Agent.Windows
dotnet sln add csharp/src/ChildBlocking.Agent.Service
dotnet sln add csharp/tests/ChildBlocking.Agent.Core.Tests
```

References:

```powershell
dotnet add csharp/src/ChildBlocking.Agent.Core reference csharp/src/ChildBlocking.Shared
dotnet add csharp/src/ChildBlocking.Agent.Windows reference csharp/src/ChildBlocking.Agent.Core
dotnet add csharp/src/ChildBlocking.Agent.Service reference csharp/src/ChildBlocking.Agent.Core
dotnet add csharp/src/ChildBlocking.Agent.Service reference csharp/src/ChildBlocking.Agent.Windows
dotnet add csharp/tests/ChildBlocking.Agent.Core.Tests reference csharp/src/ChildBlocking.Agent.Core
```

Тестовые пакеты:

```powershell
dotnet add csharp/tests/ChildBlocking.Agent.Core.Tests package FluentAssertions
```

---

## Шаг 2 — модели данных

Начать с моделей, без Windows API.

В `ChildBlocking.Shared`:

```text
PolicyConfig
UsageState
AgentStatus
BlockingState
SessionState
IdleState
```

Минимальные поля:

```csharp
public sealed record PolicyConfig
{
    public int SchemaVersion { get; init; } = 1;
    public int DailyLimitSeconds { get; init; }
    public int IdleTimeoutSeconds { get; init; } = 300;
    public int WarningGraceSeconds { get; init; } = 10;
}
```

```csharp
public sealed record UsageState
{
    public int SchemaVersion { get; init; } = 1;
    public DateOnly Date { get; init; }
    public int UsedTodaySeconds { get; init; }
    public int ExtraTimeSeconds { get; init; }
    public string[] WarningsShown { get; init; } = [];
}
```

```csharp
public sealed record AgentStatus
{
    public int DailyLimitSeconds { get; init; }
    public int UsedTodaySeconds { get; init; }
    public int ExtraTimeSeconds { get; init; }
    public int RemainingSeconds { get; init; }
    public bool IsLocked { get; init; }
    public bool IsIdle { get; init; }
    public bool IsUserLoggedIn { get; init; }
}
```

---

## Шаг 3 — platform interfaces

В `ChildBlocking.Agent.Core`:

```csharp
public interface ISessionStateProvider
{
    Task<SessionState> GetCurrentAsync(CancellationToken cancellationToken);
}

public interface IIdleStateProvider
{
    Task<IdleState> GetCurrentAsync(CancellationToken cancellationToken);
}

public interface IBlockingService
{
    Task LockAsync(CancellationToken cancellationToken);
}

public interface IUsageStorage
{
    Task<UsageState> LoadAsync(CancellationToken cancellationToken);
    Task SaveAsync(UsageState state, CancellationToken cancellationToken);
}

public interface IPolicyStorage
{
    Task<PolicyConfig> LoadAsync(CancellationToken cancellationToken);
    Task SaveAsync(PolicyConfig config, CancellationToken cancellationToken);
}
```

Смысл: `Agent.Core` вообще не знает, что такое Windows.

---

## Шаг 4 — чистая логика подсчета времени

Сделать сервис:

```text
UsageCalculator
```

Он должен уметь:

```text
- считать remainingSeconds
- понимать, надо ли учитывать текущую секунду
- делать daily reset
- применять extra time
```

Минимальный метод:

```csharp
public sealed class UsageCalculator
{
    public int CalculateRemainingSeconds(PolicyConfig policy, UsageState usage)
    {
        return policy.DailyLimitSeconds + usage.ExtraTimeSeconds - usage.UsedTodaySeconds;
    }

    public bool ShouldCountTime(
        SessionState session,
        IdleState idle,
        PolicyConfig policy,
        UsageState usage)
    {
        var remaining = CalculateRemainingSeconds(policy, usage);

        return session.IsUserLoggedIn
            && !session.IsLocked
            && !session.IsSleeping
            && !idle.IsIdle
            && remaining > 0;
    }
}
```

---

## Шаг 5 — первые тесты

Вот с этого реально начинать.

Тесты:

```text
CalculateRemainingSeconds_ReturnsLimitMinusUsed
CalculateRemainingSeconds_IncludesExtraTime
ShouldCountTime_WhenUserActive_ReturnsTrue
ShouldCountTime_WhenSessionLocked_ReturnsFalse
ShouldCountTime_WhenIdle_ReturnsFalse
ShouldCountTime_WhenSleeping_ReturnsFalse
ShouldCountTime_WhenNoRemainingTime_ReturnsFalse
DailyReset_WhenDateChanged_ResetsUsedAndExtraTime
ExtendTime_AddsExtraSeconds
```

Пример:

```csharp
[Fact]
public void CalculateRemainingSeconds_IncludesExtraTime()
{
    var calculator = new UsageCalculator();

    var policy = new PolicyConfig
    {
        DailyLimitSeconds = 7200
    };

    var usage = new UsageState
    {
        Date = new DateOnly(2026, 6, 3),
        UsedTodaySeconds = 5400,
        ExtraTimeSeconds = 1800
    };

    var remaining = calculator.CalculateRemainingSeconds(policy, usage);

    remaining.Should().Be(3600);
}
```

Это даст уверенность, что ядро работает без Windows, UI и сети.

---

## Шаг 6 — Agent Engine

После calculator сделать:

```text
AgentEngine
```

Он делает один “тик”:

```text
TickAsync()
```

Логика:

```text
1. Load policy
2. Load usage
3. Get session state
4. Get idle state
5. Reset day if needed
6. If should count time → usedTodaySeconds += 1
7. Calculate remaining
8. If remaining <= 0 and session unlocked → request blocking
9. Save usage
10. Return AgentStatus
```

Важно: сначала сделать `TickAsync()` тестируемым через fake providers.

---

## Шаг 7 — тесты AgentEngine

Тесты:

```text
Tick_WhenActive_IncrementsUsedTime
Tick_WhenIdle_DoesNotIncrementUsedTime
Tick_WhenLocked_DoesNotIncrementUsedTime
Tick_WhenLimitExceeded_CallsBlockingService
Tick_WhenLimitExceededAndLocked_DoesNotCallBlockingAgain
Tick_WhenDateChanged_ResetsUsage
Tick_ReturnsCorrectStatus
```

Это главный milestone.

До него не надо делать UI.

---

## Шаг 8 — JSON storage

После того как core покрыт тестами, сделать JSON storage:

```text
JsonPolicyStorage
JsonUsageStorage
JsonEventLog
```

Путь для MVP:

```text
C:\ProgramData\ChildBlocking\
  config.json
  usage.json
  events.log
```

Но для разработки можно начинать с:

```text
./data/config.json
./data/usage.json
./data/events.log
```

Тесты:

```text
JsonPolicyStorage_CreatesDefaultConfig_WhenFileMissing
JsonUsageStorage_RoundtripsUsageState
JsonUsageStorage_HandlesSchemaVersion
JsonUsageStorage_WritesValidJson
```

---

## Шаг 9 — Windows idle/session detection

Только теперь идти в Windows-specific.

В `ChildBlocking.Agent.Windows`:

```text
WindowsSessionStateProvider
WindowsIdleStateProvider
WindowsBlockingService
```

Начать с самого простого:

```text
WindowsIdleStateProvider:
- GetLastInputInfo
```

`WindowsBlockingService`:

```text
LockWorkStation
```

А session/sleep можно сначала сделать упрощенно:

```text
IsUserLoggedIn = true
IsLocked = false
IsSleeping = false
```

И постепенно усложнять.

---

## Шаг 10 — Worker Service loop

В `ChildBlocking.Agent.Service`:

```text
Worker.cs
```

Цикл:

```csharp
while (!stoppingToken.IsCancellationRequested)
{
    await engine.TickAsync(stoppingToken);
    await Task.Delay(TimeSpan.FromSeconds(1), stoppingToken);
}
```

На этом этапе сервис можно запускать как консольное приложение:

```powershell
dotnet run --project csharp/src/ChildBlocking.Agent.Service
```

Windows Service install — позже.

---

## Первый milestone

Первый настоящий результат должен быть такой:

```text
- есть config.json
- есть usage.json
- сервис запускается из консоли
- каждую секунду считает usage
- idle не считается
- remainingSeconds пересчитывается
- при лимите 0 вызывает LockWorkStation
- все core-правила покрыты тестами
```

---

## Что НЕ делать в начале

Пока не делать:

```text
React UI
ParentHost
LAN discovery
Windows Service install
Status UI
SignalR
SQLite
pairing token
anti-bypass
WTSDisconnectSession
Sleep
```

Это всё позже.

---

## Самый первый порядок задач

```text
1. Создать solution
2. Создать Shared/Core/Windows/Service/Test проекты
3. Описать модели PolicyConfig, UsageState, AgentStatus
4. Описать platform interfaces
5. Реализовать UsageCalculator
6. Покрыть UsageCalculator тестами
7. Реализовать AgentEngine.TickAsync
8. Покрыть AgentEngine тестами через fake providers
9. Реализовать JSON storage
10. Подключить Worker loop
11. Добавить WindowsIdleStateProvider
12. Добавить WindowsBlockingService через LockWorkStation
```

После этого можно переходить к `ChildAgent API`, потом к `ParentHost`, потом к React.
