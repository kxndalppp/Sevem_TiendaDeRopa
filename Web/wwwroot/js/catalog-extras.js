(() => {
    const search = document.querySelector('#catalog-search');
    const box = document.querySelector('#smart-suggestions');
    if (!search || !box) return;
    let request, timer;
    function dismiss() {
        clearTimeout(timer);
        request?.abort();
        box.hidden = true;
        box.replaceChildren();
    }
    search.addEventListener('input', () => {
        dismiss();
        const q = search.value.trim();
        if (q.length < 2) return;
        timer = setTimeout(async () => {
            const controller = request = new AbortController();
            try {
                const response = await fetch('/Catalogo/Sugerencias?q=' + encodeURIComponent(q), {signal:controller.signal});
                if (!response.ok) return;
                const items = await response.json();
                if (controller.signal.aborted) return;
                for (const item of items) {
                    const link = document.createElement('a');
                    link.href = '/Compra/Producto/' + encodeURIComponent(item.id);
                    if (item.imagen) {
                        const image = new Image();
                        image.src = item.imagen;
                        image.alt = '';
                        link.append(image);
                    }
                    const text = document.createElement('span');
                    const title = document.createElement('strong');
                    title.textContent = item.nombre;
                    const info = document.createElement('small');
                    info.textContent = item.marca + ' · ₡' + Number(item.precio).toLocaleString('es-CR');
                    text.append(title,info);
                    link.append(text);
                    box.append(link);
                }
                box.hidden = !box.childElementCount;
            } catch { /* La búsqueda normal sigue disponible. */ }
        }, 200);
    });
    document.addEventListener('keydown', event => {
        if (event.key === 'Escape' && !box.hidden) { dismiss(); search.focus(); }
    });
    for (const type of ['click','focusin']) document.addEventListener(type, event => {
        if (!box.contains(event.target) && event.target !== search) dismiss();
    });
})();
