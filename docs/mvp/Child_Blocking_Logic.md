# Blocking Logic

## Project: ChildBlocking

## Purpose

This document describes the blocking logic for the Child Agent.

The goal is to define when the computer should be locked, when time should be counted, how the agent behaves after login, and what the child sees during the blocking flow.

---

## Core Principle

The Child Agent is the source of truth.

```text
Child Agent:
- stores the local policy
- tracks active usage time
- calculates remaining time
- decides when to block
- applies blocking locally
- works without network access
```

ParentHost can change the policy, extend time, or send manual commands, but the actual enforcement is always performed locally by the Child Agent.

For MVP:

```text
- no user authorization/authentication
- no strong anti-bypass/tamper-protection
- trusted home LAN assumption
- non-admin child Windows account assumption
```

Authorization and anti-bypass protection are target-product requirements and are described in the TZ/post-MVP scope.

---

## Platform Abstraction

Blocking logic must stay independent from Windows-specific APIs.

Agent Core should depend on interfaces:

```text
ISessionStateProvider
IIdleStateProvider
IBlockingService
IStatusUiService
ILocalStorage
```

For Windows MVP:

```text
ISessionStateProvider → WindowsSessionStateProvider
IIdleStateProvider    → WindowsIdleStateProvider
IBlockingService      → WindowsBlockingService
IStatusUiService      → WindowsStatusUi
ILocalStorage         → JsonFileStorage
```

The business rules must not directly call WinAPI.

Only the Windows platform layer should call:

```text
LockWorkStation
WTS APIs later
Windows service APIs
Windows idle/session APIs
```

This makes it possible to add macOS/Linux support later by replacing the platform layer.
---

## Agent Service and Status UI Split

The Child Agent must be split into two runtime parts:

```text
ChildBlocking.Agent.Service
  - runs as Windows Service
  - tracks time
  - applies blocking
  - stores local state
  - exposes local/LAN API

ChildBlocking.Agent.StatusUi
  - runs in the user session
  - shows remaining / total limit
  - shows warnings
  - contains no critical enforcement logic
```

The Windows Service must not depend on the UI process.

If the Status UI is closed or crashes:

```text
- time tracking continues
- blocking continues
- local state continues to be saved
```

Communication between Service and Status UI should go through a local IPC boundary:

```text
- named pipes
- localhost HTTP
- gRPC over localhost
```

For MVP, the simplest acceptable option is:

```text
Service exposes local status endpoint
StatusUi reads status periodically
```

---

## Time Counters

The agent tracks three main values:

```text
dailyLimitSeconds
usedTodaySeconds
remainingSeconds
```

Formula:

```text
remainingSeconds = dailyLimitSeconds + extraTimeSeconds - usedTodaySeconds
```

Example:

```text
dailyLimitSeconds = 7200   // 2 hours
extraTimeSeconds  = 1800   // +30 minutes
usedTodaySeconds  = 5400   // 1 hour 30 minutes

remainingSeconds = 3600   // 1 hour remaining
```

---

## When Time Is Counted

Time is counted only when the computer is actively being used.

Count time when:

```text
- user is logged in
- session is unlocked
- computer is not sleeping
- user is not idle
- remainingSeconds > 0
```

Do not count time when:

```text
- no user is logged in
- session is locked
- computer is sleeping
- user is idle longer than idleTimeoutSeconds
- the current day has changed and usage was not reset yet
```

---

## Main Agent Loop

The agent should run a periodic loop.

Recommended interval:

```text
1 second for tracking
5-10 seconds for persistence/status updates
```

Pseudo-logic:

```text
Every second:

1. Load current session state
2. Load current idle state
3. Check if the date changed
4. Reset daily usage if needed
5. Determine if time should be counted
6. If time should be counted:
     usedTodaySeconds += 1
7. Recalculate remainingSeconds
8. Show/update child status UI
9. Check warning thresholds
10. Check whether blocking is required
11. Persist usage periodically
```

---

## Blocking Condition

Blocking is required when:

```text
remainingSeconds <= 0
AND user is logged in
AND session is unlocked
```

Then the agent should move to the blocking flow.

---

## Warning Logic

Before blocking, the child must be warned.

Recommended thresholds:

```text
15 minutes remaining
5 minutes remaining
1 minute remaining
```

Each warning should be shown only once per day/session/limit cycle.

Example warning:

```text
5 minutes remaining.
Please save your game or documents.
The computer will be locked soon.
```

Purpose:

```text
- avoid sudden locking
- allow the child to save work
- make the behavior predictable
```

---

## Child Status UI

The child must always be able to see:

```text
remaining time / total limit
```

Example:

```text
01:25 / 02:00
```

When extra time is added:

```text
01:55 / 02:30
```

When time is over:

```text
00:00 / 02:00
```

