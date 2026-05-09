import jsPDF from 'jspdf';
import autoTable from 'jspdf-autotable';
import type { VatReportResponse } from '../types/report';

function formatAmount(value: number): string {
  return value.toLocaleString('hu-HU', {
    minimumFractionDigits: 2,
    maximumFractionDigits: 2,
  });
}

export function exportReportAsPdf(report: VatReportResponse): void {
  const doc = new jsPDF();
  const generatedAt = new Date().toLocaleString('hu-HU');

  // Title
  doc.setFontSize(16);
  doc.setFont('helvetica', 'bold');
  doc.text('Hungarian VAT Declaration Report', 14, 20);

  // Date
  doc.setFontSize(10);
  doc.setFont('helvetica', 'normal');
  doc.text(`Generated: ${generatedAt}`, 14, 28);

  // Table rows
  const bodyRows = report.groups.map((g) => [
    g.vatRate === 0 ? '0% (Exempt)' : `${g.vatRate}%`,
    formatAmount(g.totalNet),
    formatAmount(g.totalVat),
    formatAmount(g.totalGross),
  ]);

  // Grand total row
  const totalsRow = [
    'TOTAL',
    formatAmount(report.totals.totalNet),
    formatAmount(report.totals.totalVat),
    formatAmount(report.totals.totalGross),
  ];

  autoTable(doc, {
    startY: 34,
    head: [['VAT Rate', 'Total Net (HUF)', 'Total VAT (HUF)', 'Total Gross (HUF)']],
    body: bodyRows,
    foot: [totalsRow],
    headStyles: { fillColor: [37, 99, 235], textColor: 255, fontStyle: 'bold' },
    footStyles: { fillColor: [30, 64, 175], textColor: 255, fontStyle: 'bold' },
    alternateRowStyles: { fillColor: [239, 246, 255] },
    columnStyles: {
      0: { halign: 'left' },
      1: { halign: 'right' },
      2: { halign: 'right' },
      3: { halign: 'right' },
    },
    styles: { fontSize: 11 },
  });

  doc.save('vat-declaration-report.pdf');
}
