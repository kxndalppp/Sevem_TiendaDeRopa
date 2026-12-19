(() => {
    const textarea = document.querySelector("#Imagenes");
    const list = document.querySelector("#product-image-list");
    const addButton = document.querySelector("#add-product-image");
    if (!(textarea instanceof HTMLTextAreaElement) || !(list instanceof HTMLElement) || !(addButton instanceof HTMLButtonElement)) return;

    const getItems = () => Array.from(list.querySelectorAll(".product-image-row input"), input => input.value.trim());
    const sync = () => { textarea.value = getItems().filter(Boolean).join("\n"); };
    const render = imageValues => {
        list.replaceChildren();
        imageValues.forEach((value, index) => {
            const row = document.createElement("div");
            row.className = "product-image-row";
            const label = document.createElement("label");
            label.textContent = `Imagen ${index + 1}`;
            const input = document.createElement("input");
            input.type = "text";
            input.inputMode = "url";
            input.maxLength = 400;
            input.value = value;
            input.placeholder = "https://...";
            input.setAttribute("aria-label", `URL de imagen ${index + 1}`);
            const up = document.createElement("button");
            up.type = "button";
            up.textContent = "↑";
            up.dataset.imageAction = "up";
            up.disabled = index === 0;
            up.setAttribute("aria-label", `Mover imagen ${index + 1} arriba`);
            const down = document.createElement("button");
            down.type = "button";
            down.textContent = "↓";
            down.dataset.imageAction = "down";
            down.disabled = index === imageValues.length - 1;
            down.setAttribute("aria-label", `Mover imagen ${index + 1} abajo`);
            const remove = document.createElement("button");
            remove.type = "button";
            remove.textContent = "Quitar";
            remove.dataset.imageAction = "remove";
            row.append(label, input, up, down, remove);
            list.append(row);
        });
        sync();
    };

    render(textarea.value.split(/\r?\n/).map(value => value.trim()).filter(Boolean));
    textarea.hidden = true;
    addButton.hidden = false;

    list.addEventListener("input", sync);
    list.addEventListener("click", event => {
        if (!(event.target instanceof Element)) return;
        const button = event.target.closest("button[data-image-action]");
        if (!(button instanceof HTMLButtonElement) || button.disabled) return;
        const row = button.closest(".product-image-row");
        const index = Array.from(list.children).indexOf(row);
        const current = getItems();
        if (index < 0) return;

        if (button.dataset.imageAction === "remove") {
            current.splice(index, 1);
        } else if (button.dataset.imageAction === "up" && index > 0) {
            [current[index - 1], current[index]] = [current[index], current[index - 1]];
        } else if (button.dataset.imageAction === "down" && index < current.length - 1) {
            [current[index], current[index + 1]] = [current[index + 1], current[index]];
        } else {
            return;
        }

        render(current);
    });

    addButton.addEventListener("click", () => {
        const current = getItems();
        if (current.length >= 10) return;
        current.push("");
        render(current);
        list.querySelector(".product-image-row:last-child input")?.focus();
    });
})();
