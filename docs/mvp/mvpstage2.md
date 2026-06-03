# MVP Stage 2

## Цель

После Stage 1 у нас уже должен быть работающий базовый агент:

```text
- Agent Core
- PolicyConfig / UsageState / AgentStatus
- UsageCalculator
- AgentEngine.TickAsync
- JSON storage
- Worker loop
- WindowsIdleStateProvider
- WindowsBlockingService через LockWorkStation
- core-тесты
```

Stage 2 — это превращение локального агента в управляемую систему:

```text
ChildAgent API → ParentHost → React UI → LAN discovery → Status UI → Windows Service install
```

---

## Стек Stage 2

```text
Backend:
- .NET 8 LTS
- ASP.NET Core Minimal API
- System.Text.Json
- HttpClientFactory
- xUnit
- FluentAssertions

Frontend:
- React
- TypeScript
- Vite
- fetch API или axios
- простой CSS / CSS modules

Windows:
- Worker Service
- Windows Service install позже
- localhost/LAN HTTP API
- UDP discovery позже

Storage:
- JSON files
```

На этом этапе всё еще не нужны:

```text
- SQLite
- SignalR
- PostgreSQL
- JWT
- cloud backend
- Docker
- anti-bypass
```

---

## Общая цель Stage 2

К концу Stage 2 должно работать:

```text
Parent PC:
  React UI
     ↓
  ParentHost
     ↓ LAN
Child PC:
  ChildAgent API
     ↓
  AgentEngine
```

Родитель должен уметь:

```text
- увидеть Child PC
- посмотреть статус
- посмотреть текущий config
- изменить дневной лимит
- продлить время
- заблокировать вручную
- снять manual lock
- посмотреть events
```

---

## Шаг 1 — ChildAgent API

Сначала нужно добавить API прямо в `ChildBlocking.Agent.Service`.

Минимальные endpoints:

```text
GET  /status
GET  /config
PUT  /config
POST /extend
POST /lock
POST /unlock
GET  /events
```

---

## Шаг 1.1 — DTO для Agent API

В `ChildBlocking.Shared` добавить DTO:

```text
AgentStatusDto
PolicyConfigDto
ExtendTimeRequest
ManualCommandResponse
EventLogItemDto
```

Пример:

```csharp
public sealed record AgentStatusDto
{
    public int DailyLimitSeconds { get; init; }
    public int UsedTodaySeconds { get; init; }
    public int ExtraTimeSeconds { get; init; }
    public int RemainingSeconds { get; init; }
    public bool IsUserLoggedIn { get; init; }
    public bool IsLocked { get; init; }
    public bool IsIdle { get; init; }
    public string State { get; init; } = "Unknown";
}
```

```csharp
public sealed record ExtendTimeRequest
{
    public int ExtraSeconds { get; init; }
    public string? Reason { get; init; }
}
```

```csharp
public sealed record ManualCommandResponse
{
    public bool Success { get; init; }
    public string? Message { get; init; }
}
```

---

## Шаг 1.2 — добавить Minimal API в Agent.Service

В `ChildBlocking.Agent.Service` добавить hosting для API.

Примерная идея:

```csharp
var builder = WebApplication.CreateBuilder(args);

builder.Services.AddSingleton<AgentEngine>();
builder.Services.AddSingleton<IPolicyStorage, JsonPolicyStorage>();
builder.Services.AddSingleton<IUsageStorage, JsonUsageStorage>();
builder.Services.AddSingleton<IBlockingService, WindowsBlockingService>();
builder.Services.AddHostedService<Worker>();

var app = builder.Build();

app.MapGet("/status", async (AgentEngine engine, CancellationToken ct) =>
{
    var status = await engine.GetStatusAsync(ct);
    return Results.Ok(status);
});

app.MapGet("/config", async (IPolicyStorage storage, CancellationToken ct) =>
{
    var config = await storage.LoadAsync(ct);
    return Results.Ok(config);
});

app.MapPut("/config", async (
    PolicyConfig config,
    IPolicyStorage storage,
    AgentEngine engine,
    CancellationToken ct) =>
{
    await storage.SaveAsync(config, ct);
    await engine.ReloadPolicyAsync(ct);
    return Results.Ok();
});

app.MapPost("/extend", async (
    ExtendTimeRequest request,
    AgentEngine engine,
    CancellationToken ct) =>
{
    await engine.ExtendTimeAsync(request.ExtraSeconds, request.Reason, ct);
    return Results.Ok(new ManualCommandResponse { Success = true });
});

app.MapPost("/lock", async (AgentEngine engine, CancellationToken ct) =>
{
    await engine.ManualLockAsync(ct);
    return Results.Ok(new ManualCommandResponse { Success = true });
});

app.MapPost("/unlock", async (AgentEngine engine, CancellationToken ct) =>
{
    await engine.ManualUnlockAsync(ct);
    return Results.Ok(new ManualCommandResponse { Success = true });
});

app.MapGet("/events", async (IEventLog eventLog, CancellationToken ct) =>
{
    var events = await eventLog.ReadLatestAsync(100, ct);
    return Results.Ok(events);
});

app.Run();
```

