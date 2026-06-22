import { execSync } from 'node:child_process';
import { dirname, resolve } from 'node:path';
import { fileURLToPath } from 'node:url';

// Runs once after the whole Docker e2e run. Playwright's webServer kills `docker compose up`,
// but a hard process kill (notably on Windows) doesn't always stop the containers, so we
// explicitly tear the stack down here to guarantee a clean exit.
export default function globalTeardown() {
  const repoRoot = resolve(dirname(fileURLToPath(import.meta.url)), '..', '..');
  try {
    execSync('docker compose down', { cwd: repoRoot, stdio: 'inherit' });
  } catch (error) {
    console.warn('docker compose down failed during e2e teardown:', error);
  }
}
