(() => {
    const sidebar = document.getElementById("ap-sidebar");
    if (!sidebar) return;
    const drawer = document.getElementById("ap-drawer");
    const search = document.getElementById("ap-search");
    const input = search.querySelector("input");
    const results = search.querySelector("nav");
    const normalize = text => text.normalize("NFD").replace(/\p{M}/gu,"").toLowerCase().trim();
    const links = [...sidebar.querySelectorAll("nav a")].map(link => {
        const copy = link.cloneNode(true);
        results.append(copy);
        return copy;
    });
    function filter() {
        const term = normalize(input.value);
        const direct = links.some(link => normalize(link.textContent).includes(term));
        links.forEach(link => {
            const label = direct ? link.textContent : link.dataset.group + " " + link.textContent;
            link.hidden = !normalize(label).includes(term);
        });
        search.querySelector("p").hidden = links.some(link => !link.hidden);
    }
    input.addEventListener("input", filter);
    search.addEventListener("keydown", event => {
        const matches = links.filter(link => !link.hidden);
        if (!matches.length) return;
        if (event.key === "Enter" && event.target === input) {
            event.preventDefault();
            matches[0].click();
        }
        if (["ArrowDown","ArrowUp"].includes(event.key)) {
            event.preventDefault();
            const items = [input,...matches];
            const offset = event.key === "ArrowDown" ? 1 : -1;
            items[(items.indexOf(document.activeElement)+offset+items.length)%items.length].focus();
        }
    });
    function open(dialog) {
        if (!dialog || document.querySelector("dialog[open]")) return;
        if (dialog === search) {
            input.value = "";
            filter();
        }
        dialog.showModal();
        if (dialog === drawer) sidebar.querySelector('[aria-current]')?.scrollIntoView({block:"nearest"});
    }
    document.querySelectorAll("[data-ap-open]").forEach(button => {
        button.addEventListener("click", () => open(document.getElementById(button.dataset.apOpen)));
    });
    document.querySelectorAll("[data-ap-close]").forEach(button => {
        button.addEventListener("click", () => button.closest("dialog")?.close());
    });
    document.querySelectorAll("dialog.ap-dialog").forEach(dialog => {
        dialog.addEventListener("cancel", event => {
            if (dialog.dataset.saving) event.preventDefault();
        });
        dialog.addEventListener("click", e => {
            if (e.target !== dialog || dialog.dataset.saving) return;
            const box = dialog.getBoundingClientRect();
            if (e.clientX < box.left || e.clientX > box.right || e.clientY < box.top || e.clientY > box.bottom) dialog.close();
        });
    });
    window.addEventListener("keydown", e => {
        if ((e.ctrlKey || e.metaKey) && e.key.toLowerCase() === "k") {
            e.preventDefault();
            open(search);
        }
    });
    const phone = matchMedia("(max-width:900px)");
    function arrange() {
        if (phone.matches) drawer.append(sidebar);
        else {
            if (drawer.open) drawer.close();
            drawer.after(sidebar);
        }
    }
    phone.addEventListener("change", arrange);
    arrange();
    document.querySelectorAll("form[data-ap-rules]").forEach(form => {
        form.addEventListener("submit", async event => {
            event.preventDefault();
            const save = form.querySelector("[type=submit]");
            if (save.disabled) return;
            const dialog = form.closest("dialog");
            const error = form.querySelector("[role=alert]");
            const fields = form.elements;
            const number = field => field.value === "" ? null : field.valueAsNumber;
            const rules = {
                validoHasta: fields.validoHasta.value || null,
                limiteUsos: number(fields.limiteUsos),
                limitePorCliente: number(fields.limitePorCliente),
                destinatarioId: number(fields.destinatarioId),
                primeraCompra: fields.primeraCompra.checked
            };
            error.hidden = true;
            save.disabled = true;
            dialog.dataset.saving = "true";
            dialog.querySelector("[data-ap-close]").disabled = true;
            form.querySelectorAll("input").forEach(field => field.readOnly = true);
            save.textContent = "Guardando…";
            try {
                const response = await fetch(form.action, {
                    method:"POST", signal:AbortSignal.timeout(15000),
                    headers:{"Content-Type":"application/json",RequestVerificationToken:fields.__RequestVerificationToken.value},
                    body: JSON.stringify(rules)
                });
                if (response.status !== 204) throw new Error();
                const date = rules.validoHasta?.split("-").reverse().join("/");
                const summary = form.closest(".ap-promo").querySelector("div > p");
                summary.textContent = summary.textContent.split(" · ")[0] + " · " + (date ? "Válido hasta " + date : "Sin vencimiento");
                if (dialog.open) dialog.close();
                document.dispatchEvent(new CustomEvent("rageshit:toast",{detail:{kind:"success",message:"Reglas del cupón guardadas."}}));
            } catch {
                error.textContent = "No se pudo confirmar el guardado. Revisá los límites, el cliente y tu sesión.";
                error.hidden = false;
                if (!dialog.open) document.dispatchEvent(new CustomEvent("rageshit:toast",{detail:{kind:"error",message:error.textContent}}));
            } finally {
                delete dialog.dataset.saving;
                dialog.querySelector("[data-ap-close]").disabled = false;
                form.querySelectorAll("input").forEach(field => field.readOnly = false);
                save.disabled = false;
                save.textContent = "Guardar reglas";
            }
        });
    });
    document.querySelectorAll("form.order-filters").forEach(form => {
        if (form.method !== "get" || form.querySelectorAll("label").length < 2) return;
        const box = document.createElement("details");
        box.className = "ap-filters";
        const heading = document.createElement("summary");
        heading.textContent = "Buscar y filtrar";
        form.before(box);
        box.append(heading,form);
        const resize = () => box.open = !phone.matches;
        phone.addEventListener("change",resize);
        resize();
    });
    document.querySelectorAll(".admin-main table").forEach(table => {
        const labels = [...table.querySelectorAll("thead th")].map(th => th.textContent.trim());
        if (labels.length && !table.querySelector("[rowspan],[colspan]")) {
            table.classList.add("ap-responsive");
            table.querySelectorAll("tbody tr").forEach(row => {
                [...row.cells].forEach((cell,i) => cell.dataset.label = labels[i] || "");
            });
        }
        const wrap = table.parentElement;
        if (wrap.children.length === 1) {
            wrap.classList.add("ap-scroll");
            wrap.tabIndex = 0;
            wrap.setAttribute("role","region");
            wrap.setAttribute("aria-label",table.querySelector("caption")?.textContent || "Tabla de datos");
        } else {
            const container = document.createElement("div");
            container.className = "ap-scroll";
            container.tabIndex = 0;
            table.before(container);
            container.append(table);
        }
    });
})();

