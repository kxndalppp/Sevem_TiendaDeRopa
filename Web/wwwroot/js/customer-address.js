(() => {
    const province = document.getElementById("Provincia");
    const canton = document.getElementById("Canton");
    const district = document.getElementById("Distrito");
    if (!(province instanceof HTMLSelectElement)
        || !(canton instanceof HTMLSelectElement)
        || !(district instanceof HTMLSelectElement)) return;

    const baseUrl = "https://ubicaciones.paginasweb.cr";
    const fill = (select, values, placeholder, selected) => {
        select.replaceChildren(new Option(placeholder, ""));
        for (const [id, name] of Object.entries(values)) {
            const option = new Option(name, name);
            option.dataset.id = id;
            select.add(option);
        }
        select.disabled = false;
        if (selected && Object.values(values).includes(selected)) select.value = selected;
    };
    const load = async (path, select, placeholder, selected) => {
        const response = await fetch(`${baseUrl}${path}`);
        if (!response.ok) throw new Error(`Error cargando ubicaciones: ${response.status}`);
        const data = await response.json();
        if (!data || typeof data !== "object" || Array.isArray(data)) throw new Error("Respuesta de ubicaciones inválida.");
        fill(select, data, placeholder, selected);
    };

    const loadDistricts = async selected => {
        const provinceId = province.selectedOptions[0]?.dataset.id;
        const cantonId = canton.selectedOptions[0]?.dataset.id;
        district.disabled = true;
        district.replaceChildren(new Option("Cargando distritos...", ""));
        if (!provinceId || !cantonId) {
            district.replaceChildren(new Option("Primero seleccioná un cantón", ""));
            return;
        }
        await load(`/provincia/${encodeURIComponent(provinceId)}/canton/${encodeURIComponent(cantonId)}/distritos.json`, district, "Seleccioná un distrito", selected);
    };
    const loadCantons = async selectedCanton => {
        const provinceId = province.selectedOptions[0]?.dataset.id;
        canton.disabled = true;
        district.disabled = true;
        canton.replaceChildren(new Option("Cargando cantones...", ""));
        district.replaceChildren(new Option("Primero seleccioná un cantón", ""));
        if (!provinceId) {
            canton.replaceChildren(new Option("Primero seleccioná una provincia", ""));
            return;
        }
        await load(`/provincia/${encodeURIComponent(provinceId)}/cantones.json`, canton, "Seleccioná un cantón", selectedCanton);
        if (canton.value) await loadDistricts(district.dataset.selected);
    };

    province.addEventListener("change", () => {
        canton.dataset.selected = "";
        district.dataset.selected = "";
        loadCantons("").catch(error => console.error("No se pudieron cargar cantones.", error));
    });
    canton.addEventListener("change", () => {
        district.dataset.selected = "";
        loadDistricts("").catch(error => console.error("No se pudieron cargar distritos.", error));
    });

    (async () => {
        province.disabled = true;
        canton.disabled = true;
        district.disabled = true;
        try {
            await load("/provincias.json", province, "Seleccioná una provincia", province.dataset.selected);
            if (province.value) await loadCantons(canton.dataset.selected);
        } catch (error) {
            console.error("No se pudieron cargar las ubicaciones de la dirección guardada.", error);
            province.replaceChildren(new Option("No se pudieron cargar las provincias", ""));
        }
    })();
})();