На старте можно слушать только localhost:

```text
http://localhost:5055
```

Потом включить LAN binding:

```text
http://0.0.0.0:5055
```

---

## Шаг 1.3 — тесты ChildAgent API

Сначала тестировать не через реальный Windows API, а через fake services.

Тесты:

```text
GET_status_ReturnsCurrentStatus
GET_config_ReturnsPolicyConfig
PUT_config_SavesPolicyConfig
POST_extend_AddsExtraTime
POST_lock_CallsManualLock
POST_unlock_ClearsManualLock
GET_events_ReturnsLatestEvents
```

Для API-тестов можно использовать:

```text
Microsoft.AspNetCore.Mvc.Testing
WebApplicationFactory
```

Но если это усложняет старт, можно сначала покрыть `AgentEngine` и storage, а API проверить manual smoke-тестами через curl/Postman.

Smoke-тесты:

```powershell
curl http://localhost:5055/status
curl http://localhost:5055/config
curl -X POST http://localhost:5055/extend -H "Content-Type: application/json" -d "{\"extraSeconds\":900,\"reason\":\"test\"}"
```

---

## Шаг 2 — Event Log

Перед ParentHost лучше привести event log к нормальному формату.

Формат:

```text
events.log = JSONL
одна строка = одно событие
```

Пример события:

```json
{"timestamp":"2026-06-03T12:00:00Z","level":"Info","eventType":"AgentStarted","message":"Agent started","data":{}}
```

Модель:

```csharp
public sealed record EventLogItem
{
    public DateTimeOffset Timestamp { get; init; }
    public string Level { get; init; } = "Info";
    public string EventType { get; init; } = "";
    public string Message { get; init; } = "";
    public Dictionary<string, object?> Data { get; init; } = new();
}
```

Тесты:

```text
EventLog_AppendsJsonLine
EventLog_ReadLatest_ReturnsNewestItems
EventLog_ReadLatest_IgnoresBrokenLines
```

---

## Шаг 3 — ParentHost

Создать проект:

```powershell
dotnet new web -n ChildBlocking.ParentHost -o csharp/src/ChildBlocking.ParentHost
dotnet sln add csharp/src/ChildBlocking.ParentHost
dotnet add csharp/src/ChildBlocking.ParentHost reference csharp/src/ChildBlocking.Shared
```

ParentHost — это локальный mini-backend на компьютере родителя.

Он должен:

```text
- хранить список Child PC
- проксировать команды к ChildAgent API
- отдавать React UI позже
- делать discovery позже
```

---

## Шаг 3.1 — parent-config.json

Пока без базы.

Путь для разработки:

```text
./data/parent-config.json
```

Потом:

```text
%AppData%\ChildBlocking\parent-config.json
```

Модель:

```csharp
public sealed record ParentConfig
{
    public int SchemaVersion { get; init; } = 1;
    public List<ChildDeviceConfig> Children { get; init; } = [];
}
```

```csharp
public sealed record ChildDeviceConfig
{
    public string Id { get; init; } = "";
    public string DisplayName { get; init; } = "";
    public string Host { get; init; } = "";
    public int Port { get; init; } = 5055;
}
```

---

## Шаг 3.2 — ParentHost API

Endpoints:

