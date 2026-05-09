export interface VatGroup {
  vatRate: number;
  totalNet: number;
  totalVat: number;
  totalGross: number;
}

export interface Totals {
  totalNet: number;
  totalVat: number;
  totalGross: number;
}

export interface VatReportResponse {
  groups: VatGroup[];
  totals: Totals;
}

export interface ValidationError {
  row: number;
  field: string;
  message: string;
}

export interface ProblemDetails {
  type?: string;
  title: string;
  status: number;
  detail?: string;
  // ASP.NET flattens ProblemDetails.Extensions into the root JSON object
  errors?: ValidationError[];
}
