import type { VatReportResponse } from '../types/report';
import { exportReportAsPdf } from '../utils/pdfExport';

interface DownloadPdfButtonProps {
  report: VatReportResponse;
}

export function DownloadPdfButton({ report }: DownloadPdfButtonProps) {
  function handleClick() {
    exportReportAsPdf(report);
  }

  return (
    <button className="btn btn--primary" onClick={handleClick} type="button">
      Download PDF
    </button>
  );
}
