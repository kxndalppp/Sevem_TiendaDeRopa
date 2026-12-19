// Intro de la portada. Usa la Web Animations API (no depende de animaciones CSS).
// Secuencia: 1) franjas azul-blanca-roja-blanca-azul (1:1:2:1:1) se arman una por una
//            2) la franja roja se expande en diagonal hasta cubrir todo con el fondo de la portada
//            3) se emite "rageshit:intro-end": hero.js forma los logos 3D y luego muestra el menú.
// Saltar: clic, toque o cualquier tecla. Movimiento reducido: fundido suave.
// Para probar la versión completa con animaciones del sistema desactivadas: /?intro=full
(() => {
    const root = document.documentElement;
    const el = document.getElementById('intro');
    if (!el || !root.classList.contains('intro-on')) return;

    const q = new URLSearchParams(location.search);
    const reduce = matchMedia('(prefers-reduced-motion: reduce)').matches && q.get('intro') !== 'full';
    const flag = el.querySelector('.flag');
    const stripes = [...flag.children];
    const waves = [...el.querySelectorAll('.wave b')];
    const EASE = 'cubic-bezier(.77,0,.175,1)';
    const live = [];
    let ended = false, leaving = false;

    const play = (node, frames, opts) => {
        const a = node.animate(frames, { fill: 'both', ...opts });
        live.push(a);
        return a.finished;
    };
    const wait = ms => new Promise(r => setTimeout(r, ms));

    const finish = skipped => {
        if (ended) return;
        ended = true;
        live.forEach(a => a.cancel());
        removeEventListener('keydown', skip, true);
        removeEventListener('pointerdown', skip, true);
        root.classList.remove('intro-on', 'menu-wait');
        try { sessionStorage.setItem('rageshit-intro', '1'); } catch { }
        dispatchEvent(new CustomEvent('rageshit:intro-end', { detail: { skipped: !!skipped } }));
    };

    function skip(e) {
        if (ended || leaving) return;
        if (e.type === 'keydown' && ['Tab', 'Shift', 'Control', 'Alt', 'Meta'].includes(e.key)) return;
        leaving = true;
        live.forEach(a => a.pause());
        el.animate([{ opacity: 1 }, { opacity: 0 }], { duration: 220, fill: 'both' }).finished
            .then(() => finish(true), () => finish(true));
    }
    addEventListener('keydown', skip, true);
    addEventListener('pointerdown', skip, true);

    async function full() {
        // 1) Entrada: cinco franjas, una por una, a pantalla completa.
        await wait(50);
        const arrivals = stripes.map((s, i) =>
            wait(i * 75).then(() => play(s, [{ transform: 'scaleX(0)' }, { transform: 'scaleX(1)' }], { duration: 380, easing: EASE })));
        await Promise.all(arrivals);
        await wait(100);
        if (ended || leaving) return;

        // 2) Transición: la franja roja (1/3 del alto) crece girando hasta cubrir todo.
        const H = innerHeight, D = Math.hypot(innerWidth, H) * 2.4;
        const s0 = (H / 3) / D;
        waves.forEach(w => { w.style.width = w.style.height = D + 'px'; w.style.margin = `${-D / 2}px 0 0 ${-D / 2}px`; });
        const grow = (w, delay) => play(w, [
            { transform: `rotate(0deg) scaleY(${s0})` },
            { transform: 'rotate(-16deg) scaleY(1)' }
        ], { duration: 600, delay, easing: 'cubic-bezier(.7,0,.2,1)' });
        await Promise.all([grow(waves[0], 0), grow(waves[1], 90)]);
        if (ended || leaving) return;

        // 3) Salida: se entrega la escena a los logos 3D.
        finish(false);
    }

    async function soft() {
        stripes.forEach(s => { s.style.transform = 'none'; });
        await play(flag, [{ opacity: 0 }, { opacity: 1 }], { duration: 350, easing: 'ease-out' });
        await wait(700);
        if (ended || leaving) return;
        await play(el, [{ opacity: 1 }, { opacity: 0 }], { duration: 500, easing: 'ease-in-out' });
        finish(false);
    }

    (reduce ? soft : full)().catch(() => finish(true));
})();
