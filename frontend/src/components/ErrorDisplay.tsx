import type { ValidationError } from '../types/report';

export type ErrorState =
  | { phase: 'error-file'; message: string }
  | { phase: 'error-validation'; errors: ValidationError[] }
  | { phase: 'error-server'; message: string };

interface ErrorDisplayProps {
  state: ErrorState;
}

export function ErrorDisplay({ state }: ErrorDisplayProps) {
  if (state.phase === 'error-file') {
    return (
      <div className="alert alert--error" role="alert">
        <strong>Invalid file:</strong> {state.message}
      </div>
    );
  }

  if (state.phase === 'error-server') {
    return (
      <div className="alert alert--error" role="alert">
        <strong>Server error:</strong> {state.message}
      </div>
    );
  }

  // error-validation
  return (
    <div className="alert alert--error" role="alert">
      <strong>Validation errors found in your file:</strong>
      <ul className="error-list">
        {state.errors.map((e, i) => (
          <li key={i}>
            Row {e.row} &mdash; <em>{e.field}</em>: {e.message}
          </li>
        ))}
      </ul>
    </div>
  );
}
