# Child Computer Time Limiting Program

> Documentation index: see `README.md`.

---

## Target Platform Principle

The target product is platform-agnostic.

Windows 10+ is the first implementation platform, not the architectural target.

The MVP is Windows-first by design, but the architecture should allow future macOS/Linux implementations through platform-specific adapters.

---

## Document Status

This document describes the **ideal / target technical specification** for the full ChildBlocking product.

It is **not the MVP scope document**.

The current MVP is described separately in:

```text
ChildBlocking_Architecture.md
ChildBlocking_Roadmap_MVP.md
Child_Blocking_Logic.md
Parent_MiniBackend_Rationale.md
```

Important MVP exclusions:

```text
- no cloud backend in MVP
- no central database in MVP
- no user authorization/authentication in MVP
- no strong anti-bypass/tamper-protection in MVP
- no WTSDisconnectSession in MVP
- no Sleep fallback in MVP
```

- Current MVP is Windows-first
- Current MVP is local-first
- Current MVP excludes cloud/auth/strong tamper protection
- Detailed MVP scope is defined in Architecture and Roadmap

This document may contain future/target features such as cloud backend, JWT authorization, PostgreSQL, remote management, stronger tamper protection, and advanced blocking levels.

## Technical Specification and Architectural Solution

Target platform: **Windows 10+**

---

## 1. Recommended Technology and Stack

### Best Stack for Windows 10+

### Client Part on the Child’s Computer

- **C# / .NET 8 or .NET 9**
- **Windows Service** — background agent running with administrator privileges and starting with Windows.
- **WinUI 3 / Windows App SDK** — separate interface for the child and parent on the local PC.
- **SQLite** — local state storage: limits, used time, cached server permissions.
- **SignalR or WebSocket/gRPC** — persistent connection to the server.
- **REST API** — for regular commands: get limit, extend time, block, unblock.

### Server Part

- **ASP.NET Core Web API**
- **SignalR Hub** for realtime commands.
- **PostgreSQL** or **SQLite** for MVP.
- **JWT tokens** for client and parent authorization.
- **Docker** for deployment.
- **Admin Web UI:** Blazor, React, or simple ASP.NET Core Razor Pages.

### Why Not Electron

Electron is faster for UI development, but this product needs reliable Windows session control, service permissions, autostart, and WinAPI integration. Therefore, it is better to build a native Windows client on .NET. Electron can be used only for the parent web panel, but not as the main child agent.

---

## 2. General Architecture

```text
[ Parent Web/Mobile UI ]
          |
          | HTTPS / WebSocket
          v
[ Backend API + SignalR + DB ]
          ^
          |
          | HTTPS / WebSocket
          |
[ Child PC Agent ]
   ├── Windows Service
   ├── Local UI for child
   ├── Local DB/cache
   └── Blocking module
```

There should be two local parts on the child’s computer:

1. **Windows Service / Agent**
   - tracks time;
   - receives commands from the server;
   - applies blocking;
   - protects itself from being stopped;
   - works before the user logs into the system.

2. **User UI**
   - shows the remaining time to the child;
   - warns 15, 5, and 1 minute before the limit ends;
   - allows the child to request more time;
   - does not contain critical logic, so the child cannot bypass the limit by closing the window.

---

## 3. Time Tracking

### Main Logic

The system must support:

- maximum computer usage time per day;
- separate rules by day of week;
- manual time extension by the parent;
- temporary blocking;
- exceptions, for example study time or allowed applications.

Example limit model:

```json
{
  "childId": "child-001",
  "deviceId": "pc-001",
  "dailyLimitMinutes": 120,
  "schedule": {
    "mon": 120,
    "tue": 120,
    "wed": 90,
    "thu": 120,
    "fri": 150,
    "sat": 180,
    "sun": 180
  },
  "gracePeriodSeconds": 60,
  "offlinePolicy": "use_last_known_policy"
}
```

### What Counts as Usage

I recommend counting only active time, not just computer uptime.

Active time is counted if:

- the child is logged into Windows;
- the session is not locked;
- the computer is not sleeping;
- there has been keyboard/mouse activity within the last N minutes.

Not counted:

- screen is locked;
- computer is sleeping;
- user is logged out;
- there has been no activity for example for 5–10 minutes.

