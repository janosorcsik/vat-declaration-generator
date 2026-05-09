import { useRef, useState, type DragEvent, type ChangeEvent } from 'react';

interface FileUploadProps {
  onUpload: (file: File) => void;
  isLoading: boolean;
}

const MAX_FILE_SIZE_BYTES = 5 * 1024 * 1024; // 5 MB

export function FileUpload({ onUpload, isLoading }: FileUploadProps) {
  const [isDragOver, setIsDragOver] = useState(false);
  const [clientError, setClientError] = useState<string | null>(null);
  const inputRef = useRef<HTMLInputElement>(null);

  function validateAndSubmit(file: File) {
    setClientError(null);

    if (!file.name.toLowerCase().endsWith('.csv')) {
      setClientError('Only .csv files are accepted.');
      return;
    }

    if (file.size > MAX_FILE_SIZE_BYTES) {
      setClientError('File size must not exceed 5 MB.');
      return;
    }

    onUpload(file);
  }

  function handleDragOver(e: DragEvent<HTMLDivElement>) {
    e.preventDefault();
    setIsDragOver(true);
  }

  function handleDragLeave(e: DragEvent<HTMLDivElement>) {
    e.preventDefault();
    setIsDragOver(false);
  }

  function handleDrop(e: DragEvent<HTMLDivElement>) {
    e.preventDefault();
    setIsDragOver(false);
    const file = e.dataTransfer.files[0];
    if (file) validateAndSubmit(file);
  }

  function handleChange(e: ChangeEvent<HTMLInputElement>) {
    const file = e.target.files?.[0];
    if (file) validateAndSubmit(file);
    // Reset input so the same file can be re-uploaded after fixing errors
    e.target.value = '';
  }

  return (
    <div className="upload-container">
      <div
        className={`dropzone${isDragOver ? ' dropzone--active' : ''}${isLoading ? ' dropzone--loading' : ''}`}
        onDragOver={handleDragOver}
        onDragLeave={handleDragLeave}
        onDrop={handleDrop}
        onClick={() => !isLoading && inputRef.current?.click()}
        role="button"
        tabIndex={0}
        aria-label="Upload CSV file"
        onKeyDown={(e) => e.key === 'Enter' && !isLoading && inputRef.current?.click()}
      >
        <input
          ref={inputRef}
          type="file"
          accept=".csv,text/csv"
          onChange={handleChange}
          style={{ display: 'none' }}
          aria-hidden="true"
        />
        {isLoading ? (
          <div className="dropzone__content">
            <div className="spinner" aria-label="Processing" />
            <p>Processing file&hellip;</p>
          </div>
        ) : (
          <div className="dropzone__content">
            <svg className="dropzone__icon" viewBox="0 0 24 24" aria-hidden="true">
              <path d="M14 2H6a2 2 0 0 0-2 2v16a2 2 0 0 0 2 2h12a2 2 0 0 0 2-2V8l-6-6z" />
              <polyline points="14 2 14 8 20 8" />
              <line x1="12" y1="18" x2="12" y2="12" />
              <line x1="9" y1="15" x2="15" y2="15" />
            </svg>
            <p className="dropzone__primary">Drag &amp; drop your CSV file here</p>
            <p className="dropzone__secondary">or click to browse &mdash; max 5 MB</p>
          </div>
        )}
      </div>

      {clientError && (
        <p className="error-message" role="alert">
          {clientError}
        </p>
      )}
    </div>
  );
}
