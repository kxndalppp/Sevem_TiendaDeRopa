(() => {
    document.querySelectorAll('.catalog-product-image img, .related-products img, .product-thumbnails img, .store-banner img').forEach(image => {
        if (image instanceof HTMLImageElement) {
            image.loading = 'lazy';
            image.decoding = 'async';
        }
    });

    const themeKey = 'sevem-store-theme';
    const storedTheme = localStorage.getItem(themeKey);
    const prefersDark = window.matchMedia?.('(prefers-color-scheme: dark)').matches ?? false;
    const initialTheme = storedTheme === 'dark' || (!storedTheme && prefersDark) ? 'dark' : 'light';

    document.body.dataset.theme = initialTheme;

    const updateThemeButton = () => {
        const dark = document.body.dataset.theme === 'dark';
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

    document.querySelectorAll('.store-toast').forEach(toast => {
        window.setTimeout(() => toast.remove(), 5000);
    });
})();
