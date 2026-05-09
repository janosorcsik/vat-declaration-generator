import type { VatReportResponse, ProblemDetails } from '../types/report';

const API_BASE_URL = import.meta.env.VITE_API_URL ?? 'http://localhost:8080';

export class ApiError extends Error {
  readonly problem: ProblemDetails;
  readonly status: number;

  constructor(problem: ProblemDetails, status: number) {
    super(problem.title);
    this.name = 'ApiError';
    this.problem = problem;
    this.status = status;
  }
}

export async function uploadCsv(file: File): Promise<VatReportResponse> {
  const formData = new FormData();
  formData.append('file', file);

  const response = await fetch(`${API_BASE_URL}/api/upload`, {
    method: 'POST',
    body: formData,
  });

  if (response.ok) {
    return response.json() as Promise<VatReportResponse>;
  }

  // All error responses use ProblemDetails
  let problem: ProblemDetails;
  try {
    problem = (await response.json()) as ProblemDetails;
  } catch {
    problem = {
      title: 'Unexpected error',
      status: response.status,
      detail: `Server responded with status ${response.status}.`,
    };
  }

  throw new ApiError(problem, response.status);
}
