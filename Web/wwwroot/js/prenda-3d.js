import * as T from '/lib/three-0.160.0/three.module.min.js';

// Cross sections: height, half width, depth, lateral offset, forward offset.
export async function garment(kind, host, ready, source) {
    const renderer = new T.WebGLRenderer({alpha:true,antialias:true});
    renderer.setPixelRatio(Math.min(devicePixelRatio,2));
    const scene = new T.Scene(), group = new T.Group();
    scene.add(group);
    const camera = new T.PerspectiveCamera(30,1,.1,50);
    camera.position.z=6;
    const cloth = new T.MeshStandardMaterial({roughness:.68,side:T.DoubleSide});
    const rib = cloth.clone(), printed=cloth.clone();
    const dark = new T.MeshStandardMaterial({color:0x101014,side:T.DoubleSide});
    const metal = new T.MeshStandardMaterial({color:0xbcbcbc,metalness:.5,roughness:.3});
    const draw=()=>renderer.render(scene,camera);
    const mesh=(geo,mat)=>{
        const m=new T.Mesh(geo,mat);
        group.add(m);
        return m;
    };
    function panel(rows,mat=cloth,fold=.012){
        const profile=new T.CatmullRomCurve3(rows.map(([y,w,d])=>new T.Vector3(w,y,d)));
        const offsets=new T.CatmullRomCurve3(rows.map(([y,,,x=0,z=0])=>new T.Vector3(x,y,z)));
        const vertices=[],uv=[],indices=[],n=96,h=84;
        for(let j=0;j<=h;j++){
            const t=j/h, r=profile.getPoint(t), c=offsets.getPoint(t);
            for(let i=0;i<=n;i++){
                const a=(i/n-.5)*Math.PI*2;
                const f=fold*(.55*Math.sin(8*a+4*t)+.24*Math.sin(17*a-6*t)+
                    1.4*Math.sin(32*t+4*Math.sin(a*3))*Math.pow(t,3));
                vertices.push(c.x+(r.x+f)*Math.sin(a),r.y,c.z+(r.z+f)*Math.cos(a));
                uv.push(i/n,(r.y+1.08)/1.89);
                const k=j*(n+1)+i;
                if(j<h&&i<n)indices.push(k,k+n+1,k+1,k+1,k+n+1,k+n+2);
            }
        }
        const geo=new T.BufferGeometry();
        geo.setAttribute('position',new T.Float32BufferAttribute(vertices,3));
        geo.setAttribute('uv',new T.Float32BufferAttribute(uv,2));
        geo.setIndex(indices);
        geo.computeVertexNormals();
        mesh(geo,mat);
    }
    const zip=kind==='zip', pants=kind==='pants';
    if(source){
        const {GLTFLoader}=await import('/lib/three-0.160.0/GLTFLoader.js');
        const manager=new T.LoadingManager();
        manager.setURLModifier(url=>{
            if(!url.startsWith('blob:'))throw new Error('Textura externa');
            return url;
        });
        try {
            const response=source instanceof File ? source : await fetch(source);
            if(response.ok===false)throw new Error('Modelo no disponible');
            const {scene:asset}=await new GLTFLoader(manager).parseAsync(await response.arrayBuffer(),'');
            const bounds=new T.Box3().setFromObject(asset);
            const size=bounds.getSize(new T.Vector3());
            const extent=Math.max(size.y,1.15*size.x,1.15*size.z);
            if(!Number.isFinite(extent)||extent<=0)throw new Error('Modelo sin volumen');
            asset.position.sub(bounds.getCenter(new T.Vector3()));
            group.scale.setScalar(2.56 / extent);
            group.add(asset);
        }catch(error){renderer.dispose();throw error}
    }else if(pants){
        panel([[1.25,.49,.24],[1.09,.51,.25],[.88,.59,.32],[.41,.61,.32],[.26,.54,.26]]);
        panel([[1.27,.5,.25],[1.14,.52,.27]],rib,.006);
        for(const s of [-1,1]){
            panel([[.64,.3,.275,.28*s],[.37,.32,.32,.3*s],[-.32,.28,.24,.34*s],[-1.12,.27,.22,.38*s],[-1.23,.22,.18,.38*s]]);
            panel([[-1.2,.23,.19,.38*s],[-1.32,.21,.17,.38*s]],rib,.004);
        }
    }else{
        group.position.y=zip ? .035 : .12;
        panel([[.81,.28,.21],[.72,.55,.28],[.59,.79,.33],[.25,.8,.37],[-.23,.74,.36],[-.82,.77,.36],[-1.08,.71,.32]],printed);
        panel([[-1.05,.72,.33],[-1.19,.69,.31]],rib,.005);
        for(const s of [-1,1]){
            const sleeve=[[.685,.05,.06,.63*s],[.58,.226,.26,.73*s],[.29,.247,.299,.82*s]];
            if(zip){
                panel([...sleeve,[-.35,.216,.25,.97*s],[-.85,.2,.218,1*s],[-1.13,.157,.166,.98*s]]);
                panel([[-1.1,.16,.17,.98*s],[-1.255,.14,.148,.96*s]],rib,.004);
            }else panel([...sleeve,[.025,.225,.26,.94*s]]);
        }
        if(zip){
            panel([[1.24,.06,.06,0,-.1],[1.18,.27,.21,0,-.09],[1,.38,.315,0,-.07],[.78,.405,.34],[.69,.34,.28]]);
            const opening=mesh(new T.SphereGeometry(1,48,32),dark);
            opening.scale.set(.284,.206,.122);
            opening.position.set(0,.961,.218);
            const line=new T.CatmullRomCurve3([[.74,.31],[.28,.397],[-.25,.39],[-.82,.39],[-1.18,.34]].map(([y,z])=>new T.Vector3(0,y,z)));
            mesh(new T.TubeGeometry(line,64,.009,10,false),metal);
            mesh(new T.BoxGeometry(.036,.095,.026),metal).position.set(0,.69,.342);
        }else panel([[.87,.265,.193],[.79,.31,.23]],rib,.002);
    }
    const logo=new Image();
    const tex=document.createElement('canvas');
    tex.width=2048;tex.height=1024;
    const ctx=tex.getContext('2d');
    printed.map=new T.CanvasTexture(tex);
    printed.map.colorSpace=T.SRGBColorSpace;
    function tint(color){
        if(source)return;
        cloth.color.set(color);
        rib.color.copy(cloth.color).multiplyScalar(.78);
        ctx.fillStyle=color;ctx.fillRect(0,0,2048,1024);
        if(logo.naturalWidth){
            ctx.filter=cloth.color.g<.4?'invert(1)':'none';
            ctx.drawImage(logo,781,155,486,640);
            ctx.filter='none';
        }
        printed.map.needsUpdate=true;
        draw();
    }
    logo.onload=()=>tint(cloth.color.getStyle());
    if(zip)logo.src='/img/hero/logo-rag.png';
    const fill=new T.HemisphereLight(0xffffff,0xababbe,1.4);
    const side=new T.DirectionalLight(0xfff4e8,0);
    side.position.set(5,1,1);
    scene.add(fill,side);
    for(const [x,y,z,intensity] of [[-4,5,3,3],[3,2,-2,5],[4,0,3,1]]){
        const light=new T.DirectionalLight(0xffffff,intensity);
        light.position.set(x,y,z);scene.add(light);
    }
    host.prepend(renderer.domElement);
    const resize=()=>{
        const w=renderer.domElement.clientWidth,h=renderer.domElement.clientHeight;
        if(!w||!h)return;
        renderer.setSize(w,h,false);
        camera.aspect=w/h;
        camera.position.z=Math.max(5.65,4.9/camera.aspect);
        camera.updateProjectionMatrix();draw();
    };
    const observer=new ResizeObserver(resize);
    observer.observe(renderer.domElement);
    resize();
    ready(renderer.domElement);
    return {tint,dispose(){
            observer.disconnect();
            group.traverse(node=>{
                node.geometry?.dispose();
                for(const material of [node.material].flat()){
                    if(!material)continue;
                    for(const value of Object.values(material))if(value?.isTexture)value.dispose();
                    material.dispose();
                }
            });
            renderer.dispose();
            renderer.domElement.remove();
        },light(enabled){
            side.intensity=enabled?5:0;
            fill.intensity=enabled ? 0.55 : 1.4;
            draw();
        },rotate(deg){group.rotation.y=deg*Math.PI/180;draw()},
        snapshot(deg){
            group.rotation.y=deg*Math.PI/180;
            draw();
            const mini=document.createElement('canvas');
            mini.width=mini.height=144;
            const w=renderer.domElement.width,h=renderer.domElement.height;
            const side=Math.max(w,h);
            mini.getContext('2d').drawImage(renderer.domElement,(side-w)*72/side,(side-h)*72/side,w*144/side,h*144/side);
            return mini.toDataURL();
        }};
}
