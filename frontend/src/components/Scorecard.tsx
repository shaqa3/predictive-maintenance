import type { ModelInfo } from '../types';

interface Tile {
  label: string;
  value: string;
  sub: string;
}

export function Scorecard({ info }: { info: ModelInfo | null }) {
  if (!info) {
    return <div className="scorecard scorecard--loading">Loading model…</div>;
  }

  const tiles: Tile[] = [
    { label: 'RMSE', value: `${info.rmse.toFixed(1)}`, sub: 'cycles error' },
    { label: 'MAE', value: `${info.mae.toFixed(1)}`, sub: 'cycles error' },
    { label: 'R²', value: info.r2.toFixed(3), sub: 'test fit' },
    {
      label: 'Trained on',
      value: info.trainEngines.toLocaleString(),
      sub: `engines · ${info.trainRows.toLocaleString()} cycles`,
    },
  ];

  return (
    <div className="scorecard">
      <div className="scorecard__intro">
        <span className="scorecard__badge">ML.NET · FastTree regression</span>
        <span className="scorecard__ds">
          NASA C-MAPSS FD001 · predicting Remaining Useful Life
        </span>
      </div>
      <div className="scorecard__tiles">
        {tiles.map((t) => (
          <div key={t.label} className="stat">
            <span className="stat__label">{t.label}</span>
            <span className="stat__value">{t.value}</span>
            <span className="stat__sub">{t.sub}</span>
          </div>
        ))}
      </div>
    </div>
  );
}
