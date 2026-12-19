(() => {
    const dialog = document.querySelector('.rs-view');
    if (!dialog) return;
    const reel = document.querySelector('.rs-reel');
    const frames = [...document.querySelectorAll('.rs-frames img')];
    if (reel && frames.length) {
        let active = 0;
        const number = value => String(value).padStart(2, '0');
        function step(delta) {
            frames[active].classList.remove('is-current');
            active = (active + delta + frames.length) % frames.length;
            frames[active].classList.add('is-current');
            reel.querySelector('span').textContent = number(active + 1) + ' / ' + number(frames.length);
        }
        reel.hidden = false;
        reel.querySelectorAll('button').forEach((button, i) =>
            button.addEventListener('click', () => step(i ? 1 : -1)));
        reel.addEventListener('keydown', e => {
            if (e.key === 'ArrowLeft') step(-1);
            if (e.key === 'ArrowRight') step(1);
        });
    }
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
    let start;
    dialog.addEventListener('touchstart', e => {
        start = e.touches.length === 1 ? e.touches[0] : null;
    }, { passive: true });
    dialog.addEventListener('touchend', e => {
        if (!start) return;
        const dx = e.changedTouches[0].clientX - start.clientX;
        const dy = e.changedTouches[0].clientY - start.clientY;
        if (Math.abs(dx) > Math.max(50, Math.abs(dy))) show(current - Math.sign(dx));
        start = null;
    });
})();

// Track the native scroll position without intercepting wheel or touch events.
(() => {
    const root = document.querySelector('main:has(.campaign)');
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
