// Si el servicio de ubicaciones falla, conservamos los nombres que recibe el servidor.
window.habilitarDireccionManual = () => {
    const provincia = document.getElementById('Provincia');
    if (!(provincia instanceof HTMLSelectElement)) return;
    const note = document.createElement('p');
    note.className = 'notice';
    note.setAttribute('role','status');
    note.textContent = 'No pudimos cargar las listas. Escribí la provincia, el cantón y el distrito.';
    const label = document.querySelector('label[for="Provincia"]');
    (label || provincia).before(note);
    for (const id of ['Provincia','Canton','Distrito']) {
        const select = document.getElementById(id);
        const input = document.createElement('input');
        input.type = 'text';
        input.id = id;
        input.name = select.name;
        input.maxLength = id === 'Provincia' ? 80 : 100;
        input.value = select.value || select.dataset.selected || '';
        input.required = !document.getElementById('MetodoEntrega');
        select.replaceWith(input);
    }
};
