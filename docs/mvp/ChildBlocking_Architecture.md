# Architecture

## Project: ChildBlocking

> Documentation index: see `README.md`.

---

## Context

The goal is to build an application that limits a child’s computer usage time.

Important decisions at the current stage:

- this document describes the current MVP architecture;
- the ideal/target specification is kept separately in the TZ document;
- access to the computer itself must be restricted, not just internet access;
- offline games must also be blocked;
- the agent on the child’s computer must work without network access;
- configuration must be performed from the parent’s computer;
- the computers are in the same local network;
- a cloud backend and central database are not required at the MVP stage;
- authorization/authentication is not included in MVP;
- strong anti-bypass/tamper-protection is not included in MVP.

---

## Architectural Conclusion

Yes, this is the MVP architecture.

At the current stage, it is better not to build a cloud backend or central database.

Core idea:

```text
Parent computer  →  Child computer
    Admin UI          Local Agent
```

The source of truth is the child’s computer.

The parent’s computer only sends settings and commands.  
The child’s computer stores the rules, tracks time, and blocks access by itself.

---

## MVP Architecture

```text
Child PC:
- Local Agent
- local config file
- local usage file
- local events log
- works without internet
- works without the parent PC

Parent PC:
- React UI
- small local host/API
- connects to the child agent over LAN
- sends settings and commands
```

---

## Components

## 1. Child Agent

A local agent on the child’s computer.

Proposed stack:

```text
.NET Worker Service
Windows Service
Local JSON storage
WinAPI abstraction for MVP blocking
WTS/Sleep support later through platform abstraction
```

The agent must:

- start together with the OS;
- run in the background;
- track active computer usage time;
- store limits locally;
- work without network access;
- show remaining time and limit in the format: remaining / limit;
- block the computer when the limit is exhausted;
- accept settings from the parent application when the network is available;
- keep a local event log.

---

## Child Agent Runtime Split

The Child Agent should not be a single UI application.

It should be split into:

```text
ChildBlocking.Agent.Service
  - Windows Service
  - starts with OS
  - tracks active time
  - stores local config/usage/events
  - applies blocking
  - exposes Agent API

ChildBlocking.Agent.StatusUi
  - user-session process
  - shows remaining / total limit
  - shows warnings before blocking
  - contains no critical enforcement logic
```

The Service is the source of truth.

The Status UI is only a display/notification layer.

Child UI is also platform-dependent and should be discussed later.

For Windows, possible UI forms include:

```text
- small window
- tray bubble/notification
- toast notification
- control panel / small dashboard
- overlay-like status widget
```

For macOS/Linux, the same role should be implemented using native platform UI mechanisms.

Communication between Service and Status UI should go through a local IPC boundary:

```text
- named pipes
- localhost HTTP
- gRPC over localhost
```

For MVP, the simplest acceptable option is:

```text
Service exposes local status endpoint.
StatusUi reads status periodically.
```

The exact IPC mechanism should be discussed later.

If Status UI is closed:

```text
- tracking continues
- blocking continues
- policy remains active
```

---

## 2. Local Storage on the Child PC

At the MVP stage, a full database is not needed.

Files in a system folder are enough:

```text
C:\ProgramData\ChildBlocking\
  config.json
  usage.json
  events.log
```

File purposes:

```text
config.json  — limits, rules, blocking parameters
usage.json   — how much time has been used today
events.log   — event log
```

Later, if files become insufficient, the storage can be migrated to SQLite.

---

## 3. Parent App

Application on the parent’s computer.

Proposed stack:

```text
React + TypeScript + Vite
ASP.NET Core Minimal API as a local host
```

React SPA is needed for the UI.

However, React alone in the browser cannot properly:

- scan the local network;
- communicate with local devices without browser restrictions;
- store local system-level settings;
- perform service/system operations.

Therefore, a small local host is needed:

```text
Parent App:
- serves the React SPA;
- stores the list of child computers;
- sends settings to agents;
- receives status from agents;
- displays the state in the UI.
```

---

## 4. LAN Communication

Communication between the parent PC and the child agent happens only inside the local network.

For the MVP, the simplest option is:

```text
the parent manually enters the IP address or computer name of the child PC
```

For example:

```text
192.168.1.45
or
CHILD-PC
```

Also add auto-discovery:

```text
- UDP broadcast discovery
- mDNS / Bonjour
```

