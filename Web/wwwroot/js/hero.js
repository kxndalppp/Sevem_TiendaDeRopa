// Logos 3D de la portada (three.js, extruidos desde logos.json: contornos vectoriales de los logos).
// Se arman pieza por pieza cuando termina la intro; después aparece el menú.
const root = document.documentElement;
const boxes = [...document.querySelectorAll('[data-logo]')];
const reduce = matchMedia('(prefers-reduced-motion: reduce)').matches && new URLSearchParams(location.search).get('intro') !== 'full';
const showMenu = () => root.classList.remove('menu-wait');
const showLogos = () => root.classList.remove('logos-wait');

// Espera a que termine la intro (si hay una corriendo).
const introDone = new Promise(res => {
    if (!root.classList.contains('intro-on')) return res({ skipped: false, noIntro: true });
    addEventListener('rageshit:intro-end', e => res(e.detail || {}), { once: true });
});

const clamp01 = v => Math.min(1, Math.max(0, v));
const easeOut = u => 1 - Math.pow(1 - u, 4);
const easeBack = u => { const c = 1.4; return 1 + (c + 1) * Math.pow(u - 1, 3) + c * Math.pow(u - 1, 2); };

try {
    const THREE = await import('/lib/three-0.160.0/three.module.min.js');
    const logos = await (await fetch('/img/hero/logos.json')).json();

    // Entorno de estudio (cajas de luz) para que el cromo y el brillo se vean bien sin imágenes externas.
    const studio = renderer => {
        const env = new THREE.Scene();
        env.background = new THREE.Color(0x0b0b0c);
        const panel = (w, h, x, y, z, power) => {
            const m = new THREE.Mesh(new THREE.PlaneGeometry(w, h), new THREE.MeshBasicMaterial({ color: new THREE.Color().setScalar(power), side: THREE.DoubleSide }));
            m.position.set(x, y, z); m.lookAt(0, 0, 0); env.add(m);
        };
        panel(14, 5, 0, 9, 4, 9);      // softbox superior
        panel(3, 12, -9, 1, 3, 6);     // tira izquierda
        panel(3, 12, 9, 0, 2, 5);      // tira derecha
        panel(10, 2, 0, -8, 5, 2.2);   // rebote inferior
        panel(12, 7, 0, 2, -9, 1.2);   // contraluz suave
        const pm = new THREE.PMREMGenerator(renderer);
        const tex = pm.fromScene(env, 0.03).texture;
        pm.dispose();
        return tex;
    };

    const items = [];
    for (const box of boxes) {
        const d = logos[box.dataset.logo];
        const renderer = new THREE.WebGLRenderer({ antialias: true, alpha: true, powerPreference: 'high-performance' });
        renderer.setPixelRatio(Math.min(devicePixelRatio, matchMedia('(pointer:coarse)').matches ? 1.5 : 2));
        renderer.toneMapping = THREE.ACESFilmicToneMapping;
        renderer.toneMappingExposure = 1.05;
        const scene = new THREE.Scene();
        scene.environment = studio(renderer);
        const camera = new THREE.PerspectiveCamera(28, 1, 1, 20000);

        const depth = d.w * 0.075;
        const face = new THREE.MeshPhysicalMaterial({ color: 0x0b0b0c, roughness: 0.32, metalness: 0.05, clearcoat: 1, clearcoatRoughness: 0.12, envMapIntensity: 1.1 });
        const edge = new THREE.MeshStandardMaterial({ color: 0xd7dade, roughness: 0.16, metalness: 1, envMapIntensity: 1.5 });

        const group = new THREE.Group();
        const pieces = d.s.map(([outer, ...holes], i) => {
            const v2 = p => new THREE.Vector2(p[0] - d.w / 2, p[1] - d.h / 2);
            const shape = new THREE.Shape(outer.map(v2));
            shape.holes = holes.map(h => new THREE.Path(h.map(v2)));
            const geo = new THREE.ExtrudeGeometry(shape, {
                depth, curveSegments: 1, steps: 1,
                bevelEnabled: true, bevelThickness: d.w * 0.011, bevelSize: d.w * 0.0065, bevelSegments: 3
            });
            geo.translate(0, 0, -depth / 2);
            const mesh = new THREE.Mesh(geo, [face, edge]);
            // Estado de partida pseudoaleatorio pero estable (siempre igual en cada carga).
            const r = n => { const x = Math.sin((i + 1) * 91.7 + n * 17.3) * 43758.5453; return x - Math.floor(x) - 0.5; };
            const from = { x: r(1) * d.w * 1.4, y: r(2) * d.h * 1.6, z: -d.w * (0.7 + Math.abs(r(3))), rx: r(4) * 4, ry: r(5) * 5, rz: r(6) * 3 };
            group.add(mesh);
            return { mesh, from, delay: i / Math.max(1, d.s.length - 1) };
        });
        // El giro manual se aplica al conjunto, sin cambiar el armado de las piezas.
        const pivot = new THREE.Group();
        pivot.add(group);
        scene.add(pivot);

        const key = new THREE.DirectionalLight(0xffffff, 1.6); key.position.set(-1, 1.2, 2);
        const rim = new THREE.DirectionalLight(0xffffff, 2.2); rim.position.set(2, -0.4, 0.8);
        scene.add(key, rim);

        box.replaceChildren(renderer.domElement);
        renderer.domElement.style.opacity = '1';

        const it = { box, renderer, scene, camera, group, pieces, d, visible: true, px: 0, py: 0 };
        const canvas = renderer.domElement;
        const axis = new THREE.Vector3(), turn = new THREE.Quaternion();
        const identity = new THREE.Quaternion();
        let pointer = null, speed = 0, previous = 0, lastTap = null, resetting = false;
        const rotate = angle => pivot.quaternion.premultiply(turn.setFromAxisAngle(axis, angle)).normalize();
        const reset = () => {
            speed = 0;
            resetting = true;
            lastTap = null;
        };
        canvas.addEventListener('pointerdown', e => {
            if (!e.isPrimary || e.button !== 0 || pointer) return;
            canvas.setPointerCapture(e.pointerId);
            pointer = { id: e.pointerId, x: e.clientX, y: e.clientY, time: e.timeStamp, moved: false };
            speed = 0;
            resetting = false;
            canvas.classList.add('dragging');
        });
        canvas.addEventListener('pointermove', e => {
            if (pointer?.id !== e.pointerId) return;
            const dx = e.clientX - pointer.x, dy = e.clientY - pointer.y;
            const distance = Math.hypot(dx, dy);
            if (!distance || (!pointer.moved && distance < 4)) return;
            const angle = distance * Math.PI * 2 / (Math.min(canvas.clientWidth, canvas.clientHeight) * .85);
            axis.set(dy, dx, 0).normalize();
            rotate(angle);
            speed = Math.min(12, angle * 1000 / Math.max(8, e.timeStamp - pointer.time));
            Object.assign(pointer, { x: e.clientX, y: e.clientY, time: e.timeStamp, moved: true });
            lastTap = null;
        });
        const release = e => {
            if (pointer?.id !== e.pointerId) return;
            if (e.type !== 'pointerup' || reduce || e.timeStamp - pointer.time > 90) speed = 0;
            if (e.type === 'pointerup' && !pointer.moved) {
                if (lastTap && e.timeStamp - lastTap.time < 350 &&
                    Math.hypot(lastTap.x - e.clientX, lastTap.y - e.clientY) < 30) reset();
                else lastTap = { x: e.clientX, y: e.clientY, time: e.timeStamp };
            }
            pointer = null;
            canvas.classList.remove('dragging');
        };
        for (const type of ['pointerup','pointercancel','lostpointercapture']) canvas.addEventListener(type, release);
        it.spin = now => {
            const dt = Math.min(.05, (now - previous) / 1000);
            previous = now;
            if (pointer) return;
            if (resetting) {
                pivot.quaternion.slerp(identity, reduce ? 1 : 1 - Math.exp(-12 * dt));
                if (pivot.quaternion.angleTo(identity) < .001) {
                    pivot.quaternion.identity();
                    resetting = false;
                }
            } else if (speed > .01) {
                rotate(speed * dt);
                speed *= Math.exp(-3.6 * dt);
            }
        };
        it.dragging = () => pointer !== null;
        canvas.title = 'Arrastrá para girar · Doble toque para volver al inicio';
        it.fit = () => {
            const { clientWidth: w, clientHeight: h } = box;
            if (!w || !h) return;
            renderer.setSize(w, h, false);
            camera.aspect = w / h;
            const k = 2 * Math.tan(Math.PI * 14 / 180);
            camera.position.z = Math.max(d.h / k, d.w / (k * camera.aspect)) * 1.28;
            camera.updateProjectionMatrix();
        };
        new ResizeObserver(it.fit).observe(box);
        new IntersectionObserver(([e]) => {
            it.visible = e.isIntersecting;
            if (it.visible) schedule();
        }).observe(box);
        items.push(it);
    }

    // Estado inicial: todo oculto hasta que termine la intro.
    const setPieces = (it, t) => {
        const DUR = 1100, SPREAD = 900;
        let last = 0;
        for (const p of it.pieces) {
            const u = clamp01((t - p.delay * SPREAD) / DUR);
            const e = easeOut(u), s = easeBack(u);
            const k = 1 - e;
            p.mesh.visible = u > 0;
            p.mesh.position.set(p.from.x * k, p.from.y * k, p.from.z * k);
            p.mesh.rotation.set(p.from.rx * k, p.from.ry * k, p.from.rz * k);
            p.mesh.scale.setScalar(Math.max(0.0001, 0.15 + 0.85 * s));
            last = Math.max(last, u);
        }
        return last >= 1 && t >= SPREAD;
    };
    addEventListener('pointermove', e => {
        if (e.pointerType !== 'mouse' || e.buttons || reduce) return;
        for (const it of items) { it.px = (e.clientX / innerWidth - 0.5) * 0.7; it.py = (e.clientY / innerHeight - 0.5) * 0.35; }
    }, { passive: true });

    let t0 = null, shown = false, pending = false;
    function schedule() {
        if (pending || document.hidden || t0 === null || !items.some(it => it.visible)) return;
        pending = true;
        requestAnimationFrame(frame);
    }
    document.addEventListener('visibilitychange', schedule);
    const frame = now => {
        pending = false;
        for (const it of items) {
            if (!it.visible) continue;
            const t = reduce ? 1e9 : now - t0;
            const done = setPieces(it, t);
            const sway = reduce ? -0.3 : Math.sin(now / 1800) * 0.35 * (done ? 1 : 0.4);
            const sp = reduce ? 0 : Math.min(1, scrollY / innerHeight);   // al bajar, los logos giran y se acercan
            it.group.scale.setScalar(1 + sp * 0.22);
            it.spin(now);
            if (reduce) {
                it.group.rotation.set(0, sway, 0);
            } else if (!it.dragging()) {
                it.group.rotation.y += ((done ? sway : 0) + it.px + sp * Math.PI * 0.9 - it.group.rotation.y) * 0.08;
                it.group.rotation.x += (it.py - it.group.rotation.x) * 0.08;
            }
            it.renderer.render(it.scene, it.camera);
            if (done && !shown) { shown = true; setTimeout(showMenu, 250); }
        }
        schedule();
    };
    items.forEach(it => { it.fit(); setPieces(it, 0); it.renderer.render(it.scene, it.camera); });
    showLogos();

    const info = await introDone;
    // Pestaña oculta o intro saltada: se arma igual, sin esperar.
    t0 = performance.now() - (info.skipped ? 250 : 0);
    schedule();
    if (reduce) showMenu();
    window.__heroReady = true;
} catch (e) {
    console.warn('Logos 3D no disponibles, se muestran en 2D', e);
    showLogos();
    showMenu();
}
