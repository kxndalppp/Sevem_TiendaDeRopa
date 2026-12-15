(()=>{
    const nav=document.getElementById('rs-nav');
    if(!nav)return;
    const mobile=matchMedia('(max-width:900px)');
    const menu=nav.querySelector('#rn-menu'), find=nav.querySelector('#rn-find');
    const pill=nav.querySelector('#rn-pill'), frame=nav.querySelector('#rn-frame');
    const tabs=[...nav.querySelectorAll('.rn-trigger')];
    const panel=b=>document.getElementById(b.getAttribute('aria-controls'));
    let current=null,timer;
    function position(){
        if(!current)return;
        const box=panel(current);
        if(mobile.matches&&current!==find)return;
        frame.style.width=box.offsetWidth+'px';
        frame.style.height=box.offsetHeight+'px';
        if(current!==find){
            pill.style.left=current.offsetLeft+'px';
            pill.style.width=current.offsetWidth+'px';
        }
    }
    function show(next){
        clearTimeout(timer);
        if(current===next)return;
        const last=current;
        if(last){
            panel(last).inert=true;
            last.setAttribute('aria-expanded','false');
        }
        current=next;
        const floating=next&&(!mobile.matches||next===find);
        nav.classList.toggle('rn-open',!!floating);
        pill.style.opacity=next&&next!==find?'1':'0';
        if(!next)return;
        const box=panel(next);
        box.style.setProperty('--slide',last?(tabs.indexOf(next)>tabs.indexOf(last)?'18px':'-18px'):'0px');
        next.setAttribute('aria-expanded','true');
        box.inert=false;
        position();
        if(!last&&floating){
            frame.getAnimations().filter(a=>['width','height'].includes(a.transitionProperty)).forEach(a=>a.finish());
        }
    }
    function close(){
        show(null);
        menu.setAttribute('aria-expanded','false');
    }
    menu.onclick=()=>{
        const open=menu.getAttribute('aria-expanded')==='true';
        close();
        if(!open)menu.setAttribute('aria-expanded','true');
    };
    for(const b of tabs){
        b.onpointerenter=e=>{
            if(!mobile.matches&&e.pointerType==='mouse')show(b);
        };
        b.onclick=e=>{
            if(current===b&&(mobile.matches||!e.detail||e.pointerType!=='mouse'))show(null);
            else show(b);
        };
        b.onkeydown=e=>{
            if(e.key==='ArrowDown'){
                e.preventDefault();show(b);panel(b).querySelector('a')?.focus();
            }
            if(['ArrowLeft','ArrowRight'].includes(e.key)){
                e.preventDefault();
                const next=tabs[(tabs.indexOf(b)+(e.key==='ArrowLeft'?-1:1)+tabs.length)%tabs.length];
                next.focus();show(next);
            }
        };
    }
    find.onclick=()=>{
        const open=current===find;
        close();
        if(!open){show(find);panel(find).querySelector('input').focus()}
    };
    nav.addEventListener('pointerleave',e=>{
        if(e.pointerType==='mouse'&&!mobile.matches&&current!==find)timer=setTimeout(close,160);
    });
    nav.addEventListener('pointerenter',()=>clearTimeout(timer));
    for(const link of nav.querySelectorAll('.rn-new,.rn-tools,.rn-brand')){
        link.addEventListener('pointerenter',e=>{
            if(!mobile.matches&&e.pointerType==='mouse'&&current!==find)close();
        });
    }
    nav.addEventListener('click',e=>{if(e.target.closest('a'))close()});
    document.addEventListener('pointerdown',e=>{if(!nav.contains(e.target))close()});
    document.addEventListener('focusin',e=>{
        if(!nav.contains(e.target))close();
        else if(current&&e.target!==current&&!panel(current).contains(e.target)&&e.target!==menu)show(null);
    });
    document.addEventListener('keydown',e=>{
        if(e.key!=='Escape')return;
        const back=current||(menu.getAttribute('aria-expanded')==='true'?menu:null);
        if(!back)return;
        if(mobile.matches&&current&&current!==find)show(null);
        else close();
        back.focus();
    });
    mobile.addEventListener('change',close);
    window.addEventListener('resize',position);
    window.addEventListener('pageshow',close);
    document.fonts.ready.then(position);
})();