---

## 5. Offline-first Logic

The child agent must be fully autonomous.

Network access is needed only for:

- changing the limit;
- extending time;
- manual blocking;
- manual unblocking;
- viewing status from the parent side.

If there is no network:

```text
- the agent continues running;
- limits remain active;
- time continues to be tracked;
- blocking is applied locally;
- the parent application simply cannot send new commands.
```

---

## 6. Source of Truth

The source of truth is the Child Agent.

```text
The parent PC does not track time.
The parent PC does not decide when to block.
The parent PC does not have to be turned on.
```

The parent only changes the policy:

```text
the parent sets a 2-hour limit
↓
Parent App sends the setting to Child Agent
↓
Child Agent saves config.json
↓
Child Agent continues working by itself
```

---

## 7. Time Tracking

The system must track active computer usage time.

Time is counted when:

```text
- the user is logged in;
- the session is not locked;
- the computer is not sleeping;
- there is mouse/keyboard activity.
```

Time is not counted when:

```text
- the screen is locked;
- the user is logged out;
- the computer is sleeping;
- there is no activity longer than the configured idle timeout.
```

---

## 8. Computer Blocking

Blocking must be applied locally by the agent on the Child PC.

MVP blocking:

```text
1. Warning shown to the child
2. LockWorkStation
3. Repeated blocking after login
```

Target / Post-MVP blocking:

```text
4. WTSDisconnectSession
5. Sleep as a hard fallback
6. Additional stricter modes if needed
```

Main principle:

```text
do not shut the computer down abruptly
do not kill processes
give the child time to save the game/documents
```

The target blocking levels are preserved in the architecture, but they are not part of the current MVP implementation.

---

## 9. Current Architecture Without Backend

```text
Cloud backend: not needed
Central database: not needed
SQLite: not needed yet
React UI: yes, in the Parent App
Child Agent: required
Local JSON storage: enough for MVP
LAN communication: enough
```

---

## Platform Abstraction Approach

The first MVP implementation is Windows-focused, but the design must not hard-code all business logic into Windows-specific APIs.

The Child Agent should be split into:

```text
Agent Core
  - policy logic
  - time calculation
  - remaining time calculation
  - warning logic
  - state machine
  - persistence orchestration

Platform Layer
  - session detection
  - idle detection
  - locking/blocking implementation
  - OS service hosting
  - status UI integration
```

Recommended interfaces:

```text
ISessionStateProvider
IIdleStateProvider
IBlockingService
IStatusUiService
ILocalStorage
IAgentApiHost
IDiscoveryService
```

Windows MVP implementations:

```text
WindowsSessionStateProvider
WindowsIdleStateProvider
WindowsBlockingService
WindowsServiceHost
WindowsStatusUi
```

Future macOS/Linux support should be added by creating new platform implementations, not by rewriting the Agent Core.

The same principle applies to ParentHost and storage:

```text
Storage should be hidden behind interfaces.
LAN discovery should be hidden behind an abstraction.
React UI should depend on ParentHost API contracts, not on platform details.
```

---

## 10. Possible Evolution Path

### Stage 1 — MVP

```text
Child Agent + local JSON
Parent App + React UI
LAN auto-discovery
manual IP/computer name entry as fallback
local network
```

### Stage 2 — Convenience

```text
improved discovery UX
pairing code
improved UI
event log
settings export
```

### Stage 3 — Reliability

```text
SQLite instead of JSON
config file signing
protection against system time changes
protection against service termination
basic tamper-protection
authorization/pairing hardening
```

### Stage 4 — Server

If remote management outside the home becomes necessary:

```text
Cloud backend
central database
device synchronization
parent accounts
history and analytics
```

---

## Final Decision for the Current Stage

```text
Child PC:
.NET Worker Service as Windows Service
Local JSON config/usage/log
Autonomous time tracking
Local blocking

Parent PC:
ASP.NET Core Minimal API local host
React + TypeScript + Vite UI
LAN communication with Child Agent

Backend/cloud:
not needed for MVP

Database:
not needed for MVP
SQLite can be added later
```

Key principle:

```text
First, build an autonomous local agent.
Then add convenient local-network management.
Postpone cloud and central database until there is a real need.
ALL COMPONENTS should be designed with future support for Mac and Linux in mind;
the decomposition should also allow rewriting parts of the system using another stack.
```
