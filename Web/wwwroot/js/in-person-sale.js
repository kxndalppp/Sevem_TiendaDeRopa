(() => {
    const form = document.getElementById('in-person-sale-form');
    const lines = document.getElementById('sale-lines');
    const template = document.getElementById('sale-line-template');
    const addButton = document.getElementById('add-sale-line');
    const total = document.getElementById('sale-estimated-total');
    if (!form || !lines || !template || !addButton || !total) return;

    const formatCurrency = amount => new Intl.NumberFormat('es-CR', {
        style: 'currency', currency: 'CRC', maximumFractionDigits: 0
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
    updateNames();
    updateTotal();
})();
