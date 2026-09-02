export function openPrintWindow(printContainer: HTMLElement) {
  if (!printContainer) return;

  const printWindow = window.open("", "_blank", "width=600,height=800");
  if (!printWindow) {
    window.alert("Unable to open print window. Please allow popups and try again.");
    return;
  }

  // Capture all stylesheets from the main document
  const styleLinks = Array.from(document.querySelectorAll('link[rel="stylesheet"]'))
    .map((node) => {
      const href = (node as HTMLLinkElement).href;
      return `<link rel="stylesheet" href="${href}" />`;
    })
    .join("\n");

  const inlineStyles = Array.from(document.querySelectorAll('style'))
    .map((node) => node.outerHTML)
    .join("\n");

  // Clone the receipt container to preserve structure and classes
  const clonedContent = printContainer.cloneNode(true) as HTMLElement;

  const html = `<!DOCTYPE html>
<html>
  <head>
    <meta charset="utf-8" />
    <title>Print Receipt</title>
    <meta name="viewport" content="width=device-width, initial-scale=1" />
    ${styleLinks}
    ${inlineStyles}
    <style>
      * { margin: 0; padding: 0; }
      @page { size: 58mm 200mm; margin: 0; }
      html, body { 
        width: 58mm !important; 
        margin: 0 !important; 
        padding: 0 !important;
        background: white;
      }
      body { 
        font-family: system-ui, -apple-system, sans-serif;
      }
      .no-print { display: none !important; }
      .print-receipt { display: block !important; visibility: visible !important; }
      .print-receipt * { visibility: visible !important; }
      .receipt-thermal-sheet { 
        width: 58mm !important; 
        max-width: 58mm !important; 
        margin: 0 auto !important; 
        padding: 2mm !important;
        font-size: 2.6mm !important;
        font-family: 'Noto Sans Devanagari', system-ui, Arial, sans-serif !important;
      }
    </style>
  </head>
  <body>
    ${clonedContent.innerHTML}
    <script>
      function printWhenReady() {
        try {
          if (window.closed) return;
          window.focus();
          window.print();
        } catch (e) {
          console.error(e);
        }
      }

      if (document.readyState === 'complete') {
        setTimeout(printWhenReady, 250);
      } else {
        window.addEventListener('load', function () {
          setTimeout(printWhenReady, 250);
        }, { once: true });
      }

      window.onafterprint = function() {
        window.close();
      };
    <\/script>
  </body>
</html>`;

  printWindow.document.open();
  printWindow.document.write(html);
  printWindow.document.close();
}
