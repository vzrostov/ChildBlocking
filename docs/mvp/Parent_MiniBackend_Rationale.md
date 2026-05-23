# Rationale for the Parent-level Mini-backend

> Documentation index: see `README.md`.

---

## Context

For MVP, the selected local architecture is:

```text
Parent PC
  React UI
     ↓
  Parent Host / mini-backend
     ↓ LAN
Child PC
  Child Agent
```

A cloud backend and central database are not needed at this stage.

For MVP, user authorization/authentication and strong anti-bypass/tamper-protection are also out of scope.
They belong to the target TZ/post-MVP scope.

---

## Why React SPA Alone Is Not Enough

A React SPA in the browser can:

```text
- display the interface;
- store simple settings in localStorage / IndexedDB;
- make HTTP requests to a known address;
- open a WebSocket to a known address.
```

But the browser is restricted and is not suitable as the only control layer.

---

## Main Browser Limitations

### 1. No Proper LAN Discovery

The browser cannot fully:

```text
- scan the local network;
- do UDP broadcast;
- do mDNS/Bonjour discovery;
- do ping sweep;
- inspect the ARP table;
- search for devices in the subnet.
```

For MVP, manual IP entry is possible, but a Parent Host is needed for good UX.

---

### 2. CORS and Browser Security

If the React UI runs from one address and the Child Agent is located at another:

```text
React UI: http://localhost:3000
Child Agent: http://192.168.1.45:5050
```

the following restrictions appear:

```text
- CORS;
- HTTPS/HTTP mixed content;
- Private Network Access restrictions;
- self-signed certificate issues.
```

Parent Host can be the single communication point for React UI and hide these details.

---

### 3. Fragile Browser Settings Storage

The browser can store data in:

```text
- localStorage;
- IndexedDB.
```

But this is not system-level storage.

Cons:

```text
- the user can clear site data;
- data is tied to a specific browser;
- another browser will not see the settings;
- backup is inconvenient;
- storing pairing/token/device list is harder.
```

Parent Host can store settings in a normal local file.

---

### 4. The Browser Does Not Work as a Background Process

The browser cannot reliably:

```text
- run in the background after the tab is closed;
- regularly check Child Agent availability;
- receive events without an open UI;
- perform service tasks;
- keep local application state independently of the tab.
```

Parent Host can live as a local application process.

---

### 5. No System-level Capabilities

The browser cannot:

```text
- write files to arbitrary folders;
- open local ports;
- launch processes;
- manage the firewall;
- install certificates;
- perform full network diagnostics;
- perform OS service operations.
```

Parent Host can perform these tasks if needed.

---

## Why Parent Host Is Needed

Parent Host is needed as a local control layer between React UI and Child Agent.

It is responsible for:

```text
- serving the React SPA;
- storing the list of child computers;
- storing the list of child devices;
- storing pairing tokens / keys later, after post-MVP pairing is introduced;
- sending settings to Child Agent;
- receiving status from Child Agent;
- proxying React UI requests;
- future LAN discovery;
- bypassing browser restrictions;
- packaging the parent application as a local app.
```

---

## What Parent Host Does NOT Do

Important: Parent Host is not the source of truth.

It must not:

```text
- track computer usage time for the child;
- decide when to block the Child PC;
- store the only copy of limits;
- be required for the Child Agent to work.
```

The source of truth is the Child Agent.

---

## Source of Truth

```text
Child Agent stores limits locally.
Child Agent tracks time locally.
Child Agent blocks the computer locally.
Child Agent works without network access and without the Parent PC.
```

Parent Host only changes settings and shows status.

---

## MVP Decision

For MVP, the fixed option is:

```text
React UI + Parent Host + Child Agent
```

Where:

```text
React UI:
- parent interface;
- limit management;
- status display.

Parent Host:
- local mini-backend;
- device list storage;
- communication with Child Agent over LAN;
- bypassing browser restrictions.

Child Agent:
- autonomous agent on the child’s computer;
- local config/usage/log storage;
- time tracking;
- computer blocking.
```

---

## Why This Is Better Than React-only

A React-only option is possible for MVP-0:

```text
React SPA → directly to Child Agent
```

But it requires:

```text
- manual IP entry;
- CORS support on the Child Agent side;
- storing settings in the browser;
- no proper discovery;
- dependency on an open browser.
```

For MVP, it is better to use:

```text
React SPA → Parent Host → Child Agent
```

because this provides a more reliable and extensible architecture.

---

## Summary

The Parent-level mini-backend is needed not as a full server, but as a local host.

Its purpose:

```text
remove browser limitations,
store local settings,
manage communication with Child Agent,
prepare the foundation for LAN discovery and normal desktop-like UX.
```

Final decision:

```text
MVP:
Parent PC: React UI + Parent Host
Child PC: Child Agent
Network: LAN
Cloud backend: no
Central DB: no
```
