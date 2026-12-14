(() => {
    const show = message => document.dispatchEvent(new CustomEvent("rageshit:toast",{detail:{kind:"success",message}}));
    const key = "rageshit.panel.saved";
    try {
        const note = sessionStorage.getItem(key);
        sessionStorage.removeItem(key);
        if (note) window.addEventListener("load", () => show(note), {once:true});
    } catch { /* La vista actualizada sigue disponible sin almacenamiento. */ }

    document.querySelectorAll("form[data-factor],form[data-admin-save]").forEach(form => {
        form.addEventListener("submit",async event => {
            event.preventDefault();
            const button = form.querySelector("button[type=submit]");
            if (button.disabled) return;
            const label = button.textContent;
            const error = form.querySelector("[role=alert]");
            const dialog = form.closest("dialog");
            const data = new FormData(form);
            form.querySelectorAll("select[data-permission]").forEach(field => {
                if (field.value) data.append(field.value,field.dataset.permission);
            });
            const stage = form.dataset.factor;
            const close = dialog?.querySelector("[data-ap-close]");
            if (dialog) { dialog.dataset.saving = "true"; close.disabled = true; }
            error.hidden = true;
            button.disabled = true;
            button.textContent = "Procesando…";
            try {
                const result = await fetch(form.action,{method:"POST",body:data,redirect:"error",cache:"no-store"});
                if (!result.ok) {
                    const text = result.headers.get("content-type")?.startsWith("text/plain") ? await result.text() : "";
                    error.textContent = result.status===429 ? "Esperá unos minutos antes de volver a intentar." :
                        text || (stage ? "Verificá tu contraseña y el código si corresponde." : "Revisá los datos, tus permisos y la sesión.");
                    error.hidden = false;
                    return;
                }
                if (stage==="start") {
                    const {clave} = await result.json();
                    form.hidden = true;
                    document.getElementById("ap-key").textContent = clave;
                    const confirm = document.querySelector('[data-factor="confirm"]');
                    confirm.hidden = false;
                    confirm.elements.codigo.focus();
                } else if (stage==="confirm") {
                    const {codigosRecuperacion} = await result.json();
                    document.getElementById("ap-key").textContent = "";
                    document.getElementById("ap-security").hidden = true;
                    const recovery = document.getElementById("ap-recovery");
                    recovery.querySelector("pre").textContent = codigosRecuperacion.join("\n");
                    recovery.hidden = false;
                    recovery.scrollIntoView();
                } else if (stage==="disable") {
                    location.replace("/Admin/Login");
                } else {
                    try { sessionStorage.setItem(key,form.dataset.adminSave); } catch { show(form.dataset.adminSave); }
                    location.replace(location.href);
                }
            } catch {
                error.textContent = "No se pudo confirmar el resultado. Revisá la sesión y el estado antes de reintentar.";
                error.hidden = false;
            } finally {
                if (stage) form.reset();
                if (dialog) { delete dialog.dataset.saving; close.disabled = false; }
                button.disabled = false;
                button.textContent = label;
            }
        });
    });
    if (document.getElementById("ap-security")) {
        window.addEventListener("pagehide", () => {
            document.getElementById("ap-recovery").replaceChildren();
            document.getElementById("ap-security").replaceChildren();
        });
        window.addEventListener("pageshow",event=>{if(event.persisted) location.reload();});
    }
})();
