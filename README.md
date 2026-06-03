# ChildBlocking MVP Stage 1 Code

This archive contains the Stage 1 implementation skeleton for the ChildBlocking MVP.

## Contents

```text
ChildBlocking.sln
csharp/src/ChildBlocking.Shared
csharp/src/ChildBlocking.Agent.Core
csharp/src/ChildBlocking.Agent.Windows
csharp/src/ChildBlocking.Agent.Service
csharp/tests/ChildBlocking.Agent.Core.Tests
docs/mvpstage1.md
```

## How to run

```powershell
dotnet restore
dotnet test
dotnet run --project csharp/src/ChildBlocking.Agent.Service
```

## Stage 1 scope

```text
- core models
- platform interfaces
- UsageCalculator
- AgentEngine.TickAsync
- JSON config/usage/events storage
- Windows idle provider
- Windows LockWorkStation service
- Worker loop
- unit tests
```

## Out of scope for Stage 1

```text
- ParentHost
- React UI
- ChildAgent API
- LAN discovery
- Status UI
- Windows Service installer
- SignalR
- SQLite
- authentication
- anti-bypass
```
