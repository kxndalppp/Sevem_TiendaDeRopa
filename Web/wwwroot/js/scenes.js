(() => {
    const dialog = document.querySelector('.rs-view');
    if (!dialog) return;
    const photos = [...document.querySelectorAll('.rs-looks img')];
    let current = 0;
    function show(index) {
        current = (index + photos.length) % photos.length;
        const photo = photos[current];
        const preview = dialog.querySelector('img');
        preview.src = photo.src;
        preview.alt = photo.alt;
        dialog.querySelector('span').textContent = (current + 1) + ' / ' + photos.length + ' · ' + photo.alt;
        if (!dialog.open) dialog.showModal();
    }
    photos.forEach((photo, i) => photo.parentElement.addEventListener('click', () => show(i)));
    dialog.querySelectorAll('div button').forEach((button, i) =>
        button.addEventListener('click', () => show(current + (i ? 1 : -1))));
    dialog.addEventListener('keydown', e => {
        if (e.key === 'ArrowLeft') show(current - 1);
        if (e.key === 'ArrowRight') show(current + 1);
    });
    dialog.addEventListener('click', e => {
        if (e.target === dialog) dialog.close();
    });
})();

// Track the native scroll position without intercepting wheel or touch events.
(() => {
    const root = document.querySelector('.campaign');
    if (!root) return;
    const motion = matchMedia('(prefers-reduced-motion: no-preference)');
    const targets = [...root.querySelectorAll('.stage,.rs-paper header,.rs-looks,.rs-archive,.rs-post')];
    const ease = value => {
        const t = Math.max(0, Math.min(1, value));
        return t * t * (3 - 2 * t);
    };
    let pending = false;
    function update() {
        pending = false;
        if (!motion.matches) return;
        const h = window.innerHeight;
        const rects = targets.map(el => el.getBoundingClientRect());
        targets.forEach((el, index) => {
            const {top, bottom, height} = rects[index];
            const distance = Math.min(h * .58, height * .72 + 100);
            const enter = ease(1 - (h - top) / distance);
            const out = ease((Math.min(height, h) - bottom) / Math.min(height, h));
            el.style.setProperty('--enter', enter.toFixed(4));
            el.style.setProperty('--out', out.toFixed(4));
            if (el.classList.contains('rs-post')) {
                el.style.setProperty('--lift', ease(1.25 - (h - top) / distance).toFixed(4));
            }
        });
    }
    function schedule() {
        if (pending || !motion.matches) return;
        pending = true;
        requestAnimationFrame(update);
    }
    window.addEventListener('scroll', schedule, {passive:true});
    window.addEventListener('resize', schedule);
    window.addEventListener('pageshow', schedule);
    motion.addEventListener('change', schedule);
    new ResizeObserver(schedule).observe(root);
    update();
})();
