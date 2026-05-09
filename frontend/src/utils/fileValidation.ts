/** Maximum upload size enforced client-side. Must match the backend Upload:MaxFileSizeBytes. */
export const MAX_FILE_SIZE_BYTES = 5 * 1024 * 1024; // 5 MB

/**
 * Validates a File before uploading.
 * Returns a human-readable error message, or null if the file is acceptable.
 */
export function validateFile(file: File): string | null {
  if (!file.name.toLowerCase().endsWith('.csv')) {
    return 'Only .csv files are accepted.';
  }

  if (file.size > MAX_FILE_SIZE_BYTES) {
    return 'File size must not exceed 5 MB.';
  }

  return null;
}
