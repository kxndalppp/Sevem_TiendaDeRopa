(() => {
    const refresh = document.getElementById("ap-refresh");
    if (!refresh) return;
    const status = document.getElementById("live-stats-updated");
    const time = new Intl.DateTimeFormat("es-CR", {hour:"2-digit",minute:"2-digit",timeZone:"America/Costa_Rica"});
    async function update(manual) {
        if (refresh.disabled || document.hidden) return;
        refresh.disabled = true;
        refresh.textContent = "Actualizando…";
        try {
            const response = await fetch("/Admin/LiveStats",{cache:"no-store",signal:AbortSignal.timeout(12000)});
            if (!response.ok || response.redirected) throw new Error();
            const stats = await response.json();
            document.getElementById("active-visitors-count").textContent = stats.visitors;
            document.getElementById("active-carts-count").textContent = stats.carts;
            status.textContent = "Visitantes y carritos · " + time.format(new Date(stats.updatedAt)) + " CR";
            status.parentElement.removeAttribute("data-stale");
            if (manual) toast("success","Visitantes y carritos actualizados.");
        } catch {
            status.parentElement.setAttribute("data-stale","");
            status.textContent = "Actividad sin actualizar";
            if (manual) toast("error","No se pudo actualizar la actividad. Revisá tu conexión o sesión.");
        } finally {
            refresh.disabled = false;
            refresh.textContent = "Actualizar actividad";
        }
    }
    function toast(kind,message) {
        document.dispatchEvent(new CustomEvent("rageshit:toast",{detail:{kind,message}}));
    }
    refresh.addEventListener("click", () => update(true));
    window.setInterval(() => update(false),300000);
})();