```text
GET    /api/children
POST   /api/children
DELETE /api/children/{id}

GET    /api/children/{id}/status
GET    /api/children/{id}/config
PUT    /api/children/{id}/config
POST   /api/children/{id}/extend
POST   /api/children/{id}/lock
POST   /api/children/{id}/unlock
GET    /api/children/{id}/events
```

Discovery позже:

```text
GET /api/discovery
```

Важно: ParentHost не считает время и не принимает решение о блокировке.

Он только вызывает ChildAgent API.

---

## Шаг 3.3 — AgentClient

В ParentHost сделать клиент:

```text
IAgentClient
HttpAgentClient
```

Методы:

```csharp
public interface IAgentClient
{
    Task<AgentStatusDto> GetStatusAsync(ChildDeviceConfig child, CancellationToken ct);
    Task<PolicyConfig> GetConfigAsync(ChildDeviceConfig child, CancellationToken ct);
    Task SetConfigAsync(ChildDeviceConfig child, PolicyConfig config, CancellationToken ct);
    Task ExtendAsync(ChildDeviceConfig child, ExtendTimeRequest request, CancellationToken ct);
    Task LockAsync(ChildDeviceConfig child, CancellationToken ct);
    Task UnlockAsync(ChildDeviceConfig child, CancellationToken ct);
    Task<IReadOnlyList<EventLogItemDto>> GetEventsAsync(ChildDeviceConfig child, CancellationToken ct);
}
```

Тесты:

```text
ParentHost_GET_children_ReturnsConfiguredChildren
ParentHost_POST_children_AddsChild
ParentHost_DELETE_children_RemovesChild
ParentHost_GET_status_ProxiesToAgent
ParentHost_PUT_config_ProxiesToAgent
ParentHost_POST_extend_ProxiesToAgent
```

---

## Шаг 4 — React UI

Создать Vite app:

```powershell
npm create vite@latest csharp/src/ChildBlocking.ParentUi -- --template react-ts
cd csharp/src/ChildBlocking.ParentUi
npm install
```

Минимальные экраны:

```text
1. Children list
2. Add child by IP/name
3. Child status card
4. Config editor
5. Manual commands
6. Events viewer
```

---

## Шаг 4.1 — API client в React

Файлы:

```text
src/api/parentHostClient.ts
src/types.ts
```

Методы:

```typescript
getChildren()
addChild()
deleteChild()
getChildStatus()
getChildConfig()
setChildConfig()
extendChildTime()
lockChild()
unlockChild()
getChildEvents()
```

На старте можно без state manager:

```text
useState
useEffect
fetch
```

---

## Шаг 4.2 — минимальный UI

Не делать красивый дизайн.

Достаточно:

```text
- список детей/ПК слева
- статус справа
- форма лимита
- кнопки +15, +30, lock, unlock
- таблица events
```

Статус показывать так:

```text
Remaining: 01:25 / 02:00
Used today: 00:35
State: Active
Connection: Online
```

---

## Шаг 4.3 — React тесты

На этом этапе можно ограничиться минимумом.

Тесты:

```text
renders children list
shows child status
calls extend endpoint when button clicked
shows error when child offline
```

Можно использовать:

```text
Vitest
React Testing Library
```

Но если UI еще сильно меняется, лучше пока сделать smoke-тесты руками.

---

## Шаг 5 — LAN Auto-discovery

Discovery нужен для MVP, но после ручного ParentHost flow.

Сначала сделать manual IP/name, потом discovery.

---

## Шаг 5.1 — Discovery protocol

MVP discovery:

```text
ParentHost → UDP broadcast
ChildAgent → UDP response
```

Request:

```json
{
  "type": "ChildBlocking.DiscoveryRequest",
  "protocolVersion": 1
}
```

Response:

```json
{
  "type": "ChildBlocking.DiscoveryResponse",
  "protocolVersion": 1,
  "deviceName": "CHILD-PC",
  "host": "192.168.1.45",
  "port": 5055,
  "agentVersion": "0.1.0"
}
```

Порт discovery, например:

```text
5056/udp
```

---

## Шаг 5.2 — ChildAgent Discovery listener

В `ChildBlocking.Agent.Service` добавить hosted service:

```text
DiscoveryResponderService
```

Он:

