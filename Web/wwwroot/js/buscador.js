for(const form of document.querySelectorAll('.rs-lookup')){
    const pill=form.querySelector('.rs-pill');
    const query=form.elements.q;
    const toggle=form.querySelector('.rs-switch');
    const go=form.querySelector('.rs-go');
    const refine=form.querySelector('.rs-refine');
    const fold=form.querySelector('.rs-fold');
    function expand(open){
        pill.classList.toggle('expanded',open);
        toggle.setAttribute('aria-expanded',String(open));
        toggle.setAttribute('aria-label',open?'Cerrar búsqueda':'Abrir búsqueda');
        go.hidden=!open||!query.value.trim();
    }
    function filters(open){
        fold.inert=!open;
        refine.setAttribute('aria-expanded',String(open));
    }
    expand(!!query.value);
    toggle.onclick=()=>{
        const open=!pill.classList.contains('expanded');
        if(!open){
            query.value='';
            query.dispatchEvent(new Event('input'));
        }
        expand(open);
        if(open)query.focus({preventScroll:true});
    };
    query.addEventListener('input',()=>go.hidden=!query.value.trim());
    refine.onclick=()=>filters(fold.inert);
    form.addEventListener('keydown',event=>{
        if(event.key!=='Escape')return;
        if(!fold.inert){filters(false);refine.focus()}
        else if(pill.classList.contains('expanded')&&!query.value){expand(false);toggle.focus()}
    });
    form.addEventListener('invalid',()=>filters(true),true);
    form.addEventListener('formdata',({formData})=>{
        for(const [name,value] of [...formData])if(!value.trim())formData.delete(name);
    });
}
