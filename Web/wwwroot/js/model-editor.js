import {garment} from './prenda-3d.js?v=assets-1';

const file = document.querySelector('#archivo3D');
const clear = document.querySelector('[name="quitar3D"]');
const preview = document.querySelector('.model-preview');
const stage = document.querySelector('#model-stage');
const angle = document.querySelector('#model-angle');
const status = document.querySelector('#model-status');
let active, revision = 0;

async function refresh() {
    const turn = ++revision;
    active?.dispose();
    active = null;
    preview.hidden = true;
    file.setCustomValidity('');
    const selected = file.files[0];
    if (clear) clear.disabled = !!selected;
    const removing = clear?.checked && !selected;
    file.disabled = removing;
    const source = selected || preview.dataset.source;
    if (removing || !source) {
        status.textContent = removing ? 'El modelo se quitará cuando guardés.' : 'Sin modelo asignado.';
        return;
    }
    if (selected && (!/\.glb$/i.test(selected.name) || selected.size > 20*1024*1024)) {
        status.textContent = 'Elegí un GLB de hasta 20 MB.';
        file.setCustomValidity(status.textContent);
        return;
    }
    status.textContent = 'Cargando vista previa…';
    preview.hidden = false;
    angle.value = 0;
    if (selected) file.setCustomValidity('Esperá a que cargue la vista previa.');
    try {
        const model = await garment('glb',stage,()=>{},source);
        if (turn !== revision) { model.dispose(); return; }
        active = model;
        file.setCustomValidity('');
        status.textContent = selected ? selected.name+' · '+(selected.size/1048576).toFixed(1)+' MB · Listo para guardar' : 'Modelo actual';
    } catch {
        if (turn !== revision) return;
        preview.hidden = true;
        status.textContent = 'No se pudo mostrar el modelo. Revisá el archivo y la compatibilidad con WebGL.';
        if (selected) file.setCustomValidity(status.textContent);
    }
}
angle.addEventListener('input',()=>active?.rotate(Number(angle.value)));
file.addEventListener('change',refresh);
clear?.addEventListener('change',refresh);
refresh();
