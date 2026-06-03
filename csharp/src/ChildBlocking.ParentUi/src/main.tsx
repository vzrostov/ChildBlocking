import React, { useEffect, useState } from "react";
import { createRoot } from "react-dom/client";
import { parentHostClient } from "./api/parentHostClient";
import type { AgentStatusDto, ChildDeviceConfig, DiscoveryResponse, EventLogItem, PolicyConfig } from "./types";
import "./styles.css";

function formatSeconds(seconds: number): string {
  const safe = Math.max(0, seconds);
  const hours = Math.floor(safe / 3600);
  const minutes = Math.floor((safe % 3600) / 60);
  return `${hours.toString().padStart(2, "0")}:${minutes.toString().padStart(2, "0")}`;
}

function App() {
  const [children, setChildren] = useState<ChildDeviceConfig[]>([]);
  const [selectedId, setSelectedId] = useState<string>("");
  const [status, setStatus] = useState<AgentStatusDto | null>(null);
  const [config, setConfig] = useState<PolicyConfig | null>(null);
  const [events, setEvents] = useState<EventLogItem[]>([]);
  const [discovery, setDiscovery] = useState<DiscoveryResponse[]>([]);
  const [newHost, setNewHost] = useState("localhost");
  const [newName, setNewName] = useState("Child PC");
  const [error, setError] = useState<string>("");

  async function loadChildren() {
    const items = await parentHostClient.getChildren();
    setChildren(items);
    if (!selectedId && items.length > 0) {
      setSelectedId(items[0].id);
    }
  }

  async function loadSelected() {
    if (!selectedId) return;
    try {
      setError("");
      const [s, c, e] = await Promise.all([
        parentHostClient.getStatus(selectedId),
        parentHostClient.getConfig(selectedId),
        parentHostClient.getEvents(selectedId)
      ]);
      setStatus(s);
      setConfig(c);
      setEvents(e);
    } catch (err) {
      setError(err instanceof Error ? err.message : String(err));
    }
  }

  useEffect(() => {
    loadChildren().catch(err => setError(String(err)));
  }, []);

  useEffect(() => {
    loadSelected();
    const handle = window.setInterval(loadSelected, 5000);
    return () => window.clearInterval(handle);
  }, [selectedId]);

  async function addManualChild() {
    const child = await parentHostClient.addChild({
      displayName: newName,
      host: newHost,
      port: 5055
    });
    setSelectedId(child.id);
    await loadChildren();
  }

  async function saveLimit() {
    if (!selectedId || !config) return;
    await parentHostClient.setConfig(selectedId, config);
    await loadSelected();
  }

  async function discover() {
    const items = await parentHostClient.discover();
    setDiscovery(items);
  }

  async function addDiscovered(item: DiscoveryResponse) {
    const child = await parentHostClient.addChild({
      displayName: item.deviceName,
      host: item.host,
      port: item.port
    });
    setSelectedId(child.id);
    await loadChildren();
  }

  const totalLimit = status ? status.dailyLimitSeconds + status.extraTimeSeconds : 0;

  return (
    <div className="app">
      <aside className="sidebar">
        <h1>ChildBlocking</h1>

        <h2>Children</h2>
        {children.map(child => (
          <button
            key={child.id}
            className={child.id === selectedId ? "selected" : ""}
            onClick={() => setSelectedId(child.id)}
          >
            {child.displayName}<br />
            <small>{child.host}:{child.port}</small>
          </button>
        ))}

        <h2>Add manually</h2>
        <input value={newName} onChange={e => setNewName(e.target.value)} placeholder="Name" />
        <input value={newHost} onChange={e => setNewHost(e.target.value)} placeholder="Host/IP" />
        <button onClick={addManualChild}>Add child</button>

        <h2>Discovery</h2>
        <button onClick={discover}>Scan LAN</button>
        {discovery.map(item => (
          <div className="discovered" key={`${item.host}:${item.port}`}>
            <div>{item.deviceName}</div>
            <small>{item.host}:{item.port}</small>
            <button onClick={() => addDiscovered(item)}>Add</button>
          </div>
        ))}
      </aside>

      <main>
        {error && <div className="error">{error}</div>}

        {!selectedId && <p>Select or add a child computer.</p>}

        {selectedId && status && (
          <section className="card">
            <h2>Status</h2>
            <div className="remaining">
              {formatSeconds(status.remainingSeconds)} / {formatSeconds(totalLimit)}
            </div>
            <p>Used today: {formatSeconds(status.usedTodaySeconds)}</p>
            <p>State: {status.state}</p>
            <p>Idle: {String(status.isIdle)}</p>
            <p>Locked: {String(status.isLocked)}</p>

            <div className="actions">
              <button onClick={() => parentHostClient.extend(selectedId, { extraSeconds: 900, reason: "+15 from parent" }).then(loadSelected)}>+15 min</button>
              <button onClick={() => parentHostClient.extend(selectedId, { extraSeconds: 1800, reason: "+30 from parent" }).then(loadSelected)}>+30 min</button>
              <button onClick={() => parentHostClient.lock(selectedId).then(loadSelected)}>Lock</button>
              <button onClick={() => parentHostClient.unlock(selectedId).then(loadSelected)}>Unlock</button>
            </div>
          </section>
        )}

        {selectedId && config && (
          <section className="card">
            <h2>Config</h2>
            <label>
              Daily limit minutes
              <input
                type="number"
                value={Math.floor(config.dailyLimitSeconds / 60)}
                onChange={e => setConfig({ ...config, dailyLimitSeconds: Number(e.target.value) * 60 })}
              />
            </label>
            <label>
              Idle timeout seconds
              <input
                type="number"
                value={config.idleTimeoutSeconds}
                onChange={e => setConfig({ ...config, idleTimeoutSeconds: Number(e.target.value) })}
              />
            </label>
            <button onClick={saveLimit}>Save config</button>
          </section>
        )}

        {selectedId && (
          <section className="card">
            <h2>Events</h2>
            <button onClick={loadSelected}>Refresh</button>
            <table>
              <thead>
                <tr>
                  <th>Time</th>
                  <th>Type</th>
                  <th>Message</th>
                </tr>
              </thead>
              <tbody>
                {events.map((event, index) => (
                  <tr key={index}>
                    <td>{event.timestamp}</td>
                    <td>{event.eventType}</td>
                    <td>{event.message}</td>
                  </tr>
                ))}
              </tbody>
            </table>
          </section>
        )}
      </main>
    </div>
  );
}

createRoot(document.getElementById("root")!).render(<App />);
