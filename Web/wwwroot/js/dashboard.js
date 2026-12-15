(()=>{
    const host=document.getElementById('db-graph');
    if(!host)return;
    const points=JSON.parse(host.dataset.points);
    const output=document.getElementById('db-value');
    const switches=document.querySelectorAll('[data-chart]');
    const legend=document.querySelector('.db-key');
    const format=new Intl.NumberFormat('es-CR',{maximumFractionDigits:0});
    let mode='total',index=points.length-1;
    const svg=document.createElementNS('http://www.w3.org/2000/svg','svg');
    svg.setAttribute('aria-hidden','true');
    const input=document.createElement('input');
    input.type='range';input.min=0;input.max=index;input.value=index;
    input.setAttribute('aria-label','Día del gráfico');
    host.append(svg,input);
    function draw(){
        const width=host.clientWidth,height=190,left=width<400?48:62;
        if(width<=left)return;
        const gap=(width-left-12)/points.length;
        const x=i=>left+(i+.5)*gap;
        const money=mode==='total';
        const peak=Math.max(...points.map(p=>money?Math.max(p.total,p.antes):p.cantidad));
        const maximum=Math.max(1,peak);
        const steps=money?4:Math.min(4,maximum);
        const ceiling=Math.ceil(maximum/steps)*steps;
        const y=value=>height-10-(height-22)*value/ceiling;
        const short=new Intl.NumberFormat('es-CR',{notation:'compact',maximumFractionDigits:1});
        const line=key=>points.map((p,i)=>(i?'L':'M')+x(i)+' '+y(p[key])).join(' ');
        svg.setAttribute('viewBox','0 0 '+width+' 216');
        svg.innerHTML='<defs><linearGradient id="db-fade" x2="0" y2="1"><stop stop-color="#ff5141" stop-opacity=".4"/><stop offset="1" stop-color="#ff5141" stop-opacity=".02"/></linearGradient></defs>';
        function shape(tag,attrs,label){
            const el=document.createElementNS(svg.namespaceURI,tag);
            for(const [k,v] of Object.entries(attrs))el.setAttribute(k,v);
            if(label)el.textContent=label;
            svg.append(el);return el;
        }
        for(let i=0;i<=steps;i++){
            const v=ceiling*i/steps;
            shape('path',{d:'M'+left+' '+y(v)+'H'+(width-8),stroke:'#303034'});
            if(peak||!v)shape('text',{x:0,y:y(v)+4},(money?'₡':'')+short.format(v));
        }
        if(money){
            shape('path',{d:line('total')+' V180 H'+x(0)+'Z',fill:'url(#db-fade)'});
            shape('path',{d:line('antes'),fill:'none',stroke:'#b7b7b7','stroke-dasharray':'5 4','stroke-width':2});
            shape('path',{d:line('total'),fill:'none',stroke:'#ff382b','stroke-width':2.5});
        }
        if(!peak)shape('text',{x:(width+left)/2,y:85,'text-anchor':'middle'},'Sin compras registradas');
        const ticks=Math.min(points.length,Math.max(2,Math.floor((width-left)/76)));
        points.forEach((p,i)=>{
            if(!money&&p.cantidad)shape('rect',{x:x(i)-gap*.33,y:y(p.cantidad),width:gap*.66,height:180-y(p.cantidad),rx:Math.min(6,gap*.25),fill:'#f4f4f4'});
        });
        for(let i=0;i<ticks;i++){
            const j=Math.round(i*(points.length-1)/(ticks-1));
            shape('text',{x:x(j),y:205,'text-anchor':i===ticks-1?'end':i?'middle':'start'},points[j].dia);
        }
        const cursor=shape('line',{y1:10,y2:180,stroke:'#aaa','stroke-dasharray':'2 4'});
        const dot=shape('circle',{r:5,fill:money?'#ff382b':'#f4f4f4',stroke:'#fff'});
        function select(i){
            index=i;
            const p=points[i];
            cursor.setAttribute('x1',x(i));cursor.setAttribute('x2',x(i));
            dot.setAttribute('cx',x(i));dot.setAttribute('cy',y(p[mode]));
            input.value=i;
            output.textContent=p.dia+' · '+p.cantidad+' compras · ₡'+format.format(p.total)+(money?'   /   '+p.fechaAntes+' · ₡'+format.format(p.antes):'');
            input.setAttribute('aria-valuetext',output.textContent);
        }
        input.style.left=(x(0)-8)+'px';input.style.width=(gap*(points.length-1)+16)+'px';
        input.oninput=()=>select(+input.value);
        input.onpointermove=e=>{
            if(e.pointerType==='mouse')select(Math.min(points.length-1,Math.max(0,Math.floor((e.clientX-host.getBoundingClientRect().left-left)/gap))));
        };
        select(index);
    }
    for(const btn of switches)btn.onclick=()=>{
        mode=btn.dataset.chart;
        switches.forEach(b=>b.setAttribute('aria-pressed',String(b===btn)));
        legend.hidden=mode!=='total';draw();
    };
    new ResizeObserver(draw).observe(host);
})();
