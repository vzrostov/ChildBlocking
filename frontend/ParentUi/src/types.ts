export interface ChildDeviceConfig {
  id: string;
  displayName: string;
  host: string;
  port: number;
}

export interface AgentStatusDto {
  dailyLimitSeconds: number;
  usedTodaySeconds: number;
  extraTimeSeconds: number;
  remainingSeconds: number;
  isLocked: boolean;
  isIdle: boolean;
  isUserLoggedIn: boolean;
  state: string;
}

export interface PolicyConfig {
  schemaVersion: number;
  dailyLimitSeconds: number;
  idleTimeoutSeconds: number;
  warningGraceSeconds: number;
}

export interface ExtendTimeRequest {
  extraSeconds: number;
  reason?: string;
}

export interface EventLogItem {
  timestamp: string;
  level: string;
  eventType: string;
  message: string;
  data: Record<string, unknown>;
}

export interface DiscoveryResponse {
  type: string;
  protocolVersion: number;
  deviceName: string;
  host: string;
  port: number;
  agentVersion: string;
}