---

## 4. Server Communication

### The Server Must Be Able To

- store the list of children;
- store the list of devices;
- set daily limits;
- receive heartbeat from the client;
- grant permission to work;
- send block/unblock commands;
- extend time;
- show the current status to the parent.

### The Client Must Regularly Send Heartbeat

For example, every 15–30 seconds:

```json
{
  "deviceId": "pc-001",
  "childId": "child-001",
  "status": "active",
  "remainingSeconds": 1840,
  "usedTodaySeconds": 5360,
  "isLocked": false,
  "timestampUtc": "2026-05-23T12:00:00Z"
}
```

The server responds:

```json
{
  "allowed": true,
  "remainingSeconds": 1840,
  "command": null,
  "policyVersion": 42
}
```

Or:

```json
{
  "allowed": false,
  "command": "lock",
  "reason": "daily_limit_exceeded"
}
```

### Offline Mode

The policy for network loss must be defined in advance.

Recommended behavior:

- if the server is unavailable, use the last signed policy;
- do not allow unlimited offline time;
- store the limit and used time locally;
- synchronize events when network access is restored.

Example:

```text
If the network is lost:
- the client continues tracking time using the last known limit;
- time extension without the server is impossible;
- if the limit ends, the computer is blocked;
- when the network is restored, the client sends the event log.
```

---

## 5. Interfaces

## Child Interface

Minimal UI:

- remaining time today;
- connection status to the server;
- warnings before time ends;
- button “Request 15/30/60 more minutes”;
- message explaining the reason for blocking.

Example:

```text
Remaining: 34 minutes
Today’s limit: 2 hours
Status: connected
[Request extension]
```

Before blocking:

```text
1 minute remaining.
Save your game or documents.
The computer will be blocked.
```

## Parent Interface

For the target product baseline, it is better to build a web panel rather than a separate Windows application.

Functions:

- list of children;
- list of devices;
- online/offline status;
- how much time remains;
- how much time was used today;
- buttons:
  - “Extend by 15 minutes”;
  - “Extend by 30 minutes”;
  - “Block now”;
  - “Unblock”;
  - “Change daily limit”.

Example panel:

```text
Child: Ivan
Computer: DESKTOP-IVAN
Status: online
Used today: 1h 25m / 2h 00m
Remaining: 35m

[+15 minutes] [+30 minutes] [Block] [Unblock]
```

---

## 6. Computer Blocking Method

It is important to choose a reliable and not overly destructive method.

### Option A — Lock the Windows Session

Use Windows API `LockWorkStation`.

**Pros:**

- standard Windows method;
- does not break the system;
- user applications remain open;
- the child does not lose data.

**Cons:**

- if the child knows the password for their account, they can log in again;
- therefore, access to the account must either be controlled or the system must immediately block again after login.

**Conclusion:** a good first level, but insufficient as the only protection.

---

### Option B — Disconnect/End the User Session

Use `WTSDisconnectSession`.

**Pros:**

- stronger than regular locking;
- can disconnect the active user session;
- applications may remain in the session state.

**Cons:**

- requires careful handling of different sessions;
- may be harder to test;
- possible edge cases with local and RDP sessions.

**Conclusion:** one of the best options for real enforcement.

---

### Option C — Put the Computer to Sleep

**Pros:**

- simple to implement;
- visually clear: time is over — the computer sleeps;
- reduces the chance of continued use.

**Cons:**

- the child can wake the computer again;
- control is needed after wake-up;
- may interfere with downloads, updates, and background tasks.

**Conclusion:** good as an additional action after a warning, but not as the only mechanism.

---

### Option D — Block Application Launch

All applications can be blocked except for the allowed lock screen.

**Pros:**

- flexible mode;
- study applications can be allowed;
- the parent can restrict games, browsers, messengers.

**Cons:**

- complex implementation;
- requires process control;
- easy to accidentally block system processes;
- requires elevated privileges.

**Conclusion:** better for version two.

---

### Option E — Windows Assigned Access / kiosk-like mode

Windows has Assigned Access for restricting a device to a kiosk/restricted experience.

**Pros:**

- standard Windows mechanism;
- can create a strongly restricted environment;
- suitable for “only this application is allowed”.

**Cons:**

