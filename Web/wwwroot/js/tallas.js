(() => {
    const modal = document.querySelector('#guia-modal');
    if (modal?.showModal) {
        const button = document.createElement('button');
        button.type = 'button';
        button.id = 'abrir-guia';
        button.textContent = 'Guía de tallas';
        button.setAttribute('aria-haspopup', 'dialog');
        modal.append(document.querySelector('#medidas-prenda'));
        document.querySelector('#guia-prenda').replaceWith(button);
        button.onclick = () => modal.showModal();
    }
    const filters = document.querySelector('#filtro-prenda');
    if (!filters) return;
    const [size, color] = filters.querySelectorAll('select');
    const rows = document.querySelectorAll('.product-variant-option[data-talla]');
    function update() {
        let matches = 0, available = 0;
        for (const row of rows) {
            row.hidden = (size.value && size.value !== row.dataset.talla)
                || (color.value && color.value !== row.dataset.color) || false;
            if (!row.hidden) {
                matches++;
                if (Number(row.dataset.stock) > 0) available++;
            }
        }
        filters.querySelector('[role=status]').textContent = matches
            ? available + ' de ' + matches + ' con stock' : 'Esa combinación no existe.';
    }
    filters.onchange = update;
    filters.querySelector('button').onclick = () => {
        size.value = color.value = '';
        update();
        size.focus();
    };
    filters.hidden = false;
    update();
})();