```text
- слушает UDP 5056
- получает discovery request
- отвечает deviceName, host, port, version
```

---

## Шаг 5.3 — ParentHost discovery

В ParentHost добавить:

```text
DiscoveryScanner
```

Endpoint:

```text
GET /api/discovery
```

Он:

```text
- отправляет UDP broadcast
- ждет ответы 1-3 секунды
- возвращает найденные устройства
```

Тесты:

```text
DiscoveryResponse_CanBeSerialized
DiscoveryScanner_IgnoresInvalidPackets
DiscoveryScanner_ReturnsValidDevices
```

Интеграционно discovery лучше тестировать вручную в одной LAN.

---

## Шаг 6 — ChildAgent Status UI

После API и ParentHost можно делать UI ребенка.

Для MVP:

```text
ChildBlocking.Agent.StatusUi
```

Это отдельный user-session процесс.

Он показывает:

```text
remaining / total limit
warnings
current state
```

Не содержит enforcement logic.

---

## Шаг 6.1 — IPC между Service и Status UI

Детали IPC определены в Architecture.

Варианты:

```text
- named pipes
- localhost HTTP
- gRPC over localhost
```

Для MVP проще:

```text
StatusUi читает:
GET http://localhost:5055/status
```

То есть используем локальный HTTP endpoint сервиса.

---

## Шаг 6.2 — Windows UI форма

Точный вариант обсудить позже.

Возможные варианты:

```text
- маленькое окно
- tray bubble/notification
- toast notification
- control panel / small dashboard
- overlay-like status widget
```

Для первого MVP можно начать с простого окна:

```text
Remaining: 01:25 / 02:00
State: Active
```

---

## Шаг 7 — Windows Service install

Только когда консольный worker стабильно работает.

Добавить поддержку Windows Service:

```csharp
builder.Services.AddWindowsService();
```

Команды установки потом можно оформить в PowerShell script:

```powershell
sc.exe create ChildBlocking.Agent binPath= "C:\Path\To\ChildBlocking.Agent.Service.exe"
sc.exe start ChildBlocking.Agent
```

Позже лучше сделать нормальный installer.

---

## Шаг 8 — Stage 2 тестовый сценарий

Полный manual test:

```text
1. Запустить ChildAgent.Service на Child PC
2. Проверить GET /status
3. Проверить PUT /config с лимитом 5 минут
4. Запустить ParentHost на Parent PC
5. Добавить Child PC вручную по IP
6. Открыть React UI
7. Увидеть статус ребенка
8. Нажать +15 минут
9. Проверить, что remaining увеличился
10. Нажать Lock
11. Проверить, что компьютер заблокировался
12. Нажать Unlock
13. Проверить, что unlock не дает extra time
14. Проверить events
15. Проверить auto-discovery
16. Перезагрузить Child PC
17. Проверить, что usage/config сохранились
```

---

## Stage 2 Milestone

Stage 2 готов, когда:

```text
- ChildAgent API работает
- ParentHost может управлять ChildAgent
- React UI показывает статус
- React UI меняет config
- React UI умеет extend / lock / unlock
- events видны родителю
- manual IP/name работает
- LAN auto-discovery работает
- ChildAgent Status UI показывает remaining / total
- агент можно запустить как Windows Service
```

---

## Что НЕ делать в Stage 2

Пока не делать:

```text
- авторизацию
- pairing token enforcement
- JWT
- cloud backend
- PostgreSQL
- SQLite
- SignalR
- сложный installer
- anti-bypass
- WTSDisconnectSession
- Sleep fallback
- красивый UI
```

---

## Рекомендуемый порядок Stage 2

```text
1. ChildAgent API
2. EventLog JSONL
3. ParentHost project
4. ParentHost parent-config.json
5. ParentHost proxy API
6. React UI basic dashboard
7. Manual IP/name flow
8. LAN auto-discovery
9. ChildAgent Status UI
10. Windows Service install
11. End-to-end manual testing
```

---

## Переход к следующему этапу

После Stage 2 можно переходить к Stage 3:

```text
- стабилизация Windows Service
- улучшение session detection
- нормальный Status UI
- улучшение discovery UX
- упаковка приложения
- минимальный installer
- больше integration tests
```
