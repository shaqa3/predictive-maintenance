export interface SensorReading {
  name: string;
  value: number;
}

export interface EngineState {
  id: number;
  cycle: number;
  totalCycles: number;
  failureCycle: number;
  predictedRul: number;
  trueRul: number;
  health: number; // 0..100
  status: 'healthy' | 'warning' | 'critical';
  anomaly: boolean;
  sensors: SensorReading[];
}

export interface PredPoint {
  unit: number;
  actual: number;
  predicted: number;
}

export interface ModelInfo {
  rmse: number;
  mae: number;
  r2: number;
  trainRows: number;
  trainEngines: number;
  testEngines: number;
  predictions: PredPoint[];
  chartSensors: string[];
  fleetSize: number;
  rulCap: number;
}

/** One accumulated point in an engine's live history, for the detail charts. */
export interface HistoryPoint {
  cycle: number;
  predictedRul: number;
  trueRul: number;
  anomaly: boolean;
  [sensor: string]: number | boolean;
}

export type ConnectionState =
  | 'connecting'
  | 'connected'
  | 'reconnecting'
  | 'disconnected';
