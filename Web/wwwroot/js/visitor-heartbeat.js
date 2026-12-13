async function sendVisitorHeartbeat() {
    if (document.visibilityState !== "visible") {
        return;
    }

    try {
        await fetch("/_activity/ping", {
            method: "GET",
            credentials: "same-origin",
            cache: "no-store"
        });
    } catch (error) {
        console.warn("No se pudo actualizar la actividad de la visita.", error);
    }
}

window.setInterval(sendVisitorHeartbeat, 60_000);
document.addEventListener("visibilitychange", sendVisitorHeartbeat);
