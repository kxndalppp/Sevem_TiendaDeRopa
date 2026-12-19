const V = `
attribute vec2 aPos;
attribute vec2 aTex;
varying   vec2 vUv;
void main(){
    vUv = aTex;
    gl_Position = vec4(aPos, 0.0, 1.0);
}`

const F = `
precision highp float;

uniform sampler2D uImage;
uniform sampler2D uDepth;
uniform vec2  uMouse;
uniform vec2  uRes;
uniform float uLightH;
uniform float uStrength;
uniform float uSoft;
uniform float uMinBri;
uniform float uNorm;
uniform float uPara;
uniform float uAO;
uniform float uHover;
uniform float uSpotR;
uniform float uSpotFloor;
uniform float uShadLen;
uniform float uBoost;
uniform float uHighlight;
uniform float uSpotFalloff;
uniform vec3  uSpotColor;
uniform vec2  uUvScale;
uniform vec2  uUvOffset;

varying vec2 vUv;

vec2 coverUv(vec2 uv){
    return uv * uUvScale + uUvOffset;
}

vec3 getNormal(vec2 uv, vec2 tx){
    float l = texture2D(uDepth, coverUv(uv - vec2(tx.x,0.0))).r;
    float r = texture2D(uDepth, coverUv(uv + vec2(tx.x,0.0))).r;
    float u = texture2D(uDepth, coverUv(uv + vec2(0.0,tx.y))).r;
    float d = texture2D(uDepth, coverUv(uv - vec2(0.0,tx.y))).r;
    return normalize(vec3((l-r)*uNorm, (d-u)*uNorm, 1.0));
}

float traceShadow(vec2 uv, float depth, vec2 lp, float lH, float soft, float sLen){
    vec3 orig   = vec3(uv, depth);
    vec3 target = vec3(lp, lH);
    vec3 ray    = (target - orig) * sLen;
    float penumbra = 1e5;
    const int S = 24;
    for(int i=2; i<=S; i++){
        float t   = float(i)/float(S);
        vec3  pos = orig + ray * t;
        if(pos.x<0.0||pos.x>1.0||pos.y<0.0||pos.y>1.0) break;
        float sd   = texture2D(uDepth, coverUv(pos.xy)).r;
        float diff = sd - pos.z;
        if(diff > 0.008){
            penumbra = min(penumbra, soft * float(i) / diff);
        }
    }
    return clamp(penumbra, 0.0, 1.0);
}

float calcAO(vec2 uv, vec2 tx){
    float c = texture2D(uDepth, coverUv(uv)).r;
    float s = 0.0;
    for(int i=0; i<8; i++){
        float a = float(i) * 0.7854;
        vec2  o = vec2(cos(a), sin(a)) * tx * 3.0;
        s += max(c - texture2D(uDepth, coverUv(uv+o)).r, 0.0);
    }
    return clamp(1.0 - s * uAO * 12.0 / 8.0, 0.0, 1.0);
}

void main(){
    vec2  tx    = 1.0 / uRes;
    float depth = texture2D(uDepth, coverUv(vUv)).r;

    vec2  pOff = (uMouse - vUv) * depth * uPara * uHover;
    vec2  uv   = clamp(vUv + pOff, vec2(0.0), vec2(1.0));

    vec4  col = texture2D(uImage, coverUv(uv));
    float d   = texture2D(uDepth, coverUv(uv)).r;
    vec3  N   = getNormal(uv, tx);
    float ao  = calcAO(uv, tx);

    vec3  L     = normalize(vec3(uMouse, uLightH) - vec3(uv, d));
    float NdotL = max(dot(N,L), 0.0);
    float dist  = length(vec3(uMouse, uLightH) - vec3(uv, d));
    float atten = 1.0 / (1.0 + dist*dist*1.5);
    float shad  = traceShadow(uv, d, uMouse, uLightH, uSoft, uShadLen);
    float light = NdotL * atten * shad * ao;
    float factor= mix(uMinBri, 1.0, light);
    factor = mix(1.0, factor, uStrength);
    factor = min(factor, 1.0);

    float aspect  = uRes.x / uRes.y;
    float sDist   = length((uMouse - uv) * vec2(aspect, 1.0));
    float spot    = exp(-sDist * sDist / (uSpotR * uSpotR));

    vec2 cp = clamp(uMouse, vec2(0.001), vec2(0.999));
    float ld = texture2D(uDepth, coverUv(cp)).r;
    float behind = max(ld - d, 0.0);
    spot *= mix(1.0, 1.0 - smoothstep(0.0, 0.25, behind), 0.8);
    spot = pow(spot, uSpotFalloff);

    float spotMul = mix(uSpotFloor, uHighlight, spot);
    vec3  boostRGB = uSpotColor * spot * light * uBoost;

    float finalBri = mix(1.0, max(factor * spotMul, uSpotFloor), uHover);
    col.rgb = col.rgb * finalBri + col.rgb * boostRGB * uHover;
    gl_FragColor = col;
}`

