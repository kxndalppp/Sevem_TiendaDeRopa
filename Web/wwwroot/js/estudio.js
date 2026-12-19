const root=document.querySelector('#studio');
const $=s=>root.querySelector(s), all=s=>[...root.querySelectorAll(s)];
const stage=$('.st-stage'), photo=$('#st-img'), track=$('.st-track'), range=$('input'), close=$('#st-close');
const orbit=$('[data-orbit]'), add=$('#st-add'), play=$('#st-play');
const sizes=all('[data-tone]'), colors=all('[data-swatch]');
const compact=matchMedia('(max-width:850px)');
function placeColors(){
    const box=$('.st-swatches');
    if(compact.matches) $('.st-buy').prepend(box);
    else $('.st-media').append(box);
}
placeColors();
compact.onchange=placeColors;
if($('h1').textContent.trim().length>8)root.classList.add('long-title');
for(const a of all('.st-more a')){
    if(a.querySelector('img').src.endsWith('/logo-rag.png')){
        a.classList.add('no-photo');
        a.append(a.title.replace(/^Rageshit /i,''));
    }
}
const reduced=matchMedia('(prefers-reduced-motion: reduce)').matches;
const sheet=document.querySelector('#studio-sheet');
const panes=[...sheet.querySelectorAll('[data-content]')];
function openPane(name){
    if(!panes.some(p=>p.dataset.content===name))return;
    for(const pane of panes)pane.hidden=pane.dataset.content!==name;
    sheet.querySelectorAll('nav button').forEach(b=>b.setAttribute('aria-pressed',b.dataset.pane===name));
    if(!sheet.open)sheet.showModal();
    sheet.querySelector('.sheet-body').scrollTop=0;
    if(name==='tallas')document.querySelector('#guia-prenda').open=true;
}
for(const link of all('a[href^="#"]')){
    link.onclick=e=>{e.preventDefault();openPane(link.hash.slice(1))};
    link.setAttribute('aria-haspopup','dialog');
}
sheet.querySelectorAll('[data-pane]').forEach(b=>b.onclick=()=>openPane(b.dataset.pane));
sheet.addEventListener('click',e=>{
    const r=sheet.getBoundingClientRect();
    if(e.target===sheet&&(e.clientX<r.left||e.clientY<r.top||e.clientX>r.right||e.clientY>r.bottom))sheet.close();
});
sheet.onclose=()=>{
    if(panes.some(p=>'#'+p.dataset.content===location.hash))
        history.replaceState(history.state,'',location.pathname+location.search);
};
window.addEventListener('hashchange',()=>openPane(location.hash.slice(1)));
openPane(location.hash.slice(1));
if(!reduced){
    const price=$('.st-buy b');
    const original=price.textContent;
    const total=Number(original.replace(/\D/g,''));
    const format=new Intl.NumberFormat('es-CR',{maximumFractionDigits:0});
    if(total>0){
        price.setAttribute('aria-label',original);
        const start=performance.now()+360;
        const duration=2100;
        function count(now){
            const progress=Math.max(0,Math.min(1,(now-start)/duration));
            const amount=Math.floor(total*(1-(1-progress)**4));
            price.textContent=progress===1?original:'₡'+format.format(amount);
            if(progress<1)requestAnimationFrame(count);
        }
        count(performance.now());
    }
}
const palette={negro:'#202024',negra:'#202024',blanco:'#eeeae4',blanca:'#eeeae4',rojo:'#b21934',roja:'#b21934',gris:'#929296',azul:'#233859',verde:'#385345',beige:'#bea88a',rosa:'#eabcca',café:'#704534',morado:'#66368e'};
// El GLB de la hoodie tiene la capucha plegada sobre la espalda.
const hoodie = root.dataset.kind === 'hoodie';
let model,canvas,angle=hoodie ? 158 : -26,selected,current,drag,playing,zoom=false;
all('button').forEach(b=>b.classList.add('button-link'));
function rotate(a){
    angle=((a+540)%360+360)%360-180;
    model?.rotate(angle);
    range.value=angle;
    const t=angle/360+.5;
    Object.assign(track.querySelector('span').style,{left:t*100+'%',top:(5+140*t*(1-t))*2+'%'});
}
function choose(b){
    selected=b;
    sizes.forEach(s=>s.setAttribute('aria-pressed',s===b));
    add.disabled=!b;
    $('#st-status').textContent=!b?'Agotado':b.textContent+' · '+
        (b.dataset.stock==='1'?'Última unidad':b.dataset.stock+' disponibles');
}
function swatch(b){
    const color=b?.dataset.swatch||'Negro';
    const tone=palette[color.toLowerCase()]||'#505055';
    if(model&&current&&b!==current){
        show();
        if(!reduced){
            model.rotate(angle);
            const previous=canvas.toDataURL();
            for(let i=0;i<5;i++){
                const strip=new Image();
                strip.src=previous;
                strip.className='st-strip';
                strip.style.clipPath='inset('+i*20+'% 0 '+(4-i)*20+'% 0)';
                stage.append(strip);
                strip.animate([{transform:'none'},{transform:'translateX('+(i%2?'-':'')+'100%)'}],
                    {delay:45*i,duration:410,easing:'ease-in-out',fill:'forwards'}).onfinish=()=>strip.remove();
            }
        }
    }
    current=b;
    model?.tint(tone);
    if(model)refreshAngles();
    if(!b)return;
    $('#st-color').textContent=color;
    colors.forEach(c=>c.setAttribute('aria-pressed',c===b));
    sizes.forEach(s=>s.hidden=s.dataset.tone!==color);
    const available=sizes.filter(s=>!s.hidden&&!s.disabled);
    choose(available.find(s=>s.textContent===selected?.textContent)||available[0]);
}
colors.forEach(b=>{
    b.style.backgroundColor=palette[b.dataset.swatch.toLowerCase()]||'#505055';
    if(!palette[b.dataset.swatch.toLowerCase()]){b.textContent=b.dataset.swatch;b.style.color='white'}
    b.onclick=()=>swatch(b);
});
sizes.forEach(b=>b.onclick=()=>choose(b));
swatch(colors[0]);
add.onclick=()=>{
    const form=document.querySelector('.variant-add-form [name=varianteId][value="'+selected.dataset.id+'"]')?.form;
    if(form){form.elements.cantidad.value=1;form.requestSubmit()}
};
function stop(){
    cancelAnimationFrame(playing);playing=0;
}
function view(expanded){
    zoom=expanded;
    root.classList.toggle('zoom',zoom);
    $('.st-right').inert=zoom;
    close.hidden=!zoom;
    track.hidden=!zoom||!photo.hidden;
    $('.st-tools').hidden=!photo.hidden||!model;
    $('#st-hint').textContent=photo.hidden?(root.dataset.model?'360°':'Modelo aproximado')+' · Arrastrá para girar':zoom?'Cerrar':'Ampliar foto';
    if(!zoom)stop();
}
function show(src){
    stop();
    if(canvas)canvas.hidden=!!src;
    photo.hidden=!src;
    if(src)photo.src=src;
    view(zoom);
}
close.onclick=()=>view(false);
document.addEventListener('keydown',e=>{if(e.key==='Escape'&&zoom)view(false)});
range.oninput=()=>{stop();rotate(+range.value)};
all('[data-photo]').forEach(b=>b.onclick=()=>show(b.dataset.photo));
photo.onclick=()=>view(!zoom);
async function present(){
    if(defer3d && !model && !orbit.hidden)await loadViewer();
    if(!model){view(true);return}
    show();view(true);
    if(reduced)return;
    const start=performance.now(),initial=angle;
    function frame(now){
        const t=Math.min(1,(now-start)/7000);
        rotate(initial+360*t);
        if(t<1)playing=requestAnimationFrame(frame);
    }
    playing=requestAnimationFrame(frame);
};
function refreshAngles(){
    for(const b of all('[data-angle]'))b.firstChild.src=model.snapshot(Number(b.dataset.angle));
    rotate(angle);
}
const defer3d = orbit && $('[data-photo]') && (compact.matches || navigator.connection?.saveData);
let loading;
function loadViewer(){
    return loading ??= initializeViewer();
}
async function initializeViewer(){
if(orbit){
    orbit.disabled=true;
    const loader=document.createElement('div');
    loader.className='st-loader';
    loader.setAttribute('role','status');
    loader.textContent='Cargando 3D…';
    stage.append(loader);
    try{
        const {garment}=await import('./prenda-3d.js?v=assets-1');
        model=await garment(root.dataset.kind,stage,c=>canvas=c,root.dataset.model);
        $('#st-light').onclick=e=>{
            const enabled=e.currentTarget.getAttribute('aria-pressed')!=='true';
            e.currentTarget.setAttribute('aria-pressed',String(enabled));
            model.light(enabled);
        };
        all('[data-turn]').forEach(button=>button.onclick=()=>{
            stop();
            const initial=angle, target=Number(button.dataset.turn);
            const delta=(target-initial+540)%360-180;
            if(reduced)return rotate(target);
            const start=performance.now();
            function turn(now){
                const t=Math.min(1,Math.max(0,(now-start)/560));
                rotate(initial+delta*t*t*(3-2*t));
                if(t<1)playing=requestAnimationFrame(turn);
            }
            playing=requestAnimationFrame(turn);
        });
        for(const deg of (hoodie ? [0,110] : [50,180])){
            const b=document.createElement('button');
            b.className='button-link';
            b.dataset.angle=deg;
            b.setAttribute('aria-label','Ver a '+deg+' grados');
            b.append(new Image());
            b.onclick=()=>{show();rotate(deg)};
            $('.st-thumbs').append(b);
        }
        swatch(current);
        rotate(angle);show();
        orbit.disabled=false;
        orbit.onclick=()=>{show();view(true)};
        canvas.onpointerdown=e=>{
            if(!e.isPrimary||e.button!==0)return;
            stop();canvas.setPointerCapture(e.pointerId);
            drag={x:e.clientX,a:angle,moved:false};
        };
        canvas.onpointermove=e=>{
            if(!drag||!e.isPrimary)return;
            const dx=e.clientX-drag.x;
            if(Math.abs(dx)>4)drag.moved=true;
            if(drag.moved)rotate(drag.a+dx*360/stage.clientWidth);
        };
        canvas.onpointerup=e=>{
            if(drag&&e.isPrimary&&!drag.moved)view(!zoom);
            drag=null;
        };
        canvas.onpointercancel=()=>drag=null;
        if(!reduced)canvas.animate([{opacity:0,transform:'scale(1.18)'},{opacity:1,transform:'none'}],{duration:800});
    }catch(error){orbit.hidden=true;console.warn('Vista 3D no disponible',error)}
    finally{loader.remove()}
}
if(!model){
    play.querySelector('span').textContent='⤢';
    play.setAttribute('aria-label','Ampliar imagen');
    $('.st-right small').textContent='Vista de producto';
    if(!$('[data-photo]')){
        play.hidden=true;
        $('.st-right small').textContent='Color';
        photo.onclick=null;
        stage.style.cursor='default';
    }
}else if(!$('[data-photo]')){
    play.querySelector('img').src=model.snapshot(hoodie ? -155 : 25);
    rotate(angle);
}
}
play.onclick=present;
if(defer3d){
    orbit.onclick=()=>loadViewer();
    $('#st-hint').textContent='Tocá 360° para girar la prenda';
}else{
    await loadViewer();
}
