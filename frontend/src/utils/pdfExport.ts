import jsPDF from 'jspdf';
import autoTable from 'jspdf-autotable';
import type { VatReportResponse } from '../types/report';
import { formatHuf, formatVatRate } from './formatters';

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
    formatVatRate(g.vatRate),
    formatHuf(g.totalNet),
    formatHuf(g.totalVat),
    formatHuf(g.totalGross),
  ]);

  // Grand total row
  const totalsRow = [
    'TOTAL',
    formatHuf(report.totals.totalNet),
    formatHuf(report.totals.totalVat),
    formatHuf(report.totals.totalGross),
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
