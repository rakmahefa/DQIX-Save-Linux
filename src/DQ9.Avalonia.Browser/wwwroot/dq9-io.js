// File I/O for the browser head of the DQ9 save editor.
// A page cannot write back to a picked file, so opening returns the bytes and
// saving hands the bytes back to the user as a download.
// Bytes cross the .NET boundary as base64 to avoid typed-array marshalling.

const toBase64 = (bytes) => {
    let binary = "";
    const chunk = 0x8000; // keep String.fromCharCode below its argument limit
    for (let i = 0; i < bytes.length; i += chunk) {
        binary += String.fromCharCode.apply(null, bytes.subarray(i, i + chunk));
    }
    return btoa(binary);
};

const fromBase64 = (text) => {
    const binary = atob(text);
    const bytes = new Uint8Array(binary.length);
    for (let i = 0; i < binary.length; i++) {
        bytes[i] = binary.charCodeAt(i);
    }
    return bytes;
};

// Resolves to JSON {"name": "...", "base64": "..."} or null when cancelled.
export function pickSaveFile() {
    return new Promise((resolve) => {
        const input = document.createElement("input");
        input.type = "file";
        input.accept = ".sav,.SAV,.bin,.dat,application/octet-stream";
        input.style.display = "none";
        document.body.appendChild(input);

        let settled = false;
        const finish = (value) => {
            if (settled) return;
            settled = true;
            input.remove();
            resolve(value);
        };

        input.addEventListener("change", async () => {
            const file = input.files && input.files[0];
            if (!file) {
                finish(null);
                return;
            }
            const bytes = new Uint8Array(await file.arrayBuffer());
            finish(JSON.stringify({ name: file.name, base64: toBase64(bytes) }));
        });
        // Fired by modern browsers when the picker is dismissed.
        input.addEventListener("cancel", () => finish(null));

        input.click();
    });
}

// Offers the edited bytes to the browser's download flow.
export function downloadSaveFile(name, base64) {
    const bytes = fromBase64(base64);
    const blob = new Blob([bytes], { type: "application/octet-stream" });
    const url = URL.createObjectURL(blob);

    const anchor = document.createElement("a");
    anchor.href = url;
    anchor.download = name || "dq9-save-editor.sav";
    document.body.appendChild(anchor);
    anchor.click();
    anchor.remove();

    // Keep the URL alive long enough for slow downloads to start.
    setTimeout(() => URL.revokeObjectURL(url), 30000);
    return true;
}
