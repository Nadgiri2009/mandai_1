import * as XLSX from "xlsx";
import { jsPDF } from "jspdf";
import "jspdf-autotable";

export function exportRowsToExcel(
  rows: Record<string, string | number>[],
  sheetName: string,
  fileName: string
) {
  const worksheet = XLSX.utils.json_to_sheet(rows);
  const workbook = XLSX.utils.book_new();
  XLSX.utils.book_append_sheet(workbook, worksheet, sheetName);
  XLSX.writeFile(workbook, fileName);
}

export function exportRowsToPdf(
  title: string,
  columns: string[],
  rows: Array<Array<string | number>>,
  fileName: string
) {
  const doc = new jsPDF({ unit: "pt", format: "a4" });
  (doc as any).autoTable({
    head: [columns],
    body: rows,
    startY: 40,
    theme: "striped",
    headStyles: { fillColor: [242, 242, 242], textColor: [34, 34, 34], fontStyle: "bold" },
    styles: { fontSize: 9, cellPadding: 4, halign: "left" }
  });
  doc.text(title, 40, 24);
  doc.save(fileName);
}
