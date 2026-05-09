import { useState } from 'react';
import { FileUpload } from './components/FileUpload';
import { ReportTable } from './components/ReportTable';
import { DownloadPdfButton } from './components/DownloadPdfButton';
import { uploadCsv, ApiError } from './services/api';
import type { VatReportResponse, ValidationError } from './types/report';
import './App.css';

type AppState =
  | { phase: 'idle' }
  | { phase: 'loading' }
  | { phase: 'success'; report: VatReportResponse }
  | { phase: 'error-file'; message: string }
  | { phase: 'error-validation'; errors: ValidationError[] }
  | { phase: 'error-server'; message: string };

export default function App() {
  const [state, setState] = useState<AppState>({ phase: 'idle' });

  async function handleUpload(file: File) {
    setState({ phase: 'loading' });
    try {
      const report = await uploadCsv(file);
      setState({ phase: 'success', report });
    } catch (err) {
      if (err instanceof ApiError) {
        if (err.status === 422) {
          setState({
            phase: 'error-validation',
            errors: err.problem.errors ?? [],
          });
        } else if (err.status === 400) {
          setState({
            phase: 'error-file',
            message: err.problem.detail ?? err.problem.title,
          });
        } else {
          setState({
            phase: 'error-server',
            message: err.problem.detail ?? 'An unexpected server error occurred.',
          });
        }
      } else {
        setState({
          phase: 'error-server',
          message: 'Could not reach the server. Please check your connection.',
        });
      }
    }
  }

  function handleReset() {
    setState({ phase: 'idle' });
  }

  const isLoading = state.phase === 'loading';

  return (
    <div className="app">
      <header className="app-header">
        <h1>Hungarian VAT Declaration Generator</h1>
        <p className="app-subtitle">Upload a CSV file to calculate and export your VAT report</p>
      </header>

      <main className="app-main">
        <FileUpload onUpload={handleUpload} isLoading={isLoading} />

        {state.phase === 'error-file' && (
          <div className="alert alert--error" role="alert">
            <strong>Invalid file:</strong> {state.message}
          </div>
        )}

        {state.phase === 'error-server' && (
          <div className="alert alert--error" role="alert">
            <strong>Server error:</strong> {state.message}
          </div>
        )}

        {state.phase === 'error-validation' && (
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
        )}

        {state.phase === 'success' && (
          <>
            <div className="report-actions">
              <DownloadPdfButton report={state.report} />
              <button className="btn btn--secondary" onClick={handleReset} type="button">
                Upload another file
              </button>
            </div>
            <ReportTable report={state.report} />
          </>
        )}
      </main>
    </div>
  );
}