The UI should not contain critical enforcement logic. Closing the UI must not stop tracking or blocking.

---

## MVP Blocking Flow

For MVP, use:

```text
Warning
↓
LockWorkStation
↓
Repeated check after login
↓
Repeated LockWorkStation if time is still exhausted
```

Do not use in MVP:

```text
WTSDisconnectSession
Sleep fallback
Forced logout
Shutdown
Process killing
Device disabling
Strong anti-bypass/tamper-protection
Authorization/authentication
```

---

## LockWorkStation Flow

When remaining time reaches zero:

```text
1. Agent shows final message
2. Agent waits a short grace period
3. Agent calls LockWorkStation
4. Windows shows the standard lock screen
```

Example final message:

```text
Your time for today is over.
Remaining: 00:00 / 02:00
Ask your parent to extend time.
The computer will be locked.
```

Recommended grace period:

```text
5-10 seconds
```

---

## Repeated Blocking After Login

If the child logs in again after the limit is exhausted, the agent must immediately re-check the policy.

Condition:

```text
remainingSeconds <= 0
AND session is unlocked
```

Behavior:

```text
1. Show short message
2. Wait 1-3 seconds
3. Call LockWorkStation again
```

Example message:

```text
Your time for today is over.
Remaining: 00:00 / 02:00
The computer will be locked again.
```

This prevents continued usage even if the child knows the Windows password.

---

## Manual Lock

ParentHost can send a manual lock command.

Condition:

```text
ParentHost → Child Agent: POST /lock
```

Behavior:

```text
1. Agent records the event
2. Agent shows optional message
3. Agent calls LockWorkStation
```

Manual lock does not necessarily change the daily limit.

---

## Manual Unlock

ParentHost can send an unlock command.

Condition:

```text
ParentHost → Child Agent: POST /unlock
```

Possible behavior for MVP:

```text
- clear manual lock flag
- do not reset usedTodaySeconds
- allow usage only if remainingSeconds > 0
```

Important:

```text
Unlock should not give extra time by itself.
```

If time is exhausted, the correct action is:

```text
POST /extend
```

---

## Extend Time

ParentHost can add extra time for the current day.

Condition:

```text
ParentHost → Child Agent: POST /extend
```

Example payload:

```json
{
  "extraSeconds": 1800,
  "reason": "Parent approved extra 30 minutes"
}
```

Behavior:

```text
1. Agent increases extraTimeSeconds
2. Agent recalculates remainingSeconds
3. Agent saves usage/config state
4. Agent records event
5. If the user logs in again, the agent allows usage while remainingSeconds > 0
```

---

## Daily Reset

At the start of a new local day:

```text
usedTodaySeconds = 0
extraTimeSeconds = 0
warningsShown = empty
```

The agent should preserve previous events in events.log.

The reset must happen even if the computer was sleeping or turned off at midnight.

On startup:

```text
1. Load usage.json
2. Compare stored usage date with current local date
3. If dates differ, reset daily counters
```

---

## Offline Behavior

The Child Agent must work without network access.

If ParentHost is unavailable:

```text
- current limits remain active
- time tracking continues
- blocking continues
- local status UI continues working
- events are written locally
```

The network is needed only to change settings, extend time, or send manual commands.

---

## Persistence Rules

The agent should save state regularly.

Recommended persistence:

```text
usage.json:
- every 5-10 seconds while active
- immediately before blocking
- immediately after extend/unlock/config change
- on service shutdown if possible

events.log:
- append important events immediately
```

Important events:

```text
- agent started
- agent stopped
- daily usage reset
- warning shown
- limit exhausted
- workstation locked
- parent extended time
- manual lock
- manual unlock
- config changed
```

---

## State Machine

Suggested states:

```text
Idle
Active
Warning
LimitExceeded
Locked
ManualLocked
```

Basic transitions:

```text
Idle → Active
  when user is active and session is unlocked

Active → Warning
  when remaining time crosses warning threshold

Active/Warning → LimitExceeded
  when remainingSeconds <= 0

LimitExceeded → Locked
  after LockWorkStation

Locked → LimitExceeded
  when user logs in again and remainingSeconds <= 0

LimitExceeded/Locked → Active
  when parent extends time and remainingSeconds > 0

Any → ManualLocked
  when parent sends manual lock

ManualLocked → Active
  when parent sends unlock and remainingSeconds > 0
```

---

## MVP Completion Criteria for Blocking Logic

Blocking logic is ready when:

```text
- active time is counted correctly
- idle/locked/sleep time is not counted
- warnings are shown before blocking
- child sees remaining / total limit
- computer locks when remainingSeconds <= 0
- computer locks again after login if time is still exhausted
- parent can extend time
- parent can manually lock
- state survives reboot
- agent works without network access
```
