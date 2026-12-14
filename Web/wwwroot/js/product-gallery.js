const mainImage = document.getElementById('product-main-image');
const zoomDialog = document.getElementById('image-zoom-dialog');
const zoomedImage = document.getElementById('image-zoomed');

if (mainImage instanceof HTMLImageElement) {
    document.querySelectorAll('button.product-thumbnail').forEach(button => {
        button.addEventListener('click', () => {
            const imageUrl = button.getAttribute('data-image');
            if (!imageUrl) return;

            const nextImage = new Image();
            nextImage.onload = () => {
                mainImage.classList.add('image-fading');
                window.setTimeout(() => {
                    mainImage.src = imageUrl;
                    mainImage.classList.remove('image-fading');
                }, 120);
            };
            nextImage.onerror = () => { mainImage.src = imageUrl; };
            nextImage.src = imageUrl;
            document.querySelectorAll('button.product-thumbnail').forEach(item => item.classList.remove('selected'));
            button.classList.add('selected');
        });
    });

    if (zoomDialog instanceof HTMLDialogElement && zoomedImage instanceof HTMLImageElement) {
        mainImage.addEventListener('click', () => {
            zoomedImage.src = mainImage.src;
            zoomDialog.showModal();
        });
        document.getElementById('image-zoom-close')?.addEventListener('click', () => zoomDialog.close());
    }
}
