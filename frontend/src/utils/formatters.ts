/**
 * Formats a numeric amount as a Hungarian Forint (HUF) string
 * with exactly two decimal places, using the Hungarian locale for separators.
 */
export function formatHuf(value: number): string {
  return value.toLocaleString('hu-HU', {
    minimumFractionDigits: 2,
    maximumFractionDigits: 2,
  });
}

/**
 * Formats a VAT rate integer into a display label.
 * 0 is shown as "0% (Exempt)"; all other rates as "{n}%".
 */
export function formatVatRate(rate: number): string {
  return rate === 0 ? '0% (Exempt)' : `${rate}%`;
}
