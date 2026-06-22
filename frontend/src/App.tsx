import { CalculatorForm } from './components/CalculatorForm';
import { ConnectionBanner } from './components/ConnectionBanner';
import { useBackendStatus } from './hooks/useBackendStatus';
import './App.css';

function App() {
  const { status, operations } = useBackendStatus();
  const offline = status === 'offline';

  return (
    <>
      {offline && <ConnectionBanner />}
      <main className={offline ? 'app app--offline' : 'app'}>
        <CalculatorForm
          operations={operations}
          online={status === 'online'}
          unreachable={offline}
        />
      </main>
    </>
  );
}

export default App;
