const pdfJsUrl = "/lib/pdfjs/pdf.mjs";
const pdfWorkerUrl = "/lib/pdfjs/pdf.worker.min.mjs";
let loadedDocumentId;
let loadedPdf;

export async function renderPdfPage(canvas, documentId, bytes, pageNumber) {
    const pdfjs = await import(pdfJsUrl);
    pdfjs.GlobalWorkerOptions.workerSrc = pdfWorkerUrl;

    if (loadedDocumentId !== documentId) {
        if (loadedPdf) {
            await loadedPdf.loadingTask.destroy();
        }

        loadedPdf = await pdfjs.getDocument({ data: bytes }).promise;
        loadedDocumentId = documentId;
    }

    if (!Number.isInteger(pageNumber) || pageNumber < 1 || pageNumber > loadedPdf.numPages) {
        throw new RangeError("The requested PDF page is outside the document.");
    }

    const page = await loadedPdf.getPage(pageNumber);
    const viewport = page.getViewport({ scale: 1.35 });
    const context = canvas.getContext("2d");
    canvas.width = viewport.width;
    canvas.height = viewport.height;
    await page.render({ canvasContext: context, viewport }).promise;
    page.cleanup();
    return loadedPdf.numPages;
}

export function downloadPdf(fileName, bytes) {
    const blob = new Blob([bytes], { type: "application/pdf" });
    const url = URL.createObjectURL(blob);
    const anchor = document.createElement("a");
    anchor.href = url;
    anchor.download = fileName;
    anchor.click();
    setTimeout(() => URL.revokeObjectURL(url), 1000);
}

export async function dispose() {
    if (loadedPdf) {
        await loadedPdf.loadingTask.destroy();
        loadedPdf = undefined;
        loadedDocumentId = undefined;
    }
}
