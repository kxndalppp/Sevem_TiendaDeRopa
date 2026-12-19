(() => {
    const motion = matchMedia('(prefers-reduced-motion: no-preference)');
    const desktop = matchMedia('(hover: hover) and (pointer: fine) and (forced-colors: none)');
    const tag = document.createElement('span');
    tag.className = 'rs-pointer-hint';
    tag.setAttribute('aria-hidden','true');
    tag.hidden = true;
    document.body.append(tag);

    const hide = () => tag.hidden = true;
    window.addEventListener('blur', hide);
    window.addEventListener('pointerdown', hide);
    window.addEventListener('scroll', hide, { passive:true, capture:true });
    document.addEventListener('pointerout', e => { if (!e.relatedTarget) hide(); });
    document.addEventListener('pointermove', e => {
        if (!desktop.matches || !motion.matches || e.pointerType !== 'mouse' || e.buttons) return hide();
        const target = e.target.closest('.rs-slide,.rs-looks button,.logo3d canvas,.st-stage canvas');
        if (!target || document.querySelector('dialog[open]')) return hide();
        const label = target.matches('canvas') ? 'Girar' : target.matches('.rs-slide') ? 'Ver prenda' : 'Ampliar';
        if (tag.textContent !== label) tag.textContent = label;
        tag.hidden = false;
        const x = e.clientX + (innerWidth - e.clientX > 134 ? 23 : -116);
        const y = e.clientY + (innerHeight - e.clientY > 65 ? 22 : -44);
        tag.style.transform = 'translate3d('+x+'px,'+y+'px,0)';
    }, {passive:true});

    const progress = document.createElement('div');
    progress.className = 'rs-progress';
    progress.hidden = true;
    progress.setAttribute('role','status');
    progress.setAttribute('aria-label','Cargando página');
    document.body.append(progress);
    let delay, timeout;
    function reset(){
        clearTimeout(delay);
        clearTimeout(timeout);
        progress.hidden = true;
        hide();
        document.querySelectorAll('.catalog-loading-skeleton').forEach(el=>{
            el.parentElement.removeAttribute('aria-busy');
            el.remove();
        });
    }
    function begin(){
        clearTimeout(delay);
        clearTimeout(timeout);
        delay = setTimeout(()=>progress.hidden=false,160);
        timeout = setTimeout(reset,15000);
    }
    window.addEventListener('pageshow',reset);
    window.addEventListener('pagehide',reset);
    window.addEventListener('submit',e=>{
        if(!e.defaultPrevented && e.target.method !== 'dialog' && !e.target.target) begin();
    });
    window.addEventListener('click',e=>{
        const link=e.target.closest('a[href]');
        if(!link || e.defaultPrevented || e.button || e.metaKey || e.ctrlKey || e.shiftKey || e.altKey ||
           link.target || link.hasAttribute('download') || link.origin !== location.origin) return;
        if(link.pathname !== location.pathname || link.search !== location.search) begin();
    });
    for(const img of document.querySelectorAll('.rs-slide img,.rs-looks img,.store-banner img')){
        if(img.complete)continue;
        const box=img.parentElement;
        box.classList.add('rs-wait-image');
        const finish=()=>box.classList.remove('rs-wait-image');
        img.addEventListener('load',finish,{once:true});
        img.addEventListener('error',finish,{once:true});
    }
    document.addEventListener('click',e=>{
        if(!motion.matches)return;
        const button=e.target.closest('.rs-heart .favorite-toggle,.st-options button,[data-swatch],.rs-reel button,.bag-qty button,.qty-box button');
        if(!button || button.disabled)return;
        const target=button.querySelector('svg') || button;
        target.animate([{scale:1},{scale:.88,offset:.25},{scale:1.08,offset:.62},{scale:1}],{duration:290,easing:'ease-out'});
    },true);
})();
