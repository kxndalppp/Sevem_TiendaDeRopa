const checkoutScript = document.currentScript;
if (!(checkoutScript instanceof HTMLScriptElement)) {
    throw new Error("No se pudo leer la configuración del checkout.");
}

const subtotal = Number(checkoutScript.dataset.subtotal);
if (!Number.isFinite(subtotal)) {
    throw new Error("El subtotal del checkout no es válido.");
}

const zoneContainer = document.getElementById("zona-envio-container");
const zoneSelect = document.getElementById("ZonaId");
const shipping = document.getElementById("checkout-shipping");
const total = document.getElementById("checkout-total");
const delivery = document.getElementById("MetodoEntrega");
const addressContainer = document.getElementById("correo-address-container");
const addressDetails = document.getElementById("correo-address-details");
const savedAddressSelect = document.getElementById("DireccionGuardadaId");
const uberNotice = document.getElementById("uber-flash-notice");
const tariffUnavailable = document.getElementById("tariff-unavailable");
const locationLoadError = document.getElementById("location-load-error");
const provinceSelect = document.getElementById("Provincia");
const cantonSelect = document.getElementById("Canton");
const districtSelect = document.getElementById("Distrito");
const otherAddressDetails = document.getElementById("OtrasSenas");
const formError = document.getElementById("checkout-form-error");
const form = document.getElementById("checkout-submit")?.form;
const submitButton = document.getElementById("checkout-submit");

if (!(zoneContainer instanceof HTMLElement)
    || !(zoneSelect instanceof HTMLSelectElement)
    || !(shipping instanceof HTMLElement)
    || !(total instanceof HTMLElement)
    || !(delivery instanceof HTMLSelectElement)
    || !(addressContainer instanceof HTMLElement)
    || !(addressDetails instanceof HTMLElement)
    || (savedAddressSelect !== null && !(savedAddressSelect instanceof HTMLSelectElement))
    || !(uberNotice instanceof HTMLElement)
    || !(locationLoadError instanceof HTMLElement)
    || !(provinceSelect instanceof HTMLSelectElement)
    || !(cantonSelect instanceof HTMLSelectElement)
    || !(districtSelect instanceof HTMLSelectElement)
    || !(otherAddressDetails instanceof HTMLTextAreaElement)
    || !(formError instanceof HTMLElement)
    || !(form instanceof HTMLFormElement)) {
    throw new Error("Faltan controles requeridos del checkout.");
}

const baseLocationUrl = "https://ubicaciones.paginasweb.cr";

/** @param {number} value */
function formatCostaRica(value) {
    return new Intl.NumberFormat("es-CR", {
        style: "currency",
        currency: "CRC",
        minimumFractionDigits: 0, maximumFractionDigits: 2
    }).format(value);
}

/**
 * @param {HTMLSelectElement} select
 * @param {Record<string, string>} values
 * @param {string} placeholder
 * @param {string} [selectedValue]
 */
function fillSelect(select, values, placeholder, selectedValue = "") {
    select.replaceChildren(new Option(placeholder, ""));
    for (const [id, name] of Object.entries(values)) {
        const option = new Option(name, name);
        option.dataset.id = id;
        select.add(option);
    }
    select.disabled = false;
    if (selectedValue && Object.values(values).includes(selectedValue)) {
        select.value = selectedValue;
    }
}

/** @param {string} path @returns {Promise<Record<string, string>>} */
async function getLocationData(path) {
    const response = await fetch(`${baseLocationUrl}${path}`, { signal: AbortSignal.timeout(7500) });
    if (!response.ok) {
        throw new Error(`No se pudo cargar la lista de ubicaciones (${response.status}).`);
    }
    const values = await response.json();
    if (!values || typeof values !== "object" || Array.isArray(values) || !Object.keys(values).length) {
        throw new Error("La lista de ubicaciones tiene un formato inesperado.");
    }
    return values;
}

async function loadProvinces() {
    if (!provinceSelect.isConnected) {
        for (const field of [provinceSelect,cantonSelect,districtSelect]) {
            document.getElementById(field.id).value = field.dataset.selected || "";
        }
        return;
    }
    provinceSelect.disabled = true;
    cantonSelect.disabled = true;
    districtSelect.disabled = true;
    try {
        const provinces = await getLocationData("/provincias.json");
        fillSelect(provinceSelect, provinces, "Seleccioná una provincia", provinceSelect.dataset.selected);
        if (provinceSelect.value) {
            await loadCantons(provinceSelect.dataset.selected);
        }
        locationLoadError.hidden = true;
    } catch (error) {
        window.habilitarDireccionManual();
        console.error("Error cargando ubicaciones para Correos.", error);
    }
}

