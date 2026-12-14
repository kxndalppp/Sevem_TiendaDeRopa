(() => {
    const main = document.querySelector('main');
    if (main instanceof HTMLElement && !main.id) main.id = 'main-content';

    let themeMeta = document.querySelector('meta[name="theme-color"]');
    if (!(themeMeta instanceof HTMLMetaElement)) {
        themeMeta = document.createElement('meta');
        themeMeta.name = 'theme-color';
        document.head.append(themeMeta);
    }

    document.querySelectorAll('.catalog-product-image img, .related-products img, .product-thumbnails img, .store-banner img').forEach(image => {
        if (image instanceof HTMLImageElement) {
            image.loading = 'lazy';
            image.decoding = 'async';
        }
    });

    const themeKey = 'rageshit-store-theme';
    const storedTheme = localStorage.getItem(themeKey);
    const prefersDark = window.matchMedia?.('(prefers-color-scheme: dark)').matches ?? false;
    const initialTheme = storedTheme === 'dark' || (!storedTheme && prefersDark) ? 'dark' : 'light';

    document.body.dataset.theme = initialTheme;

    const updateThemeButton = () => {
        const dark = document.body.dataset.theme === 'dark';
        const themeMeta = document.querySelector('meta[name="theme-color"]');
        if (themeMeta instanceof HTMLMetaElement) themeMeta.content = dark ? '#211C1B' : '#F3EFEA';
        document.querySelectorAll('[data-theme-toggle]').forEach(button => {
            button.textContent = dark ? 'Modo claro' : 'Modo oscuro';
            button.setAttribute('aria-label', dark ? 'Activar modo claro' : 'Activar modo oscuro');
            button.setAttribute('aria-pressed', String(dark));
        });
    };

    document.querySelectorAll('[data-theme-toggle]').forEach(button => {
        button.addEventListener('click', () => {
            document.body.dataset.theme = document.body.dataset.theme === 'dark' ? 'light' : 'dark';
            localStorage.setItem(themeKey, document.body.dataset.theme);
            updateThemeButton();
        });
    });
    updateThemeButton();

    const faqSearch = document.querySelector('#faq-search');
    if (faqSearch instanceof HTMLInputElement) {
        const items = [...document.querySelectorAll('[data-faq-item]')];
        const empty = document.querySelector('#faq-no-results');
        faqSearch.addEventListener('input', () => {
            const query = faqSearch.value.trim().toLocaleLowerCase();
            let visible = 0;
            items.forEach(item => {
                const matches = item.textContent?.toLocaleLowerCase().includes(query) ?? false;
                item.hidden = !matches;
                if (matches) visible++;
            });
            if (empty instanceof HTMLElement) empty.hidden = visible !== 0;
        });
    }

    document.querySelectorAll('.catalog-pagination a').forEach(link => {
        link.addEventListener('click', () => {
            const grids = [...document.querySelectorAll('.brand-collection .catalog-grid')];
            if (grids.length === 0) {
                const grid = document.querySelector('.catalog-grid');
                if (grid) grids.push(grid);
            }
            grids.forEach(grid => {
                if (!(grid instanceof HTMLElement)) return;
                grid.setAttribute('aria-busy', 'true');
                const skeleton = document.createElement('div');
                skeleton.className = 'catalog-loading-skeleton';
                skeleton.setAttribute('role', 'status');
                skeleton.setAttribute('aria-label', 'Cargando productos');
                for (let index = 0; index < 6; index++) {
                    const card = document.createElement('span');
                    card.className = 'catalog-skeleton-card';
                    skeleton.append(card);
                }
                grid.append(skeleton);
            });
        });
    });

    const reducedMotion = window.matchMedia('(prefers-reduced-motion: reduce)').matches;
    if (!reducedMotion && 'IntersectionObserver' in window) {
        const revealTargets = document.querySelectorAll('.brand-feature, .home-selections, .bestsellers-section, .brand-collection, .purchase-card');
        const revealObserver = new IntersectionObserver(entries => {
            entries.forEach(entry => {
                if (!entry.isIntersecting) return;
                entry.target.removeAttribute('data-reveal-pending');
                entry.target.setAttribute('data-revealed', 'true');
                revealObserver.unobserve(entry.target);
            });
        }, { threshold: 0.08, rootMargin: '0px 0px -24px 0px' });
        revealTargets.forEach(target => {
            target.setAttribute('data-reveal-pending', '');
            revealObserver.observe(target);
        });
    }

    const mobileNavToggle = document.querySelector('[data-mobile-nav-toggle]');
    const mobileNavLinks = document.querySelector('[data-mobile-nav-links]');
    if (mobileNavToggle instanceof HTMLButtonElement && mobileNavLinks instanceof HTMLElement) {
        document.querySelector('[data-storefront-nav]')?.classList.add('mobile-nav-ready');
        const setMobileNavOpen = open => {
            mobileNavToggle.setAttribute('aria-expanded', String(open));
            document.querySelector('[data-storefront-nav]')?.classList.toggle('is-open', open);
        };
        mobileNavToggle.addEventListener('click', () => {
            setMobileNavOpen(mobileNavToggle.getAttribute('aria-expanded') !== 'true');
        });
        mobileNavLinks.addEventListener('click', event => {
            if (event.target instanceof Element && event.target.closest('a')) setMobileNavOpen(false);
        });
        document.addEventListener('keydown', event => {
            if (event.key === 'Escape') setMobileNavOpen(false);
        });
        window.matchMedia('(min-width: 761px)').addEventListener('change', event => {
            if (event.matches) setMobileNavOpen(false);
        });
    }

    document.querySelectorAll('img').forEach(image => {
        if (!(image instanceof HTMLImageElement)) return;
        image.addEventListener('error', () => {
            if (image.hasAttribute('data-image-fallback-applied')) return;
            image.setAttribute('data-image-fallback-applied', 'true');
            const container = image.closest('.catalog-product-image, .product-gallery, .brand-page-header, .store-banner');
            if (container instanceof HTMLElement) {
                container.classList.add('image-fallback');
                image.hidden = true;
            }
        }, { once: true });
    });

    document.querySelectorAll('form').forEach(form => {
        form.addEventListener('submit', event => {
            if (form.method === 'dialog' || form.matches("[data-qty],.line-remove-form")) return;
            if (!form.checkValidity()) return;
            const submit = event.submitter ?? form.querySelector('[type="submit"]');
            if (!(submit instanceof HTMLButtonElement) || submit.disabled || submit.id === "checkout-submit" || submit.name) return;
            submit.disabled = true;
            submit.dataset.loadingLabel = submit.textContent?.trim() || 'Guardar';
            submit.classList.add('is-loading');
            submit.setAttribute('aria-busy', 'true');
            submit.textContent = 'Procesando…';
        });
    });

    window.addEventListener("pageshow", event => {
        if (!event.persisted) return;
        document.querySelectorAll("button[data-loading-label]").forEach(button => {
            button.textContent = button.dataset.loadingLabel;
            button.removeAttribute("aria-busy");
            button.classList.remove("is-loading");
            button.disabled = false;
        });
    });
})();

// Filtros del catálogo plegados hasta que se pidan
(() => {
    const box = document.querySelector('.catalog-search-controls');
    if (!box) return;
    const active = [...new URLSearchParams(location.search)].some(([k, v]) => v && v !== 'False' && !['q', 'orden', 'pagina', 'marca'].includes(k));
    const btn = Object.assign(document.createElement('button'), { type: 'button', className: 'filters-btn', textContent: 'Filtros' });
    const set = open => { box.classList.toggle('filters-off', !open); btn.setAttribute('aria-expanded', String(open)); };
    btn.addEventListener('click', () => set(box.classList.contains('filters-off')));
    box.querySelector('[type="submit"]').before(btn);
    set(active);
})();
