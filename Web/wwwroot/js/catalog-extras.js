(() => {
    const search = document.querySelector('#catalog-search');
    const box = document.querySelector('#smart-suggestions');
    if (search && box) {
        let controller;
        search.addEventListener('input', async () => {
            const q = search.value.trim();
            if (q.length < 2) { box.hidden = true; box.replaceChildren(); return; }
            controller?.abort();
            controller = new AbortController();
            try {
                const response = await fetch(`/Catalogo/Sugerencias?q=${encodeURIComponent(q)}`, { signal: controller.signal });
                if (!response.ok) return;
                const items = await response.json();
                box.replaceChildren();
                for (const item of items) {
                    const link = document.createElement('a');
                    link.href = `/Compra/Producto/${item.id}`;
                    link.innerHTML = `${item.imagen ? `<img src="${item.imagen}" alt="" />` : ''}<span><strong>${item.nombre}</strong><small>${item.marca} · ₡${Number(item.precio).toLocaleString('es-CR')}</small></span>`;
                    box.appendChild(link);
                }
                box.hidden = items.length === 0;
            } catch { /* El usuario puede seguir escribiendo. */ }
        });
        document.addEventListener('click', event => { if (!box.contains(event.target) && event.target !== search) box.hidden = true; });
    }

})();