// Un solo contexto y dos texturas reutilizables para todas las tarjetas.
const reduced = matchMedia('(prefers-reduced-motion: reduce)');
function createLight() {
    const canvas = document.createElement('canvas');
    canvas.setAttribute('aria-hidden','true');
    const gl = canvas.getContext('webgl',{antialias:false,alpha:true});
    if (!gl) return null;
    const program = gl.createProgram();
    for (const [type,source] of [[gl.VERTEX_SHADER,V],[gl.FRAGMENT_SHADER,F]]) {
        const shader = gl.createShader(type);
        gl.shaderSource(shader,source);
        gl.compileShader(shader);
        gl.attachShader(program,shader);
        gl.deleteShader(shader);
    }
    gl.linkProgram(program);
    if (!gl.getProgramParameter(program,gl.LINK_STATUS)) return null;
    gl.useProgram(program);
    const buffer = gl.createBuffer();
    gl.bindBuffer(gl.ARRAY_BUFFER,buffer);
    gl.bufferData(gl.ARRAY_BUFFER,new Float32Array([-1,-1,0,0, 1,-1,1,0, -1,1,0,1, 1,1,1,1]),gl.STATIC_DRAW);
    for (const [name,offset] of [['aPos',0],['aTex',8]]) {
        const index = gl.getAttribLocation(program,name);
        gl.enableVertexAttribArray(index);
        gl.vertexAttribPointer(index,2,gl.FLOAT,false,16,offset);
    }
    const uniform = name => gl.getUniformLocation(program,name);
    const mouse = uniform('uMouse');
    for (const [name,value] of Object.entries({
        uLightH:1.45,uStrength:.65,uSoft:.05,uMinBri:.55,uNorm:1.5,uPara:.026,uAO:.24,
        uHover:1,uSpotR:.37,uSpotFloor:.63,uShadLen:1.7,uBoost:.44,uHighlight:1.55,uSpotFalloff:1
    })) gl.uniform1f(uniform(name),value);
    gl.uniform3f(uniform('uSpotColor'),1,.99,.96);
    gl.pixelStorei(gl.UNPACK_FLIP_Y_WEBGL,true);
    for (const [unit,name] of ['uImage','uDepth'].entries()) {
        gl.activeTexture(gl.TEXTURE0+unit);
        gl.bindTexture(gl.TEXTURE_2D,gl.createTexture());
        gl.texParameteri(gl.TEXTURE_2D,gl.TEXTURE_MIN_FILTER,gl.LINEAR);
        gl.texParameteri(gl.TEXTURE_2D,gl.TEXTURE_MAG_FILTER,gl.LINEAR);
        gl.texParameteri(gl.TEXTURE_2D,gl.TEXTURE_WRAP_S,gl.CLAMP_TO_EDGE);
        gl.texParameteri(gl.TEXTURE_2D,gl.TEXTURE_WRAP_T,gl.CLAMP_TO_EDGE);
        gl.uniform1i(uniform(name),unit);
    }
    const depth = document.createElement('canvas');
    const ctx = depth.getContext('2d');
    let last;
    canvas.addEventListener('webglcontextlost',()=>canvas.remove());
    return (slide,img,x,y) => {
        if (gl.isContextLost()) return;
        const w=Math.round(slide.clientWidth*Math.min(devicePixelRatio,2));
        const h=Math.round(slide.clientHeight*Math.min(devicePixelRatio,2));
        if (last!==img || canvas.width!==w || canvas.height!==h) {
            canvas.width=w; canvas.height=h;
            gl.viewport(0,0,w,h);
            const ratio=(w/h)/(img.naturalWidth/img.naturalHeight);
            const sx=Math.min(1,ratio), sy=Math.min(1,1/ratio);
            gl.uniform2f(uniform('uRes'),w,h);
            gl.uniform2f(uniform('uUvScale'),sx,sy);
            gl.uniform2f(uniform('uUvOffset'),(1-sx)/2,(1-sy)/2);
            // Aproximación para fotos sin mapa de profundidad propio.
            depth.width=128; depth.height=128;
            ctx.filter='grayscale(1) blur(3px)';
            ctx.drawImage(img,0,0,128,128);
            gl.activeTexture(gl.TEXTURE0);
            gl.texImage2D(gl.TEXTURE_2D,0,gl.RGBA,gl.RGBA,gl.UNSIGNED_BYTE,img);
            gl.activeTexture(gl.TEXTURE1);
            gl.texImage2D(gl.TEXTURE_2D,0,gl.RGBA,gl.RGBA,gl.UNSIGNED_BYTE,depth);
            last=img;
        }
        if (canvas.parentElement!==slide) slide.append(canvas);
        gl.uniform2f(mouse,x,1-y);
        gl.drawArrays(gl.TRIANGLE_STRIP,0,4);
    };
}

