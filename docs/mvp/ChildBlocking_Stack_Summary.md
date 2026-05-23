# Stack Selection Summary for ChildBlocking

## Context

The application is intended for home use. The expected load is minimal: only a few database writes per day.

A Windows client part is not currently planned. The interface is SPA-only.

---

## Currently Selected Stack

```text
Backend: ASP.NET Core Minimal API
DB: SQLite
Realtime: SignalR
UI: React + TypeScript + Vite
Deploy: regular launch or Docker
```

---

## Why SQLite

PostgreSQL is not needed at the start.

SQLite is a better fit because:

- the load is very small;
- no separate database server is needed;
- the database is a single file;
- installation and backup are simpler;
- it works on Windows / Linux / macOS;
- it can later be replaced with PostgreSQL.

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

## Why SignalR Is Kept

SignalR is not mandatory, but it is kept for live updates.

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
- SQLite through EF Core;
- native SignalR;
- can run on Windows / Linux / macOS;
- fits Docker well.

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

## Final Decision for Now

```text
Backend:
- ASP.NET Core Minimal API
- EF Core
- SQLite
- SignalR

Frontend:
- React
- TypeScript
- Vite

Deploy:
- local launch
- Docker optional

Scaling path:
- SQLite at the start
- PostgreSQL later, if real load appears
```
