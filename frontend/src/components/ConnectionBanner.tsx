/** Fixed red bar shown across the top of the page while the backend is unreachable. */
export function ConnectionBanner() {
  return (
    <div className="connection-banner" role="alert">
      <span aria-hidden="true">⚠</span> Backend server is unreachable — calculations are
      disabled. Retrying…
    </div>
  );
}
