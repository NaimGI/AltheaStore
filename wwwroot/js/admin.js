(() => {
    'use strict';

    const $ = (selector, root = document) => root.querySelector(selector);
    const $$ = (selector, root = document) => Array.from(root.querySelectorAll(selector));

    // ---------- Toast ----------
    const toast = $('[data-toast]');
    if (toast) {
        window.setTimeout(() => {
            toast.classList.add('hide');
            window.setTimeout(() => toast.remove(), 400);
        }, 3800);
        toast.addEventListener('click', () => toast.remove());
    }

    const formatMb = (bytes) => `${(bytes / (1024 * 1024)).toFixed(1)} MB`;

    // ---------- Product form ----------
    const form = $('[data-product-form]');
    if (form) {
        const isNew = form.dataset.isNew === 'true';

        const nameInput = $('[data-name-input]', form);
        const slugInput = $('[data-slug-input]', form);
        const slugHint = $('[data-slug-hint]', form);
        let slugTouched = !isNew;

        const slugify = (value) => value
            .toLowerCase()
            .normalize('NFD')
            .replace(/[\u0300-\u036f]/g, '')
            .replace(/[^a-z0-9]+/g, '-')
            .replace(/^-+|-+$/g, '')
            .replace(/-{2,}/g, '-')
            .slice(0, 120);

        const syncSlugHint = () => {
            if (slugHint && slugInput) slugHint.textContent = slugInput.value.trim() || 'your-slug';
        };

        if (isNew && nameInput && slugInput) {
            nameInput.addEventListener('input', () => {
                if (slugTouched) return;
                slugInput.value = slugify(nameInput.value);
                syncSlugHint();
            });
            slugInput.addEventListener('input', () => {
                slugTouched = slugInput.value.trim().length > 0;
                syncSlugHint();
            });
        } else if (slugInput) {
            slugInput.addEventListener('input', syncSlugHint);
        }

        // Image preview + client-side validation (server re-validates by magic bytes).
        const imageInput = $('[data-image-input]', form);
        const imageError = $('[data-image-error]', form);
        const imageUrlInput = $('[data-image-url]', form);
        const previewImg = $('[data-image-preview-img]', form);
        const defaultSrc = '/images/products/relief-cream-345.jpg';
        let objectUrl = null;

        const clearObjectUrl = () => {
            if (objectUrl) {
                URL.revokeObjectURL(objectUrl);
                objectUrl = null;
            }
        };

        const setPreview = (src) => {
            if (previewImg) previewImg.src = src || defaultSrc;
        };

        const allowedImageTypes = ['image/jpeg', 'image/png', 'image/webp', 'image/gif'];
        const allowedImageExt = /\.(jpe?g|png|webp|gif)$/i;

        const validateImage = () => {
            if (imageError) imageError.textContent = '';
            if (!imageInput || !imageInput.files || imageInput.files.length === 0) return true;

            const file = imageInput.files[0];
            const maxMb = parseFloat(imageInput.dataset.maxMb || '5');
            const typeOk = allowedImageTypes.includes(file.type) || allowedImageExt.test(file.name);

            if (!typeOk) {
                if (imageError) imageError.textContent = 'Unsupported image. Choose a JPG, PNG, WebP or GIF file.';
                return false;
            }
            if (file.size > maxMb * 1024 * 1024) {
                if (imageError) imageError.textContent = `Image is too large (${formatMb(file.size)}). Maximum size is ${maxMb} MB.`;
                return false;
            }
            return true;
        };

        imageInput?.addEventListener('change', () => {
            clearObjectUrl();
            if (!imageInput.files || imageInput.files.length === 0) return;
            const file = imageInput.files[0];
            if (file.type.startsWith('image/') && validateImage()) {
                objectUrl = URL.createObjectURL(file);
                setPreview(objectUrl);
            } else {
                validateImage();
                setPreview(imageUrlInput?.value.trim() || defaultSrc);
            }
        });

        imageUrlInput?.addEventListener('input', () => {
            const value = imageUrlInput.value.trim();
            if (imageInput?.files?.length) return;
            if (value.startsWith('/') || /^https?:\/\//i.test(value)) setPreview(value);
            else if (!value) setPreview(defaultSrc);
        });

        form.addEventListener('submit', (event) => {
            if (imageInput?.files?.length && !validateImage()) {
                event.preventDefault();
                event.stopPropagation();
                imageInput.focus();
            }
        });
    }

    // ---------- Store video form ----------
    const videoInput = $('[data-video-input]');
    if (videoInput) {
        const videoError = $('[data-video-error]');
        const videoChosen = $('[data-video-chosen]');
        const allowedVideoTypes = ['video/mp4', 'video/webm', 'video/ogg'];
        const allowedVideoExt = /\.(mp4|m4v|webm|ogv|ogg)$/i;

        const validateVideo = () => {
            if (videoError) videoError.textContent = '';
            if (videoChosen) videoChosen.textContent = '';
            if (!videoInput.files || videoInput.files.length === 0) return true;

            const file = videoInput.files[0];
            const maxMb = parseFloat(videoInput.dataset.maxMb || '80');
            const typeOk = allowedVideoTypes.includes(file.type) || allowedVideoExt.test(file.name);

            if (videoChosen) videoChosen.textContent = `Selected: ${file.name} (${formatMb(file.size)})`;

            if (!typeOk) {
                if (videoError) videoError.textContent = 'Unsupported video. Choose an MP4, WebM or OGV file.';
                return false;
            }
            if (file.size > maxMb * 1024 * 1024) {
                if (videoError) videoError.textContent = `Video is too large (${formatMb(file.size)}). Maximum size is ${maxMb} MB.`;
                return false;
            }
            return true;
        };

        videoInput.addEventListener('change', validateVideo);
        videoInput.form?.addEventListener('submit', (event) => {
            if (!validateVideo()) {
                event.preventDefault();
                event.stopPropagation();
                videoInput.focus();
            } else if (videoChosen && videoInput.files?.length) {
                const button = videoInput.form.querySelector('button[type="submit"]');
                if (button) {
                    button.disabled = true;
                    button.textContent = 'Uploading…';
                }
            }
        });
    }
})();
