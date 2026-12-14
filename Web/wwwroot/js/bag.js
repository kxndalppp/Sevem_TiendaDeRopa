(() => {
    const bag = document.getElementById("bag");
    const link = document.querySelector(".store-nav-cart");
    if (!bag || !link) return;
    const content = document.getElementById("bag-content");
    let current;
    link.setAttribute("aria-haspopup","dialog");
    link.addEventListener("click", async e => {
        if (e.metaKey || e.ctrlKey || e.shiftKey || e.altKey) return;
        e.preventDefault();
        const request = new AbortController();
        current = request;
        content.textContent = "Consultando tu carrito…";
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
        if (e.target.closest("a") || e.clientX < bag.getBoundingClientRect().left) bag.close();
    });
})();
