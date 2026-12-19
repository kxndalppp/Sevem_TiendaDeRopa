(() => {
    const modal = document.querySelector('#quick-look');
    if (!modal?.showModal) return;
    const body = modal.querySelector('.qr-body');
    let request;
    modal.addEventListener('close', () => {
        request?.abort();
        body.replaceChildren();
    });
    modal.addEventListener('click', event => {
        const thumb = event.target.closest('.qr-thumbs button');
        if (!thumb) return;
        body.querySelector('.qr-photo > img').src = thumb.querySelector('img').src;
        for (const btn of thumb.parentElement.children)
            btn.setAttribute('aria-pressed', String(btn === thumb));
    });
    for (const link of document.querySelectorAll('a[data-preview]')) {
        const button = link;
        button.setAttribute('role','button');
        button.classList.add('qr-open');
        button.title = 'Vista rápida';
        button.setAttribute('aria-haspopup', 'dialog');
        button.setAttribute('aria-label', 'Vista rápida · ' + (link.closest('article')?.querySelector('h3')?.textContent || link.querySelector('img')?.alt || 'prenda'));
        button.onkeydown = e => { if (e.key === ' ') { e.preventDefault(); button.click(); } };
        button.onclick = async event => {
            if (event.ctrlKey || event.metaKey || event.shiftKey || event.altKey) return;
            event.preventDefault();
            const controller = request = new AbortController();
            body.replaceChildren(document.querySelector('#rs-loading')?.content.cloneNode(true) ?? 'Consultando disponibilidad…');
            modal.showModal();
            modal.scrollTop = 0;
            const timeout = setTimeout(() => controller.abort(), 10000);
            try {
                const res = await fetch('/Compra/VistaRapida/' + encodeURIComponent(link.dataset.preview),
                    { signal: controller.signal, redirect: 'error', cache: 'no-store' });
                if (!res.ok) throw new Error();
                const html = await res.text();
                if (modal.open && controller === request) body.innerHTML = html;
            } catch {
                if (!modal.open || controller !== request) return;
                const fallback = document.createElement('a');
                fallback.href = link.href;
                fallback.textContent = 'Ver ficha completa';
                body.replaceChildren('No pudimos cargar la prenda. ', fallback);
            } finally { clearTimeout(timeout); }
        };
    }
})();
