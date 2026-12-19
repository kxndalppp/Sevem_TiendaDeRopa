(() => {
    const bag = document.getElementById("bag");
    const link = document.querySelector(".store-nav-cart");
    if (!bag || !link) return;
    const content = document.getElementById("bag-content");
    let current;
    let saving = false;
    document.addEventListener("submit", async event => {
        const form = event.target;
        if (!form.matches(".bag-qty,.variant-add-form,#quick-look .qr-info form")) return;
        event.preventDefault();
        if (saving) return;
        saving = true;
        current?.abort();
        const submit = event.submitter;
        const action = submit?.getAttribute("formaction") || form.action;
        const data = new FormData(form, submit || undefined);
        const line = form.closest("[data-line]")?.dataset.line;
        const index = [...form.querySelectorAll("button")].indexOf(submit);
        const trigger = submit || document.querySelector('#st-add');
        trigger?.setAttribute('aria-busy','true');
        content.inert = true;
        content.setAttribute("aria-busy","true");
        try {
            const result = await fetch(action, {
                method:"POST", body:data, headers:{"X-Carrito":"bolsa"},
                redirect:"manual", signal:AbortSignal.timeout(12000)
            });
            if (result.type === "opaqueredirect") {
                location.assign(link.href);
                return;
            }
            if (!result.ok) throw new Error();
            const html = await result.text();
            form.closest("#quick-look")?.close();
            content.innerHTML = html;
            content.inert = false;
            if (!line && !bag.open) bag.showModal();
            if (!line) {
                const message = document.createElement("p");
                message.className = "rs-bag-success";
                message.textContent = "Prenda agregada al carrito";
                content.prepend(message);
                bag.scrollTop = 0;
            }
            if (line && bag.open) {
                const buttons = content.querySelectorAll('[data-line="'+line+'"] button');
                const target = buttons[index]?.disabled ? [...buttons].find(b=>!b.disabled) : buttons[index];
                (target || bag.querySelector(".bag-head button")).focus({preventScroll:true});
            }
        } catch {
            location.assign(link.href);
        } finally {
            saving = false;
            trigger?.removeAttribute("aria-busy");
            content.inert = false;
            content.removeAttribute("aria-busy");
        }
    }, true);
    link.setAttribute("aria-haspopup","dialog");
    link.addEventListener("click", async e => {
        if (e.metaKey || e.ctrlKey || e.shiftKey || e.altKey) return;
        e.preventDefault();
        if (saving) return;
        const request = new AbortController();
        current = request;
        content.replaceChildren(document.querySelector('#rs-loading')?.content.cloneNode(true) ?? "Consultando tu carrito…");
        bag.showModal();
        try {
            const res = await fetch("/Compra/ResumenCarrito",{cache:"no-store",redirect:"error",signal:AbortSignal.any([request.signal,AbortSignal.timeout(10000)])});
            if (!res.ok) throw new Error();
            const html = await res.text();
            if (!request.signal.aborted) content.innerHTML = html;
        } catch {
            if (!request.signal.aborted) location.assign(link.href);
        }
    });
    bag.addEventListener("close",() => current?.abort());
    bag.querySelector("button").addEventListener("click",()=>bag.close());
    bag.addEventListener("click",e=>{
        if (e.target.closest("a") || (e.target===bag && e.clientX < bag.getBoundingClientRect().left)) bag.close();
    });
})();
