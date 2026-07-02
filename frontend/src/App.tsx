import { useEffect, useState } from 'react';
import './App.css';
import { useTelemetry } from './hooks/useTelemetry';
import { ConnectionBadge } from './components/ConnectionBadge';
import { Scorecard } from './components/Scorecard';
import { FleetGrid } from './components/FleetGrid';
import { EngineDetail } from './components/EngineDetail';
import { ScatterPanel } from './components/ScatterPanel';

export default function App() {
  const { connection, modelInfo, fleet, history } = useTelemetry();
  const [selectedId, setSelectedId] = useState<number | null>(null);

  // Auto-select the most at-risk engine (fleet is sorted by RUL ascending).
  useEffect(() => {
    if (selectedId === null && fleet.length > 0) setSelectedId(fleet[0].id);
  }, [fleet, selectedId]);

  const selected = fleet.find((e) => e.id === selectedId);
  const rulCap = modelInfo?.rulCap ?? 125;

  return (
    <div className="app">
      <header className="app__header">
        <div className="app__title">
          <h1>Predictive Maintenance</h1>
          <p>Turbofan Remaining-Useful-Life prediction · ML.NET on NASA C-MAPSS, streamed live over SignalR</p>
        </div>
        <ConnectionBadge state={connection} />
      </header>

      <Scorecard info={modelInfo} />

      <div className="app__main">
        <section className="app__fleet">
          <h2 className="section-title">Fleet · {fleet.length} engines</h2>
          <FleetGrid
            fleet={fleet}
            selectedId={selectedId}
            onSelect={setSelectedId}
            rulCap={rulCap}
          />
        </section>

        <section className="app__detail">
          {modelInfo && (
            <EngineDetail
              engine={selected}
              history={selectedId !== null ? history.get(selectedId) ?? [] : []}
              info={modelInfo}
            />
          )}
        </section>
      </div>

      {modelInfo && <ScatterPanel info={modelInfo} />}

      <footer className="app__footer">
        Data: NASA C-MAPSS Turbofan Degradation (FD001) · model trains at startup, replay streams held-out test engines
      </footer>
    </div>
  );
}
