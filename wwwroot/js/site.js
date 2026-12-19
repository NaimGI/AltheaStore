(() => {
    'use strict';

    document.documentElement.classList.add('js');

    const $ = (selector, root = document) => root.querySelector(selector);
    const $$ = (selector, root = document) => Array.from(root.querySelectorAll(selector));
    const prefersReducedMotion = window.matchMedia('(prefers-reduced-motion: reduce)').matches;

    // ---------- Toast ----------
    let toastTimer = null;
    const dismissToast = (toast) => {
        if (!toast || !toast.isConnected) return;
        toast.classList.add('hide');
        window.setTimeout(() => toast.remove(), 400);
    };
    const scheduleToastDismiss = (toast) => {
        window.clearTimeout(toastTimer);
        toastTimer = window.setTimeout(() => dismissToast(toast), 3600);
    };
    const showToast = (message) => {
        if (!message) return;
        let toast = $('[data-toast]');
        if (!toast) {
            toast = document.createElement('div');
            toast.className = 'toast';
            toast.setAttribute('data-toast', '');
            toast.setAttribute('role', 'status');
            document.body.appendChild(toast);
        }
        toast.textContent = message;
        toast.classList.remove('hide');
        scheduleToastDismiss(toast);
    };
    window.Althea = { toast: showToast };

    const initialToast = $('[data-toast]');
    if (initialToast) scheduleToastDismiss(initialToast);

    // ---------- Header (transparent over the home hero, solid once scrolled) ----------
    const header = $('[data-header]');
    const isOverlayHeader = header ? header.classList.contains('overlay') : false;

    const syncHeader = () => {
        if (!header) return;
        const overlaySolid = isOverlayHeader && (
            window.scrollY > 60 ||
            header.classList.contains('search-open') ||
            header.classList.contains('nav-open')
        );
        header.classList.toggle('is-solid', overlaySolid);
        header.classList.toggle('is-scrolled', window.scrollY > 8);
    };

    if (header) {
        window.addEventListener('scroll', syncHeader, { passive: true });
        syncHeader();
    }

    // ---------- Mobile navigation drawer ----------
    const menuToggle = $('[data-menu-toggle]');
    const mobileNav = $('[data-mobile-nav]');
    const navBackdrop = $('[data-nav-backdrop]');
    let navOpen = false;

    if (menuToggle && mobileNav && header) {
        const setNav = (open) => {
            navOpen = open;
            mobileNav.classList.toggle('open', open);
            header.classList.toggle('nav-open', open);
            document.body.classList.toggle('no-scroll', open);
            if (navBackdrop) navBackdrop.hidden = !open;
            menuToggle.setAttribute('aria-expanded', String(open));
            syncHeader();

            if (open) {
                const first = mobileNav.querySelector('a, button');
                first?.focus({ preventScroll: true });
            }
        };

        menuToggle.addEventListener('click', () => setNav(!navOpen));
        $('[data-nav-close]', mobileNav)?.addEventListener('click', () => {
            setNav(false);
            menuToggle.focus({ preventScroll: true });
        });
        navBackdrop?.addEventListener('click', () => setNav(false));
        mobileNav.addEventListener('click', (event) => {
            if (event.target.closest('a')) setNav(false);
        });
        document.addEventListener('keydown', (event) => {
            if (event.key === 'Escape' && navOpen) {
                setNav(false);
                menuToggle.focus({ preventScroll: true });
            }
        });
    }

    // ---------- Search panel ----------
    const searchToggle = $('[data-search-toggle]');
    const searchPanel = $('[data-search-panel]');
    const searchClose = $('[data-search-close]');
    const searchInput = $('[data-search-input]');

    if (searchToggle && searchPanel && header) {
        const setSearch = (open, restoreFocus = false) => {
            searchPanel.hidden = !open;
            header.classList.toggle('search-open', open);
            searchToggle.setAttribute('aria-expanded', String(open));
            syncHeader();

            if (open) {
                searchInput?.focus({ preventScroll: true });
            } else if (restoreFocus) {
                searchToggle.focus({ preventScroll: true });
            }
        };

        searchToggle.addEventListener('click', () => setSearch(searchPanel.hidden, true));
        searchClose?.addEventListener('click', () => setSearch(false, true));
        document.addEventListener('keydown', (event) => {
            if (event.key === 'Escape' && !searchPanel.hidden) setSearch(false, true);
        });
        document.addEventListener('click', (event) => {
            if (searchPanel.hidden) return;
            if (event.target.closest('[data-search-panel]') || event.target.closest('[data-search-toggle]')) return;
            setSearch(false);
        });
    }

    // ---------- Home hero slideshow ----------
    $$('[data-slider]').forEach((slider) => {
        const slides = $$('[data-slide]', slider);
        const dots = $$('[data-slide-to]', slider);
        if (slides.length < 2) return;

        let index = Math.max(0, slides.findIndex((slide) => slide.classList.contains('is-active')));
        let timer = null;

        const show = (next) => {
            index = (next + slides.length) % slides.length;

            slides.forEach((slide, i) => {
                const active = i === index;
                slide.classList.toggle('is-active', active);
                slide.setAttribute('aria-hidden', String(!active));
                $$('a, button', slide).forEach((element) => {
                    if (active) element.removeAttribute('tabindex');
                    else element.setAttribute('tabindex', '-1');
                });
            });

            dots.forEach((dot, i) => {
                const active = i === index;
                dot.classList.toggle('is-active', active);
                if (active) dot.setAttribute('aria-current', 'true');
                else dot.removeAttribute('aria-current');
            });
        };

        const stop = () => {
            if (timer) {
                window.clearInterval(timer);
                timer = null;
            }
        };

        const start = () => {
            stop();
            if (prefersReducedMotion) return;
            timer = window.setInterval(() => show(index + 1), 6000);
        };

        $('[data-slider-prev]', slider)?.addEventListener('click', () => {
            show(index - 1);
            start();
        });
        $('[data-slider-next]', slider)?.addEventListener('click', () => {
            show(index + 1);
            start();
        });
        dots.forEach((dot, i) => dot.addEventListener('click', () => {
            show(i);
            start();
        }));

        slider.addEventListener('mouseenter', stop);
        slider.addEventListener('mouseleave', start);
        slider.addEventListener('focusin', stop);
        slider.addEventListener('focusout', (event) => {
            if (!slider.contains(event.relatedTarget)) start();
        });
        slider.addEventListener('keydown', (event) => {
            if (event.key === 'ArrowLeft') {
                show(index - 1);
                start();
            } else if (event.key === 'ArrowRight') {
                show(index + 1);
                start();
            }
        });

        let touchStartX = null;
        slider.addEventListener('touchstart', (event) => {
            touchStartX = event.changedTouches[0].clientX;
        }, { passive: true });
        slider.addEventListener('touchend', (event) => {
            if (touchStartX === null) return;
            const deltaX = event.changedTouches[0].clientX - touchStartX;
            touchStartX = null;
            if (Math.abs(deltaX) > 45) {
                show(index + (deltaX < 0 ? 1 : -1));
                start();
            }
        }, { passive: true });

        document.addEventListener('visibilitychange', () => {
            if (document.hidden) stop();
            else start();
        });

        show(index);
        start();
    });

    // ---------- Quantity steppers ----------
    const clampInput = (input) => {
        const min = parseInt(input.min || '1', 10);
        const max = parseInt(input.max || '20', 10);
        let value = parseInt(input.value, 10);
        if (Number.isNaN(value)) value = min;
        input.value = Math.min(max, Math.max(min, value));
    };

    $$('[data-qty]').forEach((box) => {
        const input = $('input[type="number"]', box);
        if (!input) return;
        const minus = $('[data-qty-minus]', box);
        const plus = $('[data-qty-plus]', box);

        const step = (delta) => {
            const current = parseInt(input.value, 10) || 0;
            input.value = current + delta;
            clampInput(input);
            input.dispatchEvent(new Event('change', { bubbles: true }));
        };

        minus?.addEventListener('click', () => step(-1));
        plus?.addEventListener('click', () => step(1));
        input.addEventListener('change', () => clampInput(input));
    });

    // Cart quantity auto-submits its update form.
    $$('[data-cart-qty]').forEach((input) => {
        input.addEventListener('change', () => {
            if (input.dataset.skipAutoSubmit === 'true') return;
            const form = input.closest('form');
            if (!form) return;
            if (typeof form.requestSubmit === 'function') form.requestSubmit();
            else form.submit();
        });
    });

    // ---------- Sort select ----------
    $$('[data-auto-submit]').forEach((element) => {
        element.addEventListener('change', () => element.form?.submit());
    });

    // ---------- Newsletter (front-end demo) ----------
    $$('[data-newsletter]').forEach((form) => {
        form.addEventListener('submit', (event) => {
            event.preventDefault();
            const note = form.parentElement?.querySelector('[data-news-note]');
            if (note) note.hidden = false;
            form.reset();
        });
    });

    // ---------- Product gallery ----------
    const gallery = $('[data-gallery]');
    if (gallery) {
        const mainImage = $('[data-gallery-main]', gallery);
        const thumbs = $$('[data-gallery-mode]', gallery);
        let current = 0;

        const apply = (index) => {
            if (!mainImage || thumbs.length === 0) return;
            current = (index + thumbs.length) % thumbs.length;
            const thumb = thumbs[current];
            const mode = thumb.dataset.galleryMode || 'contain';
            if (thumb.dataset.gallerySrc) mainImage.src = thumb.dataset.gallerySrc;
            mainImage.classList.remove('mode-contain', 'mode-zoom', 'mode-detail');
            mainImage.classList.add(`mode-${mode}`);

            thumbs.forEach((item, i) => {
                const active = i === current;
                item.classList.toggle('is-active', active);
                item.setAttribute('aria-pressed', String(active));
            });
        };

        thumbs.forEach((thumb, i) => thumb.addEventListener('click', () => apply(i)));
        $('[data-gallery-prev]', gallery)?.addEventListener('click', () => apply(current - 1));
        $('[data-gallery-next]', gallery)?.addEventListener('click', () => apply(current + 1));
        apply(0);
    }

    // ---------- Share button ----------
    $$('[data-share]').forEach((button) => {
        button.addEventListener('click', async () => {
            const shareData = { title: document.title, url: window.location.href };
            try {
                if (navigator.share) {
                    await navigator.share(shareData);
                    return;
                }
                if (navigator.clipboard?.writeText) {
                    await navigator.clipboard.writeText(shareData.url);
                    showToast('Link copied to clipboard.');
                    return;
                }
                showToast(shareData.url);
            } catch (error) {
                if (error && error.name === 'AbortError') return;
                showToast('Could not share this page.');
            }
        });
    });

    // ---------- Reveal on scroll ----------
    const reveals = $$('.reveal');
    if (reveals.length) {
        if ('IntersectionObserver' in window && !prefersReducedMotion) {
            const observer = new IntersectionObserver((entries) => {
                entries.forEach((entry) => {
                    if (entry.isIntersecting) {
                        entry.target.classList.add('in');
                        observer.unobserve(entry.target);
                    }
                });
            }, { threshold: 0.1, rootMargin: '0px 0px -40px 0px' });
            reveals.forEach((element) => observer.observe(element));
        } else {
            reveals.forEach((element) => element.classList.add('in'));
        }
    }
})();
