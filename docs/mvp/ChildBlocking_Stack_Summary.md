# Stack Selection Summary for ChildBlocking

## Context

The application is intended for home use. The expected load is minimal: only a few database writes per day.

A full user-facing Windows client is not currently planned. The parent interface is SPA-based, but a local ChildAgent service is required on the child computer.

---

## Currently Selected MVP Stack

```text
ParentHost: ASP.NET Core Minimal API
ChildAgent: .NET Worker Service
ChildAgent storage: JSON files
ParentHost storage: JSON file
UI: React + TypeScript + Vite
Network: LAN
Cloud backend: no
Central DB: no
Authorization/authentication: no
Strong anti-bypass/tamper-protection: no
Deploy: regular local launch
```

SQLite, SignalR, PostgreSQL, JWT, and cloud backend are post-MVP options.


---

## Why JSON First, SQLite Later

PostgreSQL is not needed at the start.

For the MVP, JSON files are enough because:

- the load is very small;
- there is no central server;
- the Child Agent is the source of truth;
- local config/usage/events are simple;
- installation and debugging are easier.

SQLite is a good post-MVP step if JSON files become insufficient.

Main rule: do not bind business logic directly to SQLite.

A storage layer is needed:

```text
Storage / Repository
```

Then later it will be possible to replace:

```text
SQLite → PostgreSQL
```

without rewriting the whole application.

---

## SignalR Status

SignalR is not required for the current local MVP.

It can be added later for live updates between ParentHost and React UI.

SignalR role:

```text
server → SPA:
- update device status;
- update remaining time;
- show online/offline;
- show command execution result.
```

REST API remains responsible for regular actions:

```text
SPA → API:
- set limit;
- extend time;
- block;
- unblock;
- get history.
```

SignalR must not replace all business logic. It is needed only for realtime updates.

---

## Backend Options Considered

### 1. ASP.NET Core Minimal API

Current choice.

Pros:

- simple start;
- little boilerplate;
- works well with React SPA;
- good fit for ParentHost;
- can run on Windows / Linux / macOS;
- JSON storage is simple for MVP;
- SQLite/EF Core and SignalR remain available later.

Cons:

- without a Windows client, .NET is not the only possible choice;
- as the project grows, a stricter structure may be needed.

Conclusion:

```text
Best balance for MVP.
```

---

### 2. Go

A good second option.

Pros:

- simple runtime;
- single binary;
- fast;
- well-suited for a small self-hosted server.

Cons:

- no SignalR;
- realtime would have to be implemented manually through WebSocket/SSE;
- more manual work around auth, migrations, and architecture.

Conclusion:

```text
A good choice if minimalism and simple deployment are more important.
```

---

### 3. Java / Spring Boot

A good but heavier option.

Pros:

- mature backend;
- many ready-made tools for security/auth;
- scales well;
- works well on Linux / macOS / Windows.

Cons:

- excessive for a home application;
- more boilerplate;
- heavier runtime;
- realtime is not as convenient as SignalR in .NET;
- SQLite can be used, but Spring Boot is usually more comfortable with PostgreSQL/MySQL.

Conclusion:

```text
Good for a large enterprise/SaaS project, but excessive for the current MVP.
```

---

### 4. Rust

Technically strong, but expensive in development time.

Pros:

- fast;
- reliable;
- small runtime;
- single binary;
- well-suited for self-hosted apps.

Cons:

- MVP takes longer to build;
- more manual work;
- auth, migrations, and realtime are more complex;
- higher entry barrier;
- less backend “magic” out of the box.

Conclusion:

```text
Technically elegant, but overkill for a home MVP.
```

---

## Current Ranking

```text
1. ASP.NET Core Minimal API
2. Go
3. Java Spring Boot
4. Rust
```

---

## Final Decision for Current MVP

```text
ParentHost:
- ASP.NET Core Minimal API
- local JSON config
- REST API for React UI
- LAN communication with ChildAgent

ChildAgent:
- .NET Worker Service
- local JSON config/usage/events
- platform abstraction for session/idle/blocking
- local/LAN Agent API

Frontend:
- React
- TypeScript
- Vite

Deploy:
- local launch
- Windows Service for ChildAgent
```

## Target / Post-MVP Options

```text
Storage:
- SQLite after JSON becomes insufficient
- PostgreSQL only if a real central server/SaaS appears

Realtime:
- SignalR later for live updates between ParentHost and React UI

Security:
- pairing token
- signed commands
- JWT/accounts only with cloud backend

Deployment:
- Docker optional for server/cloud phase
```


---

## Platform Abstraction Requirement

The first implementation is Windows-focused, but the codebase should support future macOS/Linux implementations.

Use abstractions for platform-specific behavior:

```text
ISessionStateProvider
IIdleStateProvider
IBlockingService
IStatusUiService
ILocalStorage
IDiscoveryService
```

Windows-specific code must stay in Windows implementations only.
Agent Core should remain platform-independent.
