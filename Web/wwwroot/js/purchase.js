/* Carrito, checkout y confirmación: mejoras progresivas.
   Sin JavaScript todo sigue funcionando con los formularios normales. */
(() => {
    const reduceMotion = window.matchMedia("(prefers-reduced-motion: reduce)").matches;
    const SCROLL_KEY = "sevem-cart-scroll";

    /* ---- Carrito: cantidad con − / + que se guarda sola ---- */
    const rememberScroll = () => {
        try { sessionStorage.setItem(SCROLL_KEY, String(window.scrollY)); } catch { /* sin almacenamiento */ }
    };
    try {
        const saved = sessionStorage.getItem(SCROLL_KEY);
        if (saved !== null) {
            sessionStorage.removeItem(SCROLL_KEY);
            if (document.body.classList.contains("cart-page")) {
                window.scrollTo({ top: Number(saved) || 0, behavior: "instant" });
            }
        }
    } catch { /* sin almacenamiento */ }

    document.querySelectorAll("form[data-qty]").forEach(form => {
        const input = form.querySelector("input[name=cantidad]");
        const minus = form.querySelector("[data-step='-1']");
        const plus = form.querySelector("[data-step='1']");
        const line = form.closest(".cart-line");
        if (!(input instanceof HTMLInputElement) || !minus || !plus) return;

        const min = Number(input.min) || 1;
        const max = Number(input.max) || 20;
        let timer = 0;

        const sync = () => {
            const value = Number(input.value);
            minus.toggleAttribute("disabled", value <= min);
            plus.toggleAttribute("disabled", value >= max);
        };
        const send = () => {
            window.clearTimeout(timer);
            line?.classList.add("is-busy");
            rememberScroll();
            form.requestSubmit();
        };
        const clamp = () => {
            const value = Math.round(Number(input.value));
            input.value = String(Number.isFinite(value) ? Math.min(max, Math.max(min, value)) : min);
        };

        form.dataset.enhanced = "1";
        sync();

        form.addEventListener("click", event => {
            const button = event.target instanceof Element ? event.target.closest("[data-step]") : null;
            if (!(button instanceof HTMLElement) || button.hasAttribute("disabled")) return;
            input.value = String(Number(input.value) + Number(button.dataset.step));
            clamp();
            sync();
            window.clearTimeout(timer);
            timer = window.setTimeout(send, 550);
        });
        input.addEventListener("change", () => {
            clamp();
            sync();
            send();
        });
        form.addEventListener("submit", () => {
            clamp();
            line?.classList.add("is-busy");
        });
    });

    document.querySelectorAll(".line-remove-form").forEach(form => {
        form.addEventListener("submit", () => {
            form.closest(".cart-line")?.classList.add("is-busy");
            rememberScroll();
        });
    });

    /* ---- Checkout: el resumen del pedido empieza cerrado en móvil ---- */
    const items = document.querySelector("details.order-items");
    if (items instanceof HTMLDetailsElement && window.matchMedia("(max-width: 699px)").matches) {
        items.open = false;
    }

    /* ---- Confirmación: vencimiento en hora de Costa Rica ---- */
    document.querySelectorAll("time[data-vence]").forEach(node => {
        const date = new Date(node.getAttribute("datetime") ?? "");
        if (Number.isNaN(date.getTime())) return;
        try {
            node.textContent = new Intl.DateTimeFormat("es-CR", {
                weekday: "long", day: "numeric", month: "long", hour: "numeric", minute: "2-digit",
                timeZone: "America/Costa_Rica"
            }).format(date) + " (hora de Costa Rica)";
        } catch { /* se queda en UTC */ }
    });

    /* ---- Confirmación: copiar el enlace privado del pedido ---- */
    document.querySelectorAll("[data-copy-link]").forEach(button => {
        if (!(button instanceof HTMLButtonElement)) return;
        if (!navigator.clipboard) { button.hidden = true; return; }
        button.addEventListener("click", async () => {
            const original = button.textContent;
            try {
                await navigator.clipboard.writeText(window.location.href);
                button.textContent = "Enlace copiado";
                document.dispatchEvent(new CustomEvent("sevem:toast", { detail: { kind: "success", message: "Enlace copiado." } }));
            } catch {
                button.textContent = "No se pudo copiar";
                document.dispatchEvent(new CustomEvent("sevem:toast", { detail: { kind: "error", message: "No se pudo copiar el enlace. Copialo desde la barra de direcciones." } }));
            }
            window.setTimeout(() => { button.textContent = original; }, reduceMotion ? 1500 : 2000);
        });
    });
})();

(() => {
    /* ---- Ingreso y registro: mostrar u ocultar la contraseña ---- */
    document.querySelectorAll(".auth input[type=password]").forEach(input => {
        if (!(input instanceof HTMLInputElement) || !input.parentElement) return;
        const wrap = document.createElement("div");
        wrap.className = "pw";
        input.parentElement.insertBefore(wrap, input);
        wrap.append(input);
        const toggle = document.createElement("button");
        toggle.type = "button";
        toggle.className = "pw-toggle";
        toggle.textContent = "Mostrar";
        toggle.setAttribute("aria-pressed", "false");
        toggle.setAttribute("aria-label", "Mostrar contraseña");
        toggle.addEventListener("click", () => {
            const show = input.type === "password";
            input.type = show ? "text" : "password";
            toggle.textContent = show ? "Ocultar" : "Mostrar";
            toggle.setAttribute("aria-pressed", String(show));
            toggle.setAttribute("aria-label", show ? "Ocultar contraseña" : "Mostrar contraseña");
        });
        wrap.append(toggle);
    });
})();