- not always convenient for a home computer;
- more suitable for kiosks and special-purpose devices;
- harder UX if the child needs a normal desktop.

**Conclusion:** useful for a special mode, but not as the main MVP.

---

## Recommended Blocking Method

For the target product, it is better to use a combination:

```text
1. Warn at 15, 5, and 1 minute.
2. When time ends — LockWorkStation.
3. If the child logs in again — the agent immediately checks the limit.
4. If the limit is exhausted — WTSDisconnectSession or repeated locking.
5. After N login attempts — put the computer to sleep.
```

Summary:

```text
Soft lock: show warning
Hard lock level 1: LockWorkStation
Hard lock level 2: WTSDisconnectSession
Hard lock level 3: Sleep
```

This approach is safer than immediately shutting down the computer or disabling devices.

Current MVP uses only:

```text
- warnings
- LockWorkStation
- repeated LockWorkStation after login
```

WTSDisconnectSession and Sleep fallback are target/post-MVP features.

---

## 7. Authorization and Security Model

Authorization is a **target/full-product requirement**, not an MVP requirement.

For MVP:

```text
- no user accounts
- no JWT
- no cloud authentication
- no formal authorization model
- LAN control is assumed to be trusted during early development
```

For the target product:

```text
- parent account authorization
- child/device identity
- device token
- signed commands
- JWT or equivalent access tokens
- secure pairing between parent and child devices
- token rotation/reset
- audit log for administrative actions
```

The target system must ensure that only an authorized parent can:

```text
- change limits
- extend time
- manually lock/unlock
- view usage history
- modify device settings
```

---

## 8. Protection Against Bypass

This section describes the **target/full-product anti-bypass model**.

Strong bypass/tamper protection is **not included in MVP**.

For MVP, the expected assumption is:

```text
- the child Windows account is not an administrator
- the agent is installed by the parent/admin
- basic service autostart is enough
- advanced tamper protection is deferred
```

The target system must include:

- client installation only with administrator privileges;
- Windows Service starts automatically;
- child UI does not contain critical logic;
- local database is signed or encrypted;
- all server commands are signed;
- the child must not be a Windows administrator;
- uninstalling/stopping the service without admin rights is prohibited;
- event log is sent to the server;
- suspicious events are recorded when system time changes.

Most importantly: the child’s Windows account must not have administrator rights. Otherwise, the child can stop the service, uninstall the program, change system time, or block network communication.

---

## 9. Target Product Baseline / Legacy Cloud MVP Concept

This section is not the current local MVP scope.

It describes an older/cloud-oriented baseline concept for the target product and should not be used as the implementation scope for the current MVP.

The current MVP scope is defined in:

```text
ChildBlocking_Architecture.md
ChildBlocking_Roadmap_MVP.md
Child_Blocking_Logic.md
Parent_MiniBackend_Rationale.md
```

### Target / Legacy Baseline Features

1. Register the child’s device.
2. Authorize the client on the server.
3. Set a daily limit.
4. Track active time.
5. Show remaining time to the child.
6. Parent web panel.
7. Parent time extension.
8. Blocking when the limit ends.
9. Offline mode using the last known policy.
10. Event log.

### Target / Legacy Baseline Stack

```text
Client:
- .NET 8/9
- Windows Service
- WinUI 3
- SQLite
- WinAPI: LockWorkStation, WTS APIs

Server:
- ASP.NET Core Web API
- SignalR
- PostgreSQL
- JWT auth
- Docker

Parent UI:
- Blazor Server / Blazor WebAssembly
  or
- React + ASP.NET Core API
```

For development speed:

```text
Backend + Parent UI: ASP.NET Core + Blazor
Child Agent: .NET Worker Service
Child UI: WinUI 3
DB: PostgreSQL
Realtime: SignalR
```

---

## 10. Example User Scenarios

### Scenario 1 — Normal Day

```text
1. The child logs into Windows.
2. The agent starts and checks the policy.
3. The server replies: 120 minutes available today.
4. UI shows: “2 hours remaining”.
5. The agent tracks active time.
6. It shows a warning 5 minutes before the end.
7. Time is over.
8. The computer is locked.
9. The parent sees: “Limit exhausted”.
```

### Scenario 2 — Parent Extended Time

