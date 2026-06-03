import type {
  AgentStatusDto,
  ChildDeviceConfig,
  DiscoveryResponse,
  EventLogItem,
  ExtendTimeRequest,
  PolicyConfig
} from "../types";

const baseUrl = import.meta.env.VITE_PARENT_HOST_URL ?? "http://localhost:5060";

async function request<T>(path: string, init?: RequestInit): Promise<T> {
  const response = await fetch(`${baseUrl}${path}`, {
    headers: {
      "Content-Type": "application/json",
      ...(init?.headers ?? {})
    },
    ...init
  });

  if (!response.ok) {
    throw new Error(`${response.status} ${response.statusText}`);
  }

  if (response.status === 204) {
    return undefined as T;
  }

  return await response.json() as T;
}

export const parentHostClient = {
  getChildren: () => request<ChildDeviceConfig[]>("/api/children"),

  addChild: (child: Omit<ChildDeviceConfig, "id"> & { id?: string }) =>
    request<ChildDeviceConfig>("/api/children", {
      method: "POST",
      body: JSON.stringify(child)
    }),

  deleteChild: (id: string) =>
    request<void>(`/api/children/${id}`, { method: "DELETE" }),

  getStatus: (id: string) =>
    request<AgentStatusDto>(`/api/children/${id}/status`),

  getConfig: (id: string) =>
    request<PolicyConfig>(`/api/children/${id}/config`),

  setConfig: (id: string, config: PolicyConfig) =>
    request<void>(`/api/children/${id}/config`, {
      method: "PUT",
      body: JSON.stringify(config)
    }),

  extend: (id: string, requestBody: ExtendTimeRequest) =>
    request<void>(`/api/children/${id}/extend`, {
      method: "POST",
      body: JSON.stringify(requestBody)
    }),

  lock: (id: string) =>
    request<void>(`/api/children/${id}/lock`, { method: "POST" }),

  unlock: (id: string) =>
    request<void>(`/api/children/${id}/unlock`, { method: "POST" }),

  getEvents: (id: string) =>
    request<EventLogItem[]>(`/api/children/${id}/events`),

  discover: () =>
    request<DiscoveryResponse[]>("/api/discovery")
};