/** @param {string} [selectedCanton] */
async function loadCantons(selectedCanton = "") {
    const provinceId = provinceSelect.selectedOptions[0]?.dataset.id;
    cantonSelect.disabled = true;
    districtSelect.disabled = true;
    cantonSelect.replaceChildren(new Option("Cargando cantones...", ""));
    districtSelect.replaceChildren(new Option("Primero seleccioná un cantón", ""));
    if (!provinceId) {
        cantonSelect.replaceChildren(new Option("Primero seleccioná una provincia", ""));
        return;
    }

    try {
        const cantons = await getLocationData(`/provincia/${encodeURIComponent(provinceId)}/cantones.json`);
        fillSelect(cantonSelect, cantons, "Seleccioná un cantón", selectedCanton);
        if (cantonSelect.value) {
            await loadDistricts(cantonSelect.dataset.selected);
        }
        locationLoadError.hidden = true;
    } catch (error) {
        window.habilitarDireccionManual();
        console.error("Error cargando cantones para Correos.", error);
    }
}

/** @param {string} [selectedDistrict] */
async function loadDistricts(selectedDistrict = "") {
    const provinceId = provinceSelect.selectedOptions[0]?.dataset.id;
    const cantonId = cantonSelect.selectedOptions[0]?.dataset.id;
    districtSelect.disabled = true;
    districtSelect.replaceChildren(new Option("Cargando distritos...", ""));
    if (!provinceId || !cantonId) {
        districtSelect.replaceChildren(new Option("Primero seleccioná un cantón", ""));
        return;
    }

    try {
        const districts = await getLocationData(`/provincia/${encodeURIComponent(provinceId)}/canton/${encodeURIComponent(cantonId)}/distritos.json`);
        fillSelect(districtSelect, districts, "Seleccioná un distrito", selectedDistrict);
        locationLoadError.hidden = true;
    } catch (error) {
        window.habilitarDireccionManual();
        console.error("Error cargando distritos para Correos.", error);
    }
}

function updateAddressDetails() {
    const selected = savedAddressSelect instanceof HTMLSelectElement
        ? savedAddressSelect.selectedOptions[0]
        : null;
    const useSavedAddress = Boolean(savedAddressSelect instanceof HTMLSelectElement && savedAddressSelect.value);
    addressDetails.hidden = useSavedAddress;
    if (!useSavedAddress) {
        provinceSelect.dataset.selected = "";
        cantonSelect.dataset.selected = "";
        districtSelect.dataset.selected = "";
        otherAddressDetails.value = "";
        loadProvinces();
        return;
    }

    provinceSelect.dataset.selected = selected?.dataset.provincia ?? "";
    cantonSelect.dataset.selected = selected?.dataset.canton ?? "";
    districtSelect.dataset.selected = selected?.dataset.distrito ?? "";
    otherAddressDetails.value = selected?.dataset.otrasSenas ?? "";
    zoneSelect.value = selected?.dataset.zonaId ?? "0";
    loadProvinces();
}

function updateCheckout() {
    const esUber = delivery.value === "UberFlash";
    zoneContainer.hidden = esUber;
    addressContainer.hidden = esUber;
    addressDetails.hidden = esUber || (savedAddressSelect instanceof HTMLSelectElement && Boolean(savedAddressSelect.value));
    uberNotice.hidden = !esUber;
    if (tariffUnavailable instanceof HTMLElement) {
        tariffUnavailable.hidden = esUber;
    }

    if (esUber) {
        zoneSelect.value = "0";
        shipping.textContent = "Se coordina por WhatsApp";
        total.textContent = formatCostaRica(subtotal) + " + envío por coordinar";
        return;
    }

    const selected = zoneSelect.options[zoneSelect.selectedIndex];
    const tariff = Number(selected?.dataset.tarifa);
    const tieneZona = zoneSelect.value !== "0";
    const tarifaValida = tieneZona && Number.isFinite(tariff);

    if (!tieneZona) {
        shipping.textContent = "Seleccioná GAM o fuera de la GAM";
        total.textContent = formatCostaRica(subtotal) + " + envío";
        return;
    }

    if (!tarifaValida) {
        shipping.textContent = "Tarifa no disponible";
        total.textContent = "No disponible";
        return;
    }

    shipping.textContent = formatCostaRica(tariff);
    total.textContent = formatCostaRica(subtotal + tariff);
}