```text
1. The limit is exhausted.
2. The child clicks “Request more time”.
3. The parent receives the request.
4. The parent clicks “+30 minutes”.
5. The server sends a command to the client.
6. The client exits restricted mode.
7. The child receives 30 more minutes.
```

### Scenario 3 — No Internet

```text
1. The client cannot connect to the server.
2. It uses the last saved policy.
3. Time extension is unavailable.
4. When the limit ends, the computer is blocked.
5. After network access is restored, events are synchronized.
```

---

## 11. Proposed Component Structure

```text
ChildAgent.Service
  - TimeTracker
  - PolicyManager
  - ServerSyncClient
  - BlockingManager
  - SessionMonitor
  - LocalStorage
  - TamperProtection
  - EventLogger

ChildAgent.UI
  - RemainingTimeWindow
  - WarningDialog
  - RequestExtraTimeDialog
  - ConnectionStatus

ParentPortal
  - Dashboard
  - ChildProfile
  - DeviceProfile
  - TimeRulesEditor
  - EventLog
  - ManualCommands

Backend
  - AuthController
  - DeviceController
  - PolicyController
  - CommandController
  - HeartbeatController
  - SignalR DeviceHub
```

---

## 12. Data Model

### Child

```text
Id
Name
ParentId
CreatedAt
```

### Device

```text
Id
ChildId
DeviceName
MachineGuid
PublicKey
LastSeenAt
Status
```

### Policy

```text
Id
ChildId
DailyLimitMinutes
ScheduleJson
OfflineMode
Version
UpdatedAt
```

### UsageLog

```text
Id
ChildId
DeviceId
Date
UsedSeconds
ActiveSeconds
LockedSeconds
```

### Command

```text
Id
DeviceId
Type: ExtendTime / Lock / Unlock / SyncPolicy
PayloadJson
Status: Pending / Sent / Applied / Failed
CreatedAt
AppliedAt
```

### EventLog

```text
Id
DeviceId
Type
Message
CreatedAt
```

---

## 13. Important Technical Requirements

### Reliability

- agent must start automatically after reboot;
- UI failure must not stop time tracking;
- server failure must not grant unlimited access;
- local data must be preserved after an emergency shutdown.

### Security

- all connections only over HTTPS;
- client is authorized by a device token;
- server commands are signed;
- parent uses a separate account;
- the child must not have admin rights;
- local settings cannot be edited by a regular user.

### UX

- warnings before blocking are mandatory;
- the computer must not be abruptly shut down without warning;
- it is better not to terminate games/documents;
- the child must be given time to save work.

---

## 14. What Should Not Be Done

Not recommended:

- immediately shut down the computer;
- kill application processes;
- disable keyboard or mouse;
- disable the network adapter;
- automatically change the user password;
- inject into system processes;
- build a kernel driver for MVP.

Disabling devices through Device Manager/API is possible, but risky: it can lead to unstable behavior, permission issues, false positives, and poor UX. For the first version, it is better to use standard Windows session-blocking mechanisms.

---

## Platform Abstraction Requirement

Although the first implementation is Windows-focused, all major components should be decomposed so that macOS/Linux support can be added later.

The agent must avoid placing business logic directly inside Windows-specific code.

Recommended abstraction boundaries:

```text
ITimeTracker
ISessionStateProvider
IIdleStateProvider
IBlockingService
IStatusUiService
ILocalStorage
IAgentApiHost
IDiscoveryService
```

Windows implementation:

```text
WindowsSessionStateProvider
WindowsIdleStateProvider
WindowsBlockingService
WindowsServiceHost
WindowsTrayStatusUi
```

Future macOS/Linux implementations can replace only platform-specific services while keeping the core business logic unchanged.


---

## Final Target Solution

Best target solution:

```text
Native Windows client on .NET:
- Windows Service for control and blocking
- WinUI 3 for the child interface
- SQLite for local state
- WinAPI for session blocking

Server:
- ASP.NET Core
- SignalR
- PostgreSQL
- Web UI for the parent

Blocking:
- warnings first
- then LockWorkStation
- then WTSDisconnectSession after re-login without available time
- optionally Sleep as an additional hard mode
```

This provides a good balance between reliability, security, child convenience, and parental control.
