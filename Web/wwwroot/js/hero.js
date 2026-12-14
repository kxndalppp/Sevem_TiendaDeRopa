const boxes = [...document.querySelectorAll('[data-logo]')];
const still = matchMedia('(prefers-reduced-motion: reduce)').matches;
try {
    const THREE = await import('https://cdn.jsdelivr.net/npm/three@0.160.0/+esm');
    const logos = await (await fetch('/img/hero/logos.json')).json();
    for (const box of boxes) {
        const d = logos[box.dataset.logo];
        const renderer = new THREE.WebGLRenderer({ antialias: true, alpha: true });
        renderer.setPixelRatio(Math.min(devicePixelRatio, 2));
        const scene = new THREE.Scene(), camera = new THREE.PerspectiveCamera(28, 1, 1, 20000);
        const path = (p, T) => new T(p.map(([x, y]) => new THREE.Vector2(x, y)));
        const shapes = d.s.map(([outer, ...holes]) => {
            const s = path(outer, THREE.Shape);
            s.holes = holes.map(h => path(h, THREE.Path));
            return s;
        });
        const geo = new THREE.ExtrudeGeometry(shapes, { depth: d.w * .09, bevelThickness: d.w * .012, bevelSize: d.w * .004, bevelSegments: 4 });
        geo.center();
        const mesh = new THREE.Mesh(geo, [
            new THREE.MeshStandardMaterial({ color: 0x121212, roughness: .35, metalness: .3 }),
            new THREE.MeshStandardMaterial({ color: 0xbfc2c6, roughness: .25, metalness: .6 })]);
        const key = new THREE.DirectionalLight(0xffffff, 2.5); key.position.set(-1, 1, 2);
        const rim = new THREE.DirectionalLight(0xffffff, 3); rim.position.set(2, -.5, .5);
        scene.add(mesh, key, rim, new THREE.HemisphereLight(0xffffff, 0x555555, 1.5));
        box.replaceChildren(renderer.domElement);
        let px = 0, py = 0;
        const draw = t => {
            mesh.rotation.y += ((still ? -.3 : Math.sin(t / 1800) * .35) + px - mesh.rotation.y) * .08;
            mesh.rotation.x += (py - mesh.rotation.x) * .08;
            renderer.render(scene, camera);
        };
        new ResizeObserver(() => {
            const { clientWidth: w, clientHeight: h } = box;
            renderer.setSize(w, h, false);
            camera.aspect = w / h;
            const k = 2 * Math.tan(Math.PI * 14 / 180);
            camera.position.z = Math.max(d.h / k, d.w / (k * camera.aspect)) * 1.25;
            camera.updateProjectionMatrix();
            draw(performance.now());
        }).observe(box);
        addEventListener('pointermove', e => { px = (e.clientX / innerWidth - .5) * .7; py = (e.clientY / innerHeight - .5) * .35; }, { passive: true });
        renderer.setAnimationLoop(draw);
    }
} catch (e) { console.warn('Logos 3D no disponibles, se muestran en 2D', e); }
