import type { VatReportResponse } from '../types/report';

interface ReportTableProps {
  report: VatReportResponse;
}

function formatHuf(value: number): string {
  return value.toLocaleString('hu-HU', {
    minimumFractionDigits: 2,
    maximumFractionDigits: 2,
  });
}

function formatVatRate(rate: number): string {
  return rate === 0 ? '0% (Exempt)' : `${rate}%`;
}

export function ReportTable({ report }: ReportTableProps) {
  return (
    <div className="report-container">
      <h2 className="report-title">VAT Declaration Report</h2>
      <div className="table-wrapper">
        <table className="report-table" aria-label="VAT Declaration Report">
          <thead>
            <tr>
              <th scope="col">VAT Rate</th>
              <th scope="col" className="align-right">Total Net (HUF)</th>
              <th scope="col" className="align-right">Total VAT (HUF)</th>
              <th scope="col" className="align-right">Total Gross (HUF)</th>
            </tr>
          </thead>
          <tbody>
            {report.groups.map((group) => (
              <tr key={group.vatRate}>
                <td>{formatVatRate(group.vatRate)}</td>
                <td className="align-right">{formatHuf(group.totalNet)}</td>
                <td className="align-right">{formatHuf(group.totalVat)}</td>
                <td className="align-right">{formatHuf(group.totalGross)}</td>
              </tr>
            ))}
          </tbody>
          <tfoot>
            <tr className="totals-row">
              <th scope="row">Grand Total</th>
              <td className="align-right">{formatHuf(report.totals.totalNet)}</td>
              <td className="align-right">{formatHuf(report.totals.totalVat)}</td>
              <td className="align-right">{formatHuf(report.totals.totalGross)}</td>
            </tr>
          </tfoot>
        </table>
      </div>
    </div>
  );
}
