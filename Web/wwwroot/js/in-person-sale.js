(() => {
    const form = document.getElementById('in-person-sale-form');
    const lines = document.getElementById('sale-lines');
    const template = document.getElementById('sale-line-template');
    const addButton = document.getElementById('add-sale-line');
    const total = document.getElementById('sale-estimated-total');
    if (!form || !lines || !template || !addButton || !total) return;

    const formatCurrency = amount => new Intl.NumberFormat('es-CR', {
        style: 'currency', currency: 'CRC', minimumFractionDigits: 0, maximumFractionDigits: 2
    }).format(amount);

    const updateTotal = () => {
        let amount = 0;
        lines.querySelectorAll('.sale-line').forEach(line => {
            const option = line.querySelector('.sale-variant')?.selectedOptions[0];
            const quantity = Number.parseInt(line.querySelector('.sale-quantity')?.value ?? '0', 10);
            const price = Number.parseFloat(option?.dataset.price ?? '0');
            if (Number.isFinite(price) && Number.isFinite(quantity) && quantity > 0) amount += price * quantity;
        });
        total.textContent = formatCurrency(amount);
    };

    const updateNames = () => {
        lines.querySelectorAll('.sale-line').forEach((line, index) => {
            const select = line.querySelector('.sale-variant');
            const quantity = line.querySelector('.sale-quantity');
            const selectId = `Items_${index}__VarianteId`;
            const quantityId = `Items_${index}__Cantidad`;
            select.id = selectId;
            select.name = `Items[${index}].VarianteId`;
            select.previousElementSibling.htmlFor = selectId;
            quantity.id = quantityId;
            quantity.name = `Items[${index}].Cantidad`;
            quantity.previousElementSibling.htmlFor = quantityId;
            line.querySelector('.remove-sale-line').disabled = lines.children.length === 1;
        });
        addButton.disabled = lines.children.length >= 30;
    };

    addButton.addEventListener('click', () => {
        if (lines.children.length >= 30) return;
        lines.append(template.content.cloneNode(true));
        updateNames();
        updateTotal();
    });

    lines.addEventListener('click', event => {
        const button = event.target.closest('.remove-sale-line');
        if (!button || lines.children.length === 1) return;
        button.closest('.sale-line').remove();
        updateNames();
        updateTotal();
    });

    lines.addEventListener('input', updateTotal);
    lines.addEventListener('change', updateTotal);
    const scanner = document.getElementById('ap-scan');
    scanner?.addEventListener('submit', event => {
        event.preventDefault();
        const input = scanner.querySelector('input');
        const code = input.value.trim().toUpperCase();
        const variant = /^SV[0-9]{10}$/.test(code) ? String(Number(code.slice(2))) : null;
        const option = [...template.content.querySelectorAll('option')].find(o => o.value === variant);
        const announce = (kind,message) => {
            scanner.querySelector('small').textContent = message;
            document.dispatchEvent(new CustomEvent('rageshit:toast',{detail:{kind,message}}));
            input.value = '';
            input.focus();
        };
        if (!option) return announce('error','Código desconocido o variante sin existencias.');
        const rows = [...lines.querySelectorAll('.sale-line')];
        const selected = rows.filter(row => row.querySelector('select').value === variant);
        const units = selected.reduce((sum,row) => sum + Number(row.querySelector('.sale-quantity').value),0);
        if (units >= Math.min(100,Number(option.dataset.stock))) return announce('error','Llegaste al límite disponible de esa variante.');
        let row = selected[0] || rows.find(item => !item.querySelector('select').value);
        if (!row) {
            if (addButton.disabled) return announce('error','La venta ya tiene 30 líneas.');
            addButton.click();
            row = lines.lastElementChild;
        }
        const quantity = row.querySelector('.sale-quantity');
        quantity.value = selected.length ? Number(quantity.value) + 1 : 1;
        row.querySelector('select').value = variant;
        updateTotal();
        announce('success',code + ' · ' + (units + 1) + ' en la venta.');
    });
    updateNames();
    updateTotal();
})();