(() => {
    const dialog = document.getElementById("ap-cost");
    if (!dialog) return;
    const form = dialog.querySelector("form");
    const save = form.querySelector("button");
    const error = form.querySelector("[role=alert]");
    const status = document.getElementById("ap-current");
    const history = dialog.querySelector("ul");
    const prices = dialog.querySelector("[data-price-log]");
    const money = new Intl.NumberFormat("es-CR",{style:"currency",currency:"CRC"});
    const date = new Intl.DateTimeFormat("es-CR",{timeZone:"America/Costa_Rica",dateStyle:"short",timeStyle:"short"});
    let current;
    document.querySelectorAll("[data-ap-cost]").forEach(button => {
        button.addEventListener("click",async () => {
            const controller = new AbortController();
            current?.abort();
            current = controller;
            form.reset();
            form.elements.productoId.value = button.dataset.apCost;
            form.elements.costo.disabled = save.disabled = true;
            error.hidden = true;
            document.getElementById("ap-product").textContent = button.dataset.name;
            status.textContent = "Consultando costo…";
            history.replaceChildren();
            prices.replaceChildren();
            dialog.querySelectorAll("details").forEach(element => element.open = false);
            dialog.showModal();
            try {
                const response = await fetch("/Rentabilidad/Historial?productoId=" + encodeURIComponent(button.dataset.apCost),
                    {signal:AbortSignal.any([controller.signal,AbortSignal.timeout(12000)]),cache:"no-store"});
                if (!response.ok) throw new Error();
                const data = await response.json();
                if (current !== controller) return;
                status.textContent = data.costoAdquisicion === null ? "Sin costo registrado" : "Costo actual " + money.format(data.costoAdquisicion);
                form.elements.costo.value = data.costoAdquisicion ?? "";
                for (const [list,items] of [[history,data.costos],[prices,data.precios]]) {
                    for (const entry of items) {
                        const li = document.createElement("li");
                        const when = new Date(entry.fechaUtc.replace(/Z?$/, "Z"));
                        const previous = entry.anterior === null ? "" : money.format(entry.anterior) + " → ";
                        li.textContent = date.format(when) + " · " + previous + money.format(entry.nuevo);
                        list.append(li);
                    }
                    if (!list.children.length) list.textContent = "Sin cambios registrados.";
                }
                form.elements.costo.disabled = save.disabled = false;
            } catch {
                if (!controller.signal.aborted) status.textContent = "No se pudo consultar el costo. Cerrá y volvé a intentarlo.";
            }
        });
    });
    form.addEventListener("submit",async event => {
        event.preventDefault();
        if (save.disabled) return;
        const product = document.getElementById("ap-product").textContent;
        const body = new FormData(form);
        save.disabled = form.elements.costo.disabled = true;
        dialog.querySelector("[data-ap-close]").disabled = true;
        dialog.dataset.saving = "true";
        error.hidden = true;
        save.textContent = "Guardando…";
        try {
            const response = await fetch(form.action,{method:"POST",body,signal:AbortSignal.timeout(15000)});
            if (response.status !== 204) throw new Error();
            dialog.close();
            document.dispatchEvent(new CustomEvent("rageshit:toast",{detail:{kind:"success",message:"Costo guardado para " + product + "."}}));
        } catch {
            error.textContent = "No se pudo confirmar el cambio. Consultá el historial antes de reintentar.";
            error.hidden = false;
        } finally {
            delete dialog.dataset.saving;
            dialog.querySelector("[data-ap-close]").disabled = false;
            save.disabled = form.elements.costo.disabled = false;
            save.textContent = "Guardar costo";
        }
    });
})();
