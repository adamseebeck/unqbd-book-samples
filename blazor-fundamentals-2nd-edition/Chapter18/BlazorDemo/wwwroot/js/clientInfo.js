export function getClientInfo() {
    const ua = navigator.userAgent || "unknown";
    const lang = navigator.language || "en";
    const width = window.innerWidth;
    const height = window.innerHeight;
    return `UA: ${ua}\nLang: ${lang}\nViewport: ${width}×${height}`;
}
