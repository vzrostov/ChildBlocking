# ChildBlocking Documentation

## Purpose

This folder contains the current documentation set for the ChildBlocking project.

The documents are intentionally split by responsibility to avoid mixing MVP scope, target vision, implementation roadmap, and technical behavior details.

---

## Reading Order

Recommended order:

```text
1. README.md
2. ChildBlocking_Architecture_MVP.md
3. ChildBlocking_Roadmap_MVP.md
4. Child_Blocking_Logic_MVP.md
5. ChildBlocking_Stack_Summary_MVP.md
6. Parent_MiniBackend_Rationale_MVP.md
7. ChildBlocking_TZ.md
```

---

## Source of Truth

```text
ChildBlocking_Architecture_MVP.md
  System boundaries, MVP/Target split, platform abstraction, runtime decomposition,
  ChildAgent Service/StatusUi split, Child UI platform dependency.

Child_Blocking_Logic_MVP.md
  Agent behavior, time tracking, blocking flow, warning logic, state machine.

ChildBlocking_Roadmap_MVP.md
  Implementation phases, MVP delivery order, MVP completion criteria.

ChildBlocking_Stack_Summary_MVP.md
  Technology choices for MVP and post-MVP technology options.

ChildBlocking_TZ.md
  Ideal/target product vision. Not the current MVP scope document.

Parent_MiniBackend_Rationale_MVP.md
  Why ParentHost exists and why React-only is not enough.
```

---

## Current MVP Scope

```text
Parent PC:
- React UI
- ParentHost / local mini-backend

Child PC:
- ChildAgent Service
- ChildAgent Status UI
- local JSON config/usage/events

Network:
- LAN communication
- auto-discovery
- manual IP/name fallback

Storage:
- JSON files

Blocking:
- warning
- LockWorkStation
- repeated LockWorkStation after login
```

---

## Explicitly Out of MVP Scope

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

These are target/post-MVP topics and must not be confused with the current MVP scope.

---

## Documentation Rule

Avoid duplicating large common sections across documents.

Use this README as the common index.

Individual documents should contain only a short reference:

```text
Documentation index: see README.md.
```
