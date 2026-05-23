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
```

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
The parent does not need to enter the IP address manually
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
GET  /api/children
POST /api/children
GET  /api/children/{id}/status
PUT  /api/children/{id}/config
GET  /api/children/{id}/config
POST /api/children/{id}/extend
POST /api/children/{id}/lock
POST /api/children/{id}/unlock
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

## Phase 7 — Pairing / Basic Protection

Goal: prevent anyone in the LAN from changing limits.

For MVP:

```text
- pairing token on Child Agent
- ParentHost stores the token
- all commands are authorized using the token
```

Result:

```text
Only the paired ParentHost can change settings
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
1. Child Agent local config/usage
2. Time tracking
3. LockWorkStation blocking
4. Child Agent Status UI: remaining / total limit
5. Child Agent API
6. Child Agent auto-discovery
7. ParentHost
8. React UI
9. Pairing token
10. Windows Service install
11. Testing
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
