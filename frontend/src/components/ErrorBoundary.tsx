import { Component, type ErrorInfo, type ReactNode } from 'react';

interface ErrorBoundaryProps {
  children: ReactNode;
}

interface ErrorBoundaryState {
  hasError: boolean;
}

/**
 * Global UI exception handler. Catches render/lifecycle errors anywhere in the tree and
 * shows a recoverable fallback instead of a blank white screen. This is the frontend
 * counterpart to the backend's GlobalExceptionHandler.
 *
 * Note: error boundaries do not catch errors in async callbacks or event handlers — those
 * are handled where they occur (API calls in the form, the connection banner) and, as a
 * final net, the global `unhandledrejection` listener registered in main.tsx.
 */
export class ErrorBoundary extends Component<ErrorBoundaryProps, ErrorBoundaryState> {
  state: ErrorBoundaryState = { hasError: false };

  static getDerivedStateFromError(): ErrorBoundaryState {
    return { hasError: true };
  }

  componentDidCatch(error: Error, info: ErrorInfo) {
    // In production this would report to a monitoring service (e.g. Application Insights,
    // Sentry); for this exercise we log to the console.
    console.error('Unhandled UI error:', error, info.componentStack);
  }

  private readonly handleReload = () => {
    window.location.reload();
  };

  render() {
    if (this.state.hasError) {
      return (
        <div className="error-boundary" role="alert">
          <h1>Something went wrong</h1>
          <p>An unexpected error occurred. Please reload the page and try again.</p>
          <button type="button" onClick={this.handleReload}>
            Reload
          </button>
        </div>
      );
    }

    return this.props.children;
  }
}
