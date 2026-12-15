(()=>{
    const sidebar=document.querySelector('#ap-sidebar');
    if(!sidebar){
        const field=document.querySelector('.ra-access #Password');
        if(!field)return;
        const parent=document.createElement('div');
        parent.className='ra-secret';
        field.before(parent);
        const reveal=document.createElement('button');
        reveal.type='button';reveal.className='button-link';reveal.textContent='Mostrar';
        reveal.onclick=()=>{
            field.type=field.type==='password'?'text':'password';
            reveal.textContent=field.type==='password'?'Mostrar':'Ocultar';
        };
        parent.append(field,reveal);
        return;
    }
    const current=sidebar.querySelector('[aria-current]');
    for(const group of sidebar.querySelectorAll('details')){
        const key='rage.group.'+group.dataset.group;
        try{group.open=group.contains(current)||localStorage.getItem(key)!=='closed'}catch{}
        group.addEventListener('toggle',()=>{
            try{localStorage.setItem(key,group.open?'open':'closed')}catch{}
        });
    }
    const main=document.querySelector('.admin-main main');
    if(!main)return;
    const header=document.querySelector('.admin-header');
    const descriptions={
        'Pedidos':'Filtrá por estado y fecha para localizar un pedido o revisar su entrega.',
        'Pagos y reservas':'Contrastá el comprobante con el importe del pedido antes de confirmar el pago.',
        'Preparar envíos':'Revisá la dirección y registrá la guía al despachar cada pedido.',
        'Tarifas de envío':'Actualizá el costo de entrega para cada zona.',
        'Venta presencial':'Elegí talla, color y cantidad. Revisá el total antes de descontar el stock.',
        'Cierre de caja':'Compará el efectivo contado con el esperado y revisá los movimientos del día.',
        'Inventario':'Controlá las existencias y qué prendas están visibles en la tienda.',
        'Movimientos de stock':'Consultá cuándo cambió el inventario y el motivo de cada ajuste.',
        'Portada y contenido':'Elegí una sección para editar lo que ven tus clientes.',
        'Cupones':'Definí descuentos, límites de uso y fechas de vigencia.',
        'Clientes':'Consultá compras y datos de contacto desde la ficha de cada cliente.',
        'Reseñas':'Revisá las valoraciones y decidí qué comentarios mostrar.',
        'Reporte de ventas':'Compará el ingreso por prendas y las unidades vendidas en el período.',
        'Rentabilidad':'Revisá ingresos, costos y gastos del período seleccionado.',
        'Gastos':'Registrá egresos y comprobá los importes por categoría.',
        'Auditoría':'Consultá las acciones realizadas por el equipo.',
        'Roles y permisos':'Elegí quién puede ver o modificar cada sección de la tienda.',
        'Mi seguridad':'Protegé tu acceso y guardá los códigos de recuperación en un lugar seguro.'
    };
    const title=current?.textContent.trim();
    if(header&&descriptions[title]&&current.pathname===location.pathname){
        const note=document.createElement('p');
        note.className='ra-guide';note.textContent=descriptions[title];header.append(note);
    }
    function toolbar(label){
        const bar=document.createElement('nav');
        bar.className='ra-shortcuts';bar.setAttribute('aria-label',label);
        if(main.matches('.admin-card'))main.querySelector('h1').after(bar);else main.prepend(bar);
        return bar;
    }
    if(current&&!document.body.classList.contains('db-page')&&!main.matches('.admin-card')){
        const siblings=[...current.parentNode.querySelectorAll('a')].filter(a=>a.pathname!==location.pathname);
        if(siblings.length&&!header?.querySelector('nav')){
            const bar=toolbar('Secciones relacionadas');
            for(const link of siblings){
                const copy=link.cloneNode(true);
                copy.removeAttribute('aria-current');bar.append(copy);
            }
        }
    }
    const sections=[...main.querySelectorAll(':scope > .dashboard-panel, :scope > fieldset, .ra-editor > fieldset')];
    if(sections.length>=3&&!document.body.classList.contains('db-page')){
        const jump=toolbar('Ir a una sección');
        for(const [i,section] of sections.entries()){
            const heading=section.querySelector('h2,legend');
            if(!heading)continue;
            section.id ||= 'parte-'+i;
            const a=document.createElement('a');
            a.href='#'+section.id;a.textContent=heading.textContent.trim();
            jump.append(a);
        }
    }
    const state=main.querySelector('.order-filters select[name=estado]');
    if(state){
        const bar=toolbar('Filtrar por estado');
        for(const opt of state.options){
            const b=document.createElement('button');
            b.className='button-link';b.type='button';b.textContent=opt.text;
            b.setAttribute('aria-pressed',String(opt.selected));
            b.onclick=()=>{state.value=opt.value;state.form.requestSubmit()};
            bar.append(b);
        }
    }
    for(const table of main.querySelectorAll('table')){
        if(!table.tHead||table.tHead.rows.length!==1||table.querySelector('[rowspan]'))continue;
        const labels=[...table.tHead.rows[0].cells].map(th=>th.textContent.trim());
        if(labels.length<4)continue;
        table.classList.add('ra-responsive');
        for(const row of table.tBodies[0]?.rows||[]){
            [...row.cells].forEach((cell,i)=>{
                if(cell.colSpan===1&&labels[i])cell.dataset.caption=labels[i];
            });
        }
    }
    const records=[...main.querySelectorAll('[data-queue]')];
    if(records.length){
        const bar=toolbar('Filtrar esta lista');
        const query=document.createElement('input');
        query.type='search';
        query.placeholder='Buscar en esta lista';
        query.setAttribute('aria-label',query.placeholder);
        bar.append(query);
        const count=document.createElement('output');
        const keys=['',...new Set(records.map(row=>row.dataset.queue).filter(Boolean))];
        let state='';
        const normalize=value=>value.toLowerCase().normalize('NFD').replace(/\p{M}/gu,'');
        function update(){
            const term=normalize(query.value.trim());
            let matches=0;
            for(const row of records){
                row.hidden=!!((state&&row.dataset.queue!==state)||!normalize(row.textContent).includes(term));
                if(!row.hidden)matches++;
            }
            count.textContent=matches+' de '+records.length;
            for(const b of bar.querySelectorAll('button'))b.setAttribute('aria-pressed',String(b.value===state));
        }
        for(const key of keys){
            const b=document.createElement('button');
            b.type='button';b.className='button-link';b.value=key;b.textContent=key||'Todos';
            b.onclick=()=>{state=key;update()};
            bar.append(b);
        }
        query.oninput=update;
        bar.append(count);
        update();
    }
    if(!matchMedia('(max-width:900px)').matches&&current) {
        const nav=sidebar.querySelector('nav');
        if(current.offsetTop+current.offsetHeight>nav.clientHeight)nav.scrollTop=current.offsetTop-nav.clientHeight/2;
    }
})();
