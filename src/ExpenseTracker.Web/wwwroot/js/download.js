// Saves bytes the app already has as a file with this name. The file cannot be a plain link to the API: an error
// would then open as a page of JSON instead of a message on the list.
export function downloadFile(name, bytes) {
    const url = URL.createObjectURL(new Blob([bytes], { type: "text/csv;charset=utf-8" }));
    const link = document.createElement("a");
    link.href = url;
    link.download = name;
    link.click();
    // Not at once: the browser may not have started reading the URL yet.
    setTimeout(() => URL.revokeObjectURL(url), 1000);
}