provinceSelect.addEventListener("change", () => {
    provinceSelect.dataset.selected = "";
    cantonSelect.dataset.selected = "";
    districtSelect.dataset.selected = "";
    loadCantons();
});
cantonSelect.addEventListener("change", () => {
    cantonSelect.dataset.selected = "";
    districtSelect.dataset.selected = "";
    loadDistricts();
});
zoneSelect.addEventListener("change", updateCheckout);
delivery.addEventListener("change", updateCheckout);
savedAddressSelect?.addEventListener("change", () => {
    updateAddressDetails();
    updateCheckout();
});
form.addEventListener("submit", event => {
    formError.hidden = true;
    const useSavedAddress = savedAddressSelect instanceof HTMLSelectElement && Boolean(savedAddressSelect.value);
    const missing = ["Provincia","Canton","Distrito"].map(id=>document.getElementById(id)).find(field=>!field.value.trim());
    if (delivery.value === "Correos" && !useSavedAddress && missing) {
        event.preventDefault();
        formError.textContent = "Completá provincia, cantón y distrito antes de confirmar.";
        formError.hidden = false;
        missing.focus();
        formError.scrollIntoView({ behavior: "smooth", block: "center" });
        return;
    }

    // Evita pedidos duplicados por doble toque mientras el servidor responde.
    if (submitButton instanceof HTMLButtonElement) {
        submitButton.disabled = true;
        submitButton.dataset.label = submitButton.textContent ?? "";
        submitButton.textContent = "Confirmando…";
    }
});

// Si la persona vuelve con el botón "atrás", el botón debe quedar disponible.
window.addEventListener("pageshow", () => {
    if (submitButton instanceof HTMLButtonElement && submitButton.disabled) {
        submitButton.disabled = false;
        submitButton.textContent = submitButton.dataset.label || "Confirmar pedido";
    }
});

// Refleja el total en la barra fija del móvil.
const totalMirrors = document.querySelectorAll("[data-total-mirror]");
if (totalMirrors.length > 0) {
    new MutationObserver(() => {
        totalMirrors.forEach(mirror => { mirror.textContent = total.textContent; });
    }).observe(total, { childList: true, characterData: true, subtree: true });
}

updateCheckout();
if (savedAddressSelect instanceof HTMLSelectElement && savedAddressSelect.value) {
    const selected = savedAddressSelect.selectedOptions[0];
    provinceSelect.dataset.selected = selected?.dataset.provincia ?? "";
    cantonSelect.dataset.selected = selected?.dataset.canton ?? "";
    districtSelect.dataset.selected = selected?.dataset.distrito ?? "";
    otherAddressDetails.value = selected?.dataset.otrasSenas ?? "";
    zoneSelect.value = selected?.dataset.zonaId ?? zoneSelect.value;
}
loadProvinces();

(() => {
    const code = form.elements.CodigoCupon;
    const apply = document.getElementById("apply-code");
    const clear = document.getElementById("clear-code");
    const discount = document.getElementById("discount-line");
    const status = document.getElementById("code-status");
    if (!code || !apply || !clear || !discount || !status) return;
    apply.parentElement.hidden = false;
    let pending;
    function reset() {
        pending?.abort();
        apply.disabled = false;
        status.hidden = discount.hidden = true;
        updateCheckout();
    }
    async function calculate() {
        reset();
        if (!code.value.trim()) { code.focus(); return; }
        const request = new AbortController();
        pending = request;
        status.hidden = false;
        status.textContent = "Verificando cupón…";
        apply.disabled = true;
        try {
            const response = await fetch("/Compra/Cotizar", {
                method:"POST", signal:AbortSignal.any([request.signal,AbortSignal.timeout(12000)]),
                body:new URLSearchParams({
                    __RequestVerificationToken:form.elements.__RequestVerificationToken.value,
                    metodoEntrega:delivery.value, zonaId:zoneSelect.value || "0", codigoCupon:code.value.trim()
                })
            });
            const result = await response.json();
            if (request.signal.aborted) return;
            if (!response.ok || !Number.isFinite(result.total)) {
                status.textContent = result.error || "No se pudo aplicar el cupón.";
                return;
            }
            document.getElementById("checkout-subtotal").textContent = formatCostaRica(result.subtotal);
            discount.hidden = false;
            discount.querySelector("strong").textContent = "−" + formatCostaRica(result.descuento);
            shipping.textContent = delivery.value==="UberFlash" ? "Por coordinar" : formatCostaRica(result.envio);
            total.textContent = formatCostaRica(result.total) + (delivery.value==="UberFlash" ? " + envío por coordinar" : "");
            status.textContent = "Cupón aplicado. Ahorrás " + formatCostaRica(result.descuento) + ".";
        } catch {
            if (!request.signal.aborted) status.textContent = "No se pudo verificar el cupón. Volvé a intentarlo.";
        } finally {
            if (!request.signal.aborted) apply.disabled = false;
        }
    }
    apply.addEventListener("click",calculate);
    code.addEventListener("input",reset);
    code.addEventListener("keydown",e=>{if(e.key==="Enter"){e.preventDefault();calculate();}});
    clear.addEventListener("click",()=>{
        code.value = "";
        reset();
        code.focus();
        status.hidden = false;
        status.textContent = "Cupón eliminado.";
    });
    [delivery,zoneSelect,savedAddressSelect].forEach(node => node?.addEventListener("change",()=>{
        if (code.value.trim()) calculate();
    }));
})();
