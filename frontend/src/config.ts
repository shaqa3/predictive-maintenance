export const API_BASE =
  (import.meta.env.VITE_API_BASE as string | undefined) ?? 'http://localhost:5299';

export const HUB_URL = `${API_BASE}/hubs/telemetry`;

export const STATUS_COLOR: Record<string, string> = {
  healthy: '#39d3a3',
  warning: '#ffb020',
  critical: '#ff5c72',
};
