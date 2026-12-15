// Escenas de la portada ligadas al scroll: texto que se revela letra por letra,
// objetos que se acercan/giran y tira de fotos. Sin librerías. Respeta movimiento reducido.
(() => {
    const scenes = [...document.querySelectorAll('[data-scene]')];
    if (!scenes.length) return;
    const reduce = matchMedia('(prefers-reduced-motion: reduce)').matches;
    const clamp = v => Math.min(1, Math.max(0, v));

    // Texto letra por letra: el texto original queda para lectores de pantalla.
    const texts = scenes.map(sc => {
        const p = sc.querySelector('[data-reveal]');
        if (!p) return null;
        const original = p.textContent.trim();
        const sr = document.createElement('span'); sr.className = 'sr'; sr.textContent = original;
        const vis = document.createElement('span'); vis.setAttribute('aria-hidden', 'true');
        const chars = [];
        original.split(' ').forEach((word, i, all) => {
            const w = document.createElement('span'); w.className = 'w';
            [...word].forEach(c => { const s = document.createElement('span'); s.className = 'ch'; s.textContent = c; w.append(s); chars.push(s); });
            vis.append(w); if (i < all.length - 1) vis.append(' ');
        });
        p.replaceChildren(sr, vis);
        return { chars, shown: -1 };
    });

    if (reduce) { texts.forEach(t => t && t.chars.forEach(c => c.classList.add('on'))); document.documentElement.classList.add('scenes-static'); return; }

    let queued = false;
    const update = () => {
        queued = false;
        const vh = innerHeight;
        scenes.forEach((sc, i) => {
            const r = sc.getBoundingClientRect();
            if (r.bottom < -vh * 0.2 || r.top > vh * 1.2) return;
            const p = clamp(-r.top / Math.max(1, r.height - vh));
            const e = clamp(p * 1.7);                   // avance rápido al inicio, queda fijo al final
            sc.style.setProperty('--p', p.toFixed(4));
            sc.style.setProperty('--e', (1 - Math.pow(1 - e, 3)).toFixed(4));
            const t = texts[i];
            if (t) {
                const n = Math.round(clamp((p - 0.06) / 0.5) * t.chars.length);
                if (n !== t.shown) { t.chars.forEach((c, k) => c.classList.toggle('on', k < n)); t.shown = n; }
            }
        });
    };
    const ask = () => { if (!queued) { queued = true; requestAnimationFrame(update); } };
    addEventListener('scroll', ask, { passive: true });
    addEventListener('resize', ask);
    update();
})();
