(() => {
    "use strict";
    const stack = document.getElementById("sv-toasts");
    const dialog = document.getElementById("sv-confirm");
    if (!stack || !dialog) return;

    const paths = {
        success: "M5 12l4 4L19 6",
        error: "M12 7v6m0 4h.01M3 12a9 9 0 1 0 18 0 9 9 0 1 0-18 0",
        info: "M12 11v6m0-10h.01M3 12a9 9 0 1 0 18 0 9 9 0 1 0-18 0",
        danger: "M12 9v4m0 4h.01M10.3 4a2 2 0 0 1 3.4 0l8 14a2 2 0 0 1-1.7 3H4a2 2 0 0 1-1.7-3z",
        close: "M6 6l12 12M6 18 18 6"
    };
    function icon(type) {
        const svg = document.createElementNS("http://www.w3.org/2000/svg", "svg");
        svg.setAttribute("viewBox", "0 0 24 24");
        svg.setAttribute("aria-hidden", "true");
        const path = document.createElementNS(svg.namespaceURI, "path");
        path.setAttribute("d", paths[type]);
        svg.append(path);
        return svg;
    }

    function enhance(toast) {
        const kind = toast.dataset.kind;
        const message = document.createElement("span");
        message.textContent = toast.textContent;
        const badge = document.createElement("span");
        badge.className = "sv-icon";
        badge.append(icon(kind));
        const close = document.createElement("button");
        close.type = "button";
        close.className = "sv-dismiss";
        close.setAttribute("aria-label", "Descartar aviso");
        close.append(icon("close"));
        toast.replaceChildren(badge, message, close);

        let remaining = 6000, started, timer;
        function pause() {
            if (!timer) return;
            clearTimeout(timer);
            timer = null;
            remaining -= performance.now() - started;
        }
        function resume() {
            if (kind !== "success" || timer || document.hidden || toast.matches(":hover,:focus-within")) return;
            started = performance.now();
            timer = setTimeout(dismiss, Math.max(remaining, 500));
        }
        function visibility() { document.hidden ? pause() : resume(); }
        function dismiss() {
            pause();
            document.removeEventListener("visibilitychange", visibility);
            toast.remove();
        }
        close.addEventListener("click", dismiss);
        toast.addEventListener("mouseenter", pause);
        toast.addEventListener("mouseleave", resume);
        toast.addEventListener("focusin", pause);
        toast.addEventListener("focusout", () => queueMicrotask(() => toast.isConnected && resume()));
        document.addEventListener("visibilitychange", visibility);
        resume();
    }
    function notify(text, kind = "info") {
        if (!text || [...stack.children].some(node => node.textContent === text)) return;
        const item = document.createElement("div");
        item.className = "sv-toast";
        item.dataset.kind = kind;
        item.setAttribute("role", kind === "error" ? "alert" : "status");
        stack.append(item);
        item.textContent = text;
        enhance(item);
    }
    [...stack.children].forEach(enhance);
    const error = document.querySelector(".validation-summary-errors li, .field-validation-error:not(:empty)");
    if (error) notify(error.textContent.trim(), "error");
    document.addEventListener("rageshit:toast", e => {
        const { message, kind } = e.detail || {};
        if (typeof message === "string") notify(message, ["error","success"].includes(kind) ? kind : "info");
    });

    const accept = document.getElementById("sv-accept");
    const context = document.getElementById("sv-context");
    const description = document.getElementById("sv-description");
    const money = new Intl.NumberFormat("es-CR", {style:"currency", currency:"CRC", minimumFractionDigits:0});
    async function quote(request) {
        const fields = request.form.elements;
        const shipping = fields.MetodoEntrega.value;
        const data = new URLSearchParams({
            __RequestVerificationToken: fields.__RequestVerificationToken.value,
            metodoEntrega: shipping,
            zonaId: fields.ZonaId.value || "0",
            codigoCupon: fields.CodigoCupon.value
        });
        accept.disabled = true;
        context.hidden = false;
        context.textContent = "Verificando el total…";
        try {
            const response = await fetch("/Compra/Cotizar", {
                method: "POST", body: data, signal: AbortSignal.timeout(12000)
            });
            const result = await response.json();
            if (pending !== request || !dialog.open) return;
            if (!response.ok || !Number.isFinite(result.total)) {
                dialog.close();
                notify(result.error || "Revisá los datos para calcular el total.", "error");
                return;
            }
            const lines = ["Prendas " + money.format(result.subtotal)];
            if (result.descuento > 0) lines.push("Descuento −" + money.format(result.descuento));
            lines.push(shipping === "UberFlash" ? "Envío por coordinar" : "Envío " + money.format(result.envio));
            lines.push((shipping === "UberFlash" ? "Total sin envío " : "Total ") + money.format(result.total));
            context.textContent = lines.join("\n");
            accept.disabled = false;
        } catch {
            if (pending !== request || !dialog.open) return;
            dialog.close();
            notify("No se pudo verificar el total. Volvé a intentarlo.", "error");
        }
    }
    dialog.querySelector(".sv-dismiss").append(icon("close"));
    let pending, approved;
    const busy = new WeakSet();
    document.addEventListener("submit", event => {
        const form = event.target;
        if (!form.hasAttribute("data-confirm") || approved === form || event.defaultPrevented) return;
        event.preventDefault();
        event.stopImmediatePropagation();
        if (dialog.open || busy.has(form)) return;
        const submitter = event.submitter;
        pending = { form, submitter };
        const danger = form.hasAttribute("data-danger") || form.dataset.accept === "Suspender cuenta";
        dialog.dataset.kind = danger ? "danger" : "info";
        dialog.querySelector(".sv-icon").replaceChildren(icon(danger ? "danger" : "info"));
        document.getElementById("sv-title").textContent = form.dataset.accept;
        description.textContent = form.dataset.confirm;
        const order = form.querySelector('[name="pedidoId" i]')?.value;
        const total = form.querySelector("#checkout-total, #sale-estimated-total");
        const guide = form.querySelector('[name="numeroGuia" i]')?.value.trim();
        const details = [];
        if (order && !form.dataset.confirm.includes("#" + order)) details.push("Pedido #" + order);
        if (guide) details.push("Guía " + guide);
        if (form.elements.Monto) details.push(form.elements.Tipo.value + " " + money.format(form.elements.Monto.valueAsNumber));
        if (form.elements.Stock) details.push("Stock " + form.elements.Stock.value, "Mínimo " + form.elements.StockMinimo.value);
        if (total?.id === "sale-estimated-total") details.push("Total estimado " + total.textContent);
        context.hidden = !details.length;
        context.textContent = details.join(" · ");
        accept.textContent = form.dataset.accept;
        accept.disabled = false;
        dialog.showModal();
        if (total?.id === "checkout-total") quote(pending);
    }, true);

    dialog.querySelectorAll("[data-close]").forEach(button => {
        button.addEventListener("click", () => dialog.close());
    });
    let outside = false;
    dialog.addEventListener("pointerdown", e => { outside = e.target === dialog; });
    dialog.addEventListener("click", e => {
        if (outside && e.target === dialog) dialog.close();
        outside = false;
    });
    dialog.addEventListener("close", () => {
        if (!dialog.open) pending = null;
    });
    accept.addEventListener("click", () => {
        if (!pending || !dialog.open || accept.disabled) return;
        const { form, submitter } = pending;
        pending = null;
        dialog.close();
        if (!form.isConnected || submitter?.disabled) return;
        // Repetir la validación nativa y conservar el botón que originó la acción.
        approved = form;
        try {
            form.requestSubmit(submitter || undefined);
        } finally {
            approved = null;
        }
    });
    window.addEventListener("submit", e => {
        if (approved === e.target && !e.defaultPrevented) busy.add(e.target);
    });
    window.addEventListener("pageshow", e => {
        if (!e.persisted) return;
        document.querySelectorAll("form[data-confirm]").forEach(form => busy.delete(form));
        stack.replaceChildren();
    });
})();
