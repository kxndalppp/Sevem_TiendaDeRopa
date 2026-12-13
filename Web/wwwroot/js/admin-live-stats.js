const liveStatsUrl = "/Admin/LiveStats";
const visitorCount = document.getElementById("active-visitors-count");
const cartCount = document.getElementById("active-carts-count");
const refreshedAt = document.getElementById("live-stats-updated");

async function refreshLiveStats() {
    try {
        const response = await fetch(liveStatsUrl, {
            credentials: "same-origin",
            cache: "no-store"
        });
        if (!response.ok) {
            throw new Error(`No se pudieron actualizar las métricas (${response.status}).`);
        }
        const stats = await response.json();
        visitorCount.textContent = stats.visitors;
        cartCount.textContent = stats.carts;
        refreshedAt.textContent = `Actualizado ${new Date(stats.updatedAt).toLocaleTimeString("es-CR", { hour: "2-digit", minute: "2-digit" })}`;
    } catch (error) {
        console.error("Error actualizando el panel en vivo.", error);
        refreshedAt.textContent = "No se pudo actualizar";
    }
}

window.setInterval(refreshLiveStats, 300_000);