let light,frame;
for (const slide of document.querySelectorAll('.rs-slide')) {
    const img=slide.querySelector('img');
    const fallback=()=>{
        if (slide.classList.contains('rs-empty')) return;
        slide.classList.add('rs-empty');
        img.src='/img/hero/logo-rag.png';
        const label=document.createElement('span');
        label.textContent='Foto no disponible';
        slide.append(label);
    };
    img.addEventListener('error',fallback,{once:true});
    if (img.complete && !img.naturalWidth) fallback();
    const move=e=>{
        if (reduced.matches || e.pointerType==='touch' || e.buttons===1 && e.pointerType==='mouse') return;
        const rect=slide.getBoundingClientRect();
        const x=(e.clientX-rect.left)/rect.width, y=(e.clientY-rect.top)/rect.height;
        slide.classList.add('lit');
        slide.style.setProperty('--mx',x*100+'%');
        slide.style.setProperty('--my',y*100+'%');
        if (!img.naturalWidth || slide.classList.contains('rs-empty') || slide.closest('.rs-gallery').querySelector('.rs-orbit') || new URL(img.src).origin!==location.origin) return;
        cancelAnimationFrame(frame);
        frame=requestAnimationFrame(()=>{
            if (!slide.classList.contains('lit')) return;
            try {
                if (light===undefined) light=createLight();
                light?.(slide,img,x,y);
            } catch { light=null; slide.querySelector('canvas')?.remove(); }
        });
    };
    slide.addEventListener('pointermove',move);
    slide.addEventListener('pointerenter',move);
    for(const ev of ['pointerleave','pointercancel']) slide.addEventListener(ev,()=>slide.classList.remove('lit'));
}
for (const track of document.querySelectorAll('.rs-track')) {
    const buttons=[...track.parentElement.querySelectorAll('.rs-markers button')];
    if(!buttons.length) continue;
    const go=i=>track.scrollTo({left:track.clientWidth*i,behavior:reduced.matches?'instant':'smooth'});
    buttons.forEach((button,i)=>button.onclick=()=>go(i));
    const current=()=>Math.round(track.scrollLeft/track.clientWidth);
    track.addEventListener('scroll',()=>{
        const index=current();
        buttons.forEach((b,i)=>b.setAttribute('aria-current',String(i===index)));
    },{passive:true});
    track.addEventListener('keydown',e=>{
        if(!['ArrowLeft','ArrowRight'].includes(e.key))return;
        e.preventDefault();
        const next = Math.max(0,Math.min(buttons.length-1,current()+(e.key==='ArrowRight'?1:-1)));
        track.children[next].focus({preventScroll:true});
        go(next);
    });
    let drag=null, suppress=false;
    track.addEventListener('pointerdown',e=>{
        suppress=false;
        if(e.pointerType!=='mouse'||e.button!==0)return;
        drag={x:e.clientX,start:track.scrollLeft,id:e.pointerId};
    });
    track.addEventListener('pointermove',e=>{
        if(!drag||drag.id!==e.pointerId||!(e.buttons&1))return;
        const distance=drag.x-e.clientX;
        if(!suppress && Math.abs(distance)<5)return;
        suppress=true;
        track.setPointerCapture(e.pointerId);
        track.classList.add('dragging');
        track.scrollLeft=drag.start+distance;
    });
    const end=e=>{
        if(!drag||drag.id!==e.pointerId)return;
        drag=null;
        if(!suppress)return;
        const i=current();
        track.classList.remove('dragging');
        go(i);
    };
    for(const ev of ['pointerup','pointercancel','lostpointercapture'])track.addEventListener(ev,end);
    track.addEventListener('click',e=>{if(suppress && e.detail){e.preventDefault();suppress=false}},true);
}
