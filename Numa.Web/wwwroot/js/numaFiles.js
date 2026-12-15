// Descarga de archivos de texto generados en la app (copias de seguridad y CSV).

// Crea un Blob y lo descarga con un enlace temporal. Funciona en Chrome Android y en Safari iOS (también como PWA).
export function downloadText(fileName, content, mimeType) {
    const blob = new Blob([content], { type: mimeType });
    const url = URL.createObjectURL(blob);
    const link = document.createElement("a");
    link.href = url;
    link.download = fileName;
    link.rel = "noopener";
    link.style.display = "none";
    document.body.appendChild(link);
    link.click();
    link.remove();
    // Safari necesita que la URL siga viva un rato después del clic.
    setTimeout(() => URL.revokeObjectURL(url), 60_000);
}
