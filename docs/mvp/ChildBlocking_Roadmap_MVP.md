# Roadmap MVP

## Project: ChildBlocking

## MVP Architecture

```text
Parent PC
  React UI
     ↓
  Parent Host
     ↓ LAN
Child PC
  Child Agent
```

## Current MVP Decisions

```text
Parent PC: React UI + Parent Host
Child PC: Child Agent
Network: LAN
Storage: JSON files
Cloud backend: no
Central database: no
Authorization/authentication: no
Strong anti-bypass/tamper-protection: no
```

The MVP assumes a trusted home LAN and a non-admin child Windows account.

Authorization and strong anti-bypass protection are target-product features and must be described in the TZ, not implemented in MVP.


---

## Phase 0 — Project Skeleton

Goal: create the solution structure.

```text
/src
  /ChildBlocking.Agent
  /ChildBlocking.ParentHost
  /ChildBlocking.ParentUi
  /ChildBlocking.Shared
/docs
```

Result:

```text
- Agent can run as a console application
- ParentHost can run locally
- React UI opens
- Shared contains DTOs/contracts
```
---

## Phase 0.5 — Platform Abstraction Skeleton

Goal: keep the core logic independent from Windows-specific APIs.

Create interfaces:

```text
ISessionStateProvider
IIdleStateProvider
IBlockingService
IStatusUiService
ILocalStorage
IAgentApiHost
IDiscoveryService
```

Create Windows implementations for MVP:

```text
WindowsSessionStateProvider
WindowsIdleStateProvider
WindowsBlockingService
WindowsStatusUi
WindowsServiceHost
```

Result:

```text
Agent Core contains business logic.
Windows-specific details stay in the platform layer.
Future macOS/Linux support can be added without rewriting Agent Core.
```

---

## Phase 1 — Child Agent: Local State

Goal: the agent can store configuration and usage data.

Files:

```text
config.json
usage.json
events.log
```

Tasks:

```text
- read/write config.json
- read/write usage.json
- reset usage when the day changes
- write a simple events.log
```

Result:

```text
Agent can work without network access and remember limits
```

---

## Phase 2 — Time Tracking

Goal: count active computer usage time.

Tasks:

```text
- detect whether a user is logged in
- detect locked/unlocked session
- detect mouse/keyboard idle time
- count only active time
- do not count sleep/lock/logout/idle time
```

Result:

```text
usage.json contains:
usedTodaySeconds
remainingSeconds
limitSeconds
```

---

## Phase 3 — Blocking

Goal: block the PC when the limit is exhausted.

Blocking levels:

```text
1. warning
2. LockWorkStation
3. repeated blocking after login
4. WTSDisconnectSession later
5. Sleep fallback later
```

For MVP, start with:

```text
LockWorkStation + repeated check after login
```

Result:

```text
If the limit is exhausted, the child cannot continue using the PC
```

---

## Phase 3.5 — Child Agent Status UI

Goal: the child can see the current state.

Tasks:

```text
- small window / tray UI / overlay
- display remaining time / total limit
- example: 01:25 / 02:00
- warning before blocking
```

Result:

```text
The child understands how much time is left
```

---

## Phase 4 — Child Agent API

Goal: the agent can receive commands over LAN.

Minimum endpoints:

```text
GET  /status
GET  /config
PUT  /config
POST /extend
POST /lock
POST /unlock
GET  /events
```

Result:

```text
ParentHost can manage Child Agent
```

---

## Phase 4.5 — Child Agent Auto-discovery

Goal: ParentHost can automatically find Child PCs in the LAN.

Tasks:

```text
- Child Agent listens for discovery requests
- ParentHost sends UDP broadcast
- Child Agent replies with deviceName, IP, port, agentVersion
- ParentHost shows discovered devices in React UI
```

Result:

```text
The parent does not need to enter the IP address manually.
Manual IP/name entry remains available as a fallback.
```

---

## Phase 5 — Parent Host

Goal: local mini-backend on the parent PC.

Tasks:

```text
- store the list of Child PCs
- proxy requests to Child Agent
- store parent-config.json
- serve React UI
```

Minimum endpoints:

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

GET    /api/discovery
POST   /api/children/{id}/pair
```

Result:

```text
React communicates only with ParentHost
```

---

## Phase 6 — React UI

Goal: minimal parent dashboard.

Screens:

```text
1. list of child PCs
2. auto-discovered devices
3. adding a PC manually by IP/name
4. PC status
5. daily limit configuration
6. buttons: extend / lock / unlock
7. events viewer
```

Result:

```text
The parent can manage the limit through UI
```

---

## Phase 7 — Reserved for Post-MVP Pairing / Basic Protection

This phase is intentionally **not included in MVP**.

For MVP:

```text
- no authorization/authentication
- no pairing token enforcement
- trusted home LAN assumption
- non-admin child Windows account assumption
```

Post-MVP goal:

```text
Prevent anyone in the LAN from changing limits.
```

Post-MVP tasks:

```text
- pairing token on Child Agent
- ParentHost stores the token
- all commands are authorized using the token
- token reset/rotation
- log failed authorization attempts
```

Post-MVP result:

```text
Only the paired ParentHost can change settings.
```

---

## Phase 8 — Installation

Goal: make the system run properly after installation.

Child PC:

```text
- install Agent as Windows Service
- autostart
- ProgramData storage
```

Parent PC:

```text
- run ParentHost
- open React UI
```

Result:

```text
The system works after reboot
```

---

## Phase 9 — MVP Testing

Test scenarios:

```text
- 5-minute limit → blocking
- idle time is not counted
- lock screen time is not counted
- usage survives reboot
- agent keeps working without network
- parent changes limit over LAN
- extend adds time
- manual block works
- agent shows remaining / total limit
- ParentHost automatically finds Child Agent in LAN
```

---

# Recommended Development Order

```text
1. Platform abstraction skeleton
2. Child Agent local config/usage
3. Time tracking
4. LockWorkStation blocking
5. Child Agent Status UI: remaining / total limit
6. Child Agent API
7. Child Agent auto-discovery
8. ParentHost
9. React UI
10. Post-MVP pairing boundary placeholder only
11. Windows Service install
12. Testing
```

---

# MVP Completion Criteria

MVP is ready when:

```text
- Agent works without network access
- Agent counts active time
- Agent blocks the PC after the limit is exhausted
- Agent shows the child: remaining time / total limit
- ParentHost automatically finds Child Agent in LAN
- Parent can change the limit from another PC in the LAN
- React UI shows status and remaining time
- Settings survive reboot
```


---

# Explicitly Out of MVP Scope

```text
- cloud backend
- central database
- user authorization/authentication
- JWT
- strong anti-bypass/tamper-protection
- WTSDisconnectSession enforcement
- Sleep fallback
- forced logout
- process killing
- device disabling
```

These items belong to the ideal/target TZ or post-MVP roadmap.
