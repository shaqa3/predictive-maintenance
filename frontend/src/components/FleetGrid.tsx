import { STATUS_COLOR } from '../config';
import type { EngineState } from '../types';

interface FleetGridProps {
  fleet: EngineState[];
  selectedId: number | null;
  onSelect: (id: number) => void;
  rulCap: number;
}

export function FleetGrid({ fleet, selectedId, onSelect, rulCap }: FleetGridProps) {
  return (
    <div className="fleet">
      {fleet.map((e) => {
        const color = STATUS_COLOR[e.status];
        const pct = Math.min(100, (e.predictedRul / rulCap) * 100);
        return (
          <button
            key={e.id}
            type="button"
            className={`engine ${selectedId === e.id ? 'engine--active' : ''}`}
            style={{ ['--status' as string]: color }}
            aria-pressed={selectedId === e.id}
            onClick={() => onSelect(e.id)}
          >
            <div className="engine__top">
              <span className="engine__id">Engine #{e.id}</span>
              {e.anomaly && <span className="engine__anomaly" title="Sensor anomaly detected">⚠ anomaly</span>}
            </div>

            <div className="engine__rul">
              <span className="engine__rul-val">{Math.round(e.predictedRul)}</span>
              <span className="engine__rul-unit">cycles RUL</span>
            </div>

            <div className="engine__bar">
              <div className="engine__bar-fill" style={{ width: `${pct}%`, background: color }} />
            </div>

            <div className="engine__foot">
              <span className="engine__status" style={{ color }}>{e.status}</span>
              <span className="engine__cycle">cycle {e.cycle} · true {Math.round(e.trueRul)}</span>
            </div>
          </button>
        );
      })}
    </div>
  );
}
