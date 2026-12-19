/* Carrito, checkout y confirmación: mejoras progresivas.
   Sin JavaScript todo sigue funcionando con los formularios normales. */
(() => {
    const reduceMotion = window.matchMedia("(prefers-reduced-motion: reduce)").matches;
    const cart = document.querySelector(".cart-page main.flow");
    const toast = (message, kind="success") => document.dispatchEvent(new CustomEvent("rageshit:toast",{detail:{kind,message}}));
    const enhance = () => cart?.querySelectorAll("[data-qty]").forEach(form => {
        const field = form.elements.cantidad;
        form.dataset.enhanced = "1";
        form.querySelector('[data-step="-1"]').disabled = Number(field.value)<=Number(field.min);
        form.querySelector('[data-step="1"]').disabled = Number(field.value)>=Number(field.max);
    });
    enhance();
    cart?.addEventListener("click", e => {
        const button = e.target.closest("[data-step]");
        if (!button || button.disabled) return;
        const field = button.form.elements.cantidad;
        field.value = Math.max(+field.min, Math.min(+field.max,Number(field.value)+Number(button.dataset.step)));
        button.form.requestSubmit();
    });
    cart?.addEventListener("change",e=>{
        if (e.target.name==="cantidad") e.target.form.requestSubmit();
    });
    cart?.addEventListener("submit", async e => {
        const form=e.target;
        if (!form.matches("[data-qty],.line-remove-form")) return;
        e.preventDefault();
        if (cart.inert) return;
        const field=form.elements.cantidad;
        const data=new FormData(form);
        const active = document.activeElement;
        const step=active?.dataset.step;
        cart.inert=true;
        cart.setAttribute("aria-busy","true");
        try {
            const response=await fetch(form.action,{method:"POST",body:data,headers:{"X-Carrito":"parcial"},redirect:"manual",signal:AbortSignal.timeout(12000)});
            if (response.type==="opaqueredirect" || response.status===404) {
                location.reload();
                return;
            }
            if (!response.ok) throw new Error();
            const fragment=document.createElement("template");
            fragment.innerHTML=await response.text();
            if (!fragment.content.querySelector(".flow-head")) throw new Error();
            cart.replaceChildren(fragment.content);
            enhance();
            cart.inert=false;
            const input=field && document.getElementById(field.id);
            const target = step && input?.form.querySelector('[data-step="' + step + '"]');
            if (target && !target.disabled) target.focus({preventScroll:true});
            else if (input) input.focus({preventScroll:true});
            else cart.querySelector("a")?.focus({preventScroll:true});
            toast(field ? "Cantidad actualizada." : "Prenda quitada del carrito.");
        } catch {
            if(field) field.value=field.defaultValue;
            toast("No se pudo verificar el carrito. Recargá la página antes de continuar.","error");
        } finally {
            cart.inert=false;
            cart.removeAttribute("aria-busy");
        }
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
                document.dispatchEvent(new CustomEvent("rageshit:toast", { detail: { kind: "success", message: "Enlace copiado." } }));
            } catch {
                button.textContent = "No se pudo copiar";
                document.dispatchEvent(new CustomEvent("rageshit:toast", { detail: { kind: "error", message: "No se pudo copiar el enlace. Copialo desde la barra de direcciones." } }));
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
(() => {
    const clock = document.querySelector("[data-deadline]");
    if (!clock) return;
    const end = Date.parse(clock.dataset.deadline);
    const server = Date.parse(clock.dataset.server);
    if (!Number.isFinite(end-server)) return;
    const offset = server-Date.now();
    function draw() {
        const seconds = Math.max(0,Math.ceil((end-Date.now()-offset)/1000));
        clock.hidden = false;
        clock.dataset.urgent = String(seconds<=300);
        if (!seconds) {
            const title = document.querySelector(".order-confirmation h1"); if (title) title.textContent = "Reserva vencida";
            clock.textContent = "Terminó la reserva. No transfirás dinero. Revisá el estado del pedido.";
            clock.parentElement.querySelectorAll(".pay-instructions").forEach(node=>node.remove());
            return;
        }
        clock.textContent = "Tiempo de reserva · " + String(Math.floor(seconds/60)).padStart(2,"0") + ":" + String(seconds%60).padStart(2,"0");
        setTimeout(draw,1000);
    }
    draw();
    document.querySelectorAll("[data-copy-value]").forEach(button=>{
        button.addEventListener("click",async()=>{
            try {
                await navigator.clipboard.writeText(button.dataset.copyValue);
                document.dispatchEvent(new CustomEvent("rageshit:toast",{detail:{kind:"success",message:"Copiado al portapapeles."}}));
            } catch {
                document.dispatchEvent(new CustomEvent("rageshit:toast",{detail:{kind:"error",message:"Copialo manualmente desde el botón."}}));
            }
        });
    });
})();
(() => {
    const review = document.querySelector('.delivery-review');
    if (!review) return;
    const method = document.getElementById('MetodoEntrega');
    const zone = document.getElementById('ZonaId');
    function refresh() {
        const detail = method.value === 'Correos' && Number(zone?.value) > 0
            ? ' · ' + zone.selectedOptions[0].textContent.trim() : '';
        review.querySelector('p').textContent = method.selectedOptions[0].textContent + detail;
    }
    review.querySelector('button').onclick = () => {
        method.focus({preventScroll:true});
        method.scrollIntoView({block:'center'});
    };
    method.form.addEventListener('change', refresh);
    window.addEventListener('pageshow',refresh);
    refresh();
    review.hidden = false;
})();
