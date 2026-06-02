// Please see documentation at https://learn.microsoft.com/aspnet/core/client-side/bundling-and-minification
// for details on configuring this project to bundle and minify static web assets.

// Site behavior for search, filters, and carousel.

const searchContainer = document.querySelector('.search-container');
const searchButton = document.querySelector('.search-icon');
const searchInput = document.querySelector('.search-input');

function setSearchOpen(isOpen) {
    if (!searchContainer || !searchButton || !searchInput) {
        return;
    }

    searchContainer.classList.toggle('is-open', isOpen);
    searchButton.setAttribute('aria-expanded', isOpen.toString());

    if (isOpen) {
        searchInput.focus();
    } else {
        searchInput.value = '';
    }
}

function toggleSearch() {
    setSearchOpen(!searchContainer.classList.contains('is-open'));
}

// toggle event search panel open/closed

if (searchButton) {
    searchButton.addEventListener('click', (event) => {
        event.preventDefault();
        toggleSearch();
    });
}

if (searchInput) {
    searchInput.addEventListener('keydown', (event) => {
        if (event.key === 'Enter' && searchInput.value.trim() === '') {
            event.preventDefault();
        }
    });
}

document.addEventListener('click', (event) => {
    if (!searchContainer || searchContainer.contains(event.target)) {
        return;
    }

    setSearchOpen(false);
});

document.addEventListener('keydown', (event) => {
    if (event.key === 'Escape') {
        setSearchOpen(false);
        searchButton?.focus();
    }
});

const exhibitionTabs = document.querySelectorAll('.tabs a[data-event-filter]');
const exhibitionCards = document.querySelectorAll('.events-grid .event-card[data-event-date]');
const browseFilterControls = document.querySelectorAll('[data-event-filter-check], [data-event-filter-date], [data-event-filter-cost]');
const filterToggleButtons = document.querySelectorAll('[data-filter-toggle]');

function getDateOnly(date) {
    return new Date(date.getFullYear(), date.getMonth(), date.getDate());
}

// normalize a date to local midnight

function setActiveExhibitionTab(selectedTab) {
    const selectedFilter = selectedTab.dataset.eventFilter;
    const today = getDateOnly(new Date());
    const tomorrow = new Date(today);
    const nextWeek = new Date(today);

    tomorrow.setDate(today.getDate() + 1);
    nextWeek.setDate(today.getDate() + 7);

    exhibitionTabs.forEach((tab) => {
        tab.classList.toggle('active', tab === selectedTab);
    });

    applyBrowseFilters();
}

// select a filter tab and refresh cards

function getCheckedFilterValues(type) {
    return Array.from(document.querySelectorAll(`[data-event-filter-check="${type}"]:checked`))
        .map((input) => input.value);
}

// read checkbox filter values

function getDateInputValue(type) {
    const value = document.querySelector(`[data-event-filter-date="${type}"]`)?.value;
    return value ? getDateOnly(new Date(`${value}T00:00:00`)) : null;
}

// read date input value and normalize it

function getCostInputValue(type) {
    const value = document.querySelector(`[data-event-filter-cost="${type}"]`)?.value;
    return value === '' || value == null ? null : Number(value);
}

// read cost filter value

function applyBrowseFilters() {
    const activeTab = document.querySelector('.tabs a.active[data-event-filter]');
    const selectedFilter = activeTab?.dataset.eventFilter || 'top';
    const mediumValues = getCheckedFilterValues('medium');
    const styleValues = getCheckedFilterValues('style');
    const fromDate = getDateInputValue('from');
    const toDate = getDateInputValue('to');
    const minCost = getCostInputValue('min');
    const maxCost = getCostInputValue('max');
    const today = getDateOnly(new Date());
    const tomorrow = new Date(today);
    const nextWeek = new Date(today);

    // FILTERS!

    tomorrow.setDate(today.getDate() + 1);
    nextWeek.setDate(today.getDate() + 7);

    exhibitionCards.forEach((card) => {
        const eventDate = getDateOnly(new Date(`${card.dataset.eventDate}T00:00:00`));
        const eventEndDate = getDateOnly(new Date(`${card.dataset.eventEndDate || card.dataset.eventDate}T00:00:00`));
        const price = Number(card.dataset.eventPrice || 0);
        const tags = card.dataset.eventTags || '';
        let shouldShow = true;

        if (selectedFilter === 'today') {
            shouldShow = eventDate <= today && eventEndDate >= today;
        } else if (selectedFilter === 'tomorrow') {
            shouldShow = eventDate <= tomorrow && eventEndDate >= tomorrow;
        } else if (selectedFilter === 'week') {
            // show events that overlap the interval [today .. nextWeek]
            shouldShow = eventEndDate >= today && eventDate <= nextWeek;
        }

        if (shouldShow && mediumValues.length > 0) {
            shouldShow = mediumValues.some((value) => tags.includes(value));
        }

        if (shouldShow && styleValues.length > 0) {
            shouldShow = styleValues.some((value) => tags.includes(value));
        }

        if (shouldShow && fromDate) {
            shouldShow = eventEndDate >= fromDate;
        }

        if (shouldShow && toDate) {
            shouldShow = eventDate <= toDate;
        }

        if (shouldShow && minCost != null && Number.isFinite(minCost)) {
            shouldShow = price >= minCost;
        }

        if (shouldShow && maxCost != null && Number.isFinite(maxCost)) {
            shouldShow = price <= maxCost;
        }

        card.classList.toggle('is-hidden', !shouldShow);
    });
}

exhibitionTabs.forEach((tab) => {
    tab.addEventListener('click', (event) => {
        event.preventDefault();
        setActiveExhibitionTab(tab);
    });
});

browseFilterControls.forEach((control) => {
    control.addEventListener('input', applyBrowseFilters);
    control.addEventListener('change', applyBrowseFilters);
});

// re-run filters when any filter control changes

filterToggleButtons.forEach((button) => {
    button.addEventListener('click', () => {
        const selectedGroup = button.closest('.filter-group');
        const shouldOpen = !selectedGroup?.classList.contains('is-open');

        filterToggleButtons.forEach((otherButton) => {
            otherButton.closest('.filter-group')?.classList.remove('is-open');
        });

        selectedGroup?.classList.toggle('is-open', shouldOpen);
    });
});

const cityInput = document.querySelector('[data-city-input]');

cityInput?.addEventListener('change', () => {
    cityInput.closest('form')?.requestSubmit();
});

cityInput?.addEventListener('keydown', (event) => {
    if (event.key === 'Enter') {
        event.preventDefault();
        cityInput.closest('form')?.requestSubmit();
    }
});

const cardMenuToggles = document.querySelectorAll('[data-card-menu-toggle]');

// card menu open/close handler
cardMenuToggles.forEach((button) => {
    button.addEventListener('click', (event) => {
        event.stopPropagation();
        const currentMenu = button.closest('.card-menu');

        document.querySelectorAll('.card-menu.is-open').forEach((menu) => {
            if (menu !== currentMenu) {
                menu.classList.remove('is-open');
            }
        });

        currentMenu?.classList.toggle('is-open');
    });
});

document.addEventListener('click', (event) => {
    document.querySelectorAll('.card-menu.is-open').forEach((menu) => {
        if (!menu.contains(event.target)) {
            menu.classList.remove('is-open');
        }
    });
});

// close any open card menu when clicking outside

const interestCards = Array.from(document.querySelectorAll('[data-interest-carousel] .event-card'));
const interestCarousel = document.querySelector('[data-interest-carousel]');
const interestPrevButton = document.querySelector('[data-interest-prev]');
const interestNextButton = document.querySelector('[data-interest-next]');
let interestScrollFrame = null;
let interestScrollDirection = 0;

// recommendation carousel scroll helper
function getInterestStep() {
    const firstCard = interestCards[0];
    if (!firstCard) {
        return 208;
    }

    const style = window.getComputedStyle(interestCarousel);
    const gap = Number.parseFloat(style.columnGap || style.gap || '18') || 18;
    return firstCard.getBoundingClientRect().width + gap;
}

function updateInterestArrows() {
    if (!interestCarousel || interestCards.length === 0) {
        interestPrevButton?.setAttribute('disabled', 'disabled');
        interestNextButton?.setAttribute('disabled', 'disabled');
        return;
    }

    const maxScroll = interestCarousel.scrollWidth - interestCarousel.clientWidth - 2;
    const isAtStart = interestCarousel.scrollLeft <= 2;
    const isAtEnd = interestCarousel.scrollLeft >= maxScroll;

    interestCarousel.classList.toggle('is-at-start', isAtStart);
    interestCarousel.classList.toggle('is-at-end', isAtEnd);

    if (interestPrevButton) {
        interestPrevButton.disabled = isAtStart;
    }

    if (interestNextButton) {
        interestNextButton.disabled = isAtEnd;
    }
}

function scrollInterestBy(direction, behavior = 'smooth') {
    if (!interestCarousel) {
        return;
    }

    interestCarousel.scrollBy({
        left: direction * getInterestStep(),
        behavior
    });
}

function stopHoldingInterestArrow() {
    interestScrollDirection = 0;

    if (interestScrollFrame != null) {
        cancelAnimationFrame(interestScrollFrame);
        interestScrollFrame = null;
    }
}

function keepScrollingInterest() {
    if (!interestCarousel || interestScrollDirection === 0) {
        stopHoldingInterestArrow();
        return;
    }

    interestCarousel.scrollLeft += interestScrollDirection * 7;
    updateInterestArrows();
    interestScrollFrame = requestAnimationFrame(keepScrollingInterest);
}

function bindInterestArrow(button, direction) {
    button?.addEventListener('pointerdown', (event) => {
        if (button.disabled) {
            return;
        }

        event.preventDefault();
        stopHoldingInterestArrow();
        button.setPointerCapture?.(event.pointerId);
        interestScrollDirection = direction;
        interestScrollFrame = requestAnimationFrame(keepScrollingInterest);
    });
}

bindInterestArrow(interestPrevButton, -1);
bindInterestArrow(interestNextButton, 1);

['pointerup', 'pointercancel', 'pointerleave', 'blur'].forEach((eventName) => {
    interestPrevButton?.addEventListener(eventName, stopHoldingInterestArrow);
    interestNextButton?.addEventListener(eventName, stopHoldingInterestArrow);
});

interestCarousel?.addEventListener('scroll', updateInterestArrows);
window.addEventListener('resize', updateInterestArrows);
updateInterestArrows();

const authModal = document.getElementById('auth-modal');
const openAuthModalButtons = document.querySelectorAll('[data-open-auth-modal]');
const closeAuthModalButtons = document.querySelectorAll('[data-close-auth-modal]');

function setAuthModalOpen(isOpen) {
    if (!authModal) {
        return;
    }

    authModal.classList.toggle('is-open', isOpen);
    authModal.setAttribute('aria-hidden', (!isOpen).toString());
}

openAuthModalButtons.forEach((button) => {
    button.addEventListener('click', () => setAuthModalOpen(true));
});

closeAuthModalButtons.forEach((button) => {
    button.addEventListener('click', () => setAuthModalOpen(false));
});

if (authModal) {
    authModal.addEventListener('click', (event) => {
        if (event.target === authModal) {
            setAuthModalOpen(false);
        }
    });
}

const cancelTicketModal = document.getElementById('cancel-ticket-modal');
const cancelTicketForms = document.querySelectorAll('[data-cancel-ticket-form]');
const cancelTicketClose = document.querySelector('[data-cancel-ticket-close]');
const cancelTicketConfirm = document.querySelector('[data-cancel-ticket-confirm]');
let pendingCancelTicketForm = null;

function setCancelTicketModalOpen(isOpen) {
    if (!cancelTicketModal) {
        return;
    }

    cancelTicketModal.classList.toggle('is-open', isOpen);
    cancelTicketModal.setAttribute('aria-hidden', (!isOpen).toString());

    if (!isOpen) {
        pendingCancelTicketForm = null;
    }
}

cancelTicketForms.forEach((form) => {
    form.addEventListener('submit', (event) => {
        event.preventDefault();
        pendingCancelTicketForm = form;
        setCancelTicketModalOpen(true);
    });
});

cancelTicketClose?.addEventListener('click', () => setCancelTicketModalOpen(false));

cancelTicketConfirm?.addEventListener('click', () => {
    const form = pendingCancelTicketForm;
    pendingCancelTicketForm = null;
    setCancelTicketModalOpen(false);
    form?.submit();
});

if (cancelTicketModal) {
    cancelTicketModal.addEventListener('click', (event) => {
        if (event.target === cancelTicketModal) {
            setCancelTicketModalOpen(false);
        }
    });
}

const reportPanelToggle = document.querySelector('[data-open-report-panel]');
const reportPanel = document.querySelector('.article-report-panel');

reportPanelToggle?.addEventListener('click', () => {
    if (!reportPanel) {
        return;
    }

    reportPanel.hidden = !reportPanel.hidden;
});

document.querySelectorAll('[data-like-action]').forEach((button) => {
    button.addEventListener('click', () => {
        const icon = button.querySelector('img');
        button.classList.remove('reaction-pop');
        void button.offsetWidth;
        button.classList.add('reaction-pop');

        if (icon?.dataset.activeSrc) {
            icon.src = icon.dataset.activeSrc;
        }
    });
});

document.querySelectorAll('[data-dislike-action]').forEach((button) => {
    button.addEventListener('click', () => {
        const icon = button.querySelector('img');
        const isActive = button.classList.toggle('is-active');
        button.classList.remove('reaction-pop');
        void button.offsetWidth;
        button.classList.add('reaction-pop');

        if (icon?.dataset.activeSrc && icon?.dataset.defaultSrc) {
            icon.src = isActive ? icon.dataset.activeSrc : icon.dataset.defaultSrc;
        }
    });
});

function changeHeroSlide(direction) {
    const slides = document.querySelectorAll('.hero-slide');
    let activeIndex = Array.from(slides).findIndex(s => s.classList.contains('active'));
    
    slides[activeIndex].classList.remove('active');
    activeIndex = (activeIndex + direction + slides.length) % slides.length;
    slides[activeIndex].classList.add('active');
}

window.initUArtFanMap = function () {
    const mapElement = document.getElementById('uartfan-map');

    if (!mapElement || !window.google) {
        return;
    }

    const mapData = Array.isArray(window.uArtFanMapData) ? window.uArtFanMapData : [];
    const centerData = window.uArtFanMapCenter || {};
    const center = {
        lat: Number(centerData.lat ?? centerData.Lat ?? 50.4501),
        lng: Number(centerData.lng ?? centerData.Lng ?? 30.5234)
    };
    const map = new google.maps.Map(mapElement, {
        center,
        zoom: Number(centerData.zoom ?? centerData.Zoom ?? (mapData.length ? 11 : 5)),
        mapTypeControl: false,
        streetViewControl: false,
        fullscreenControl: true
    });

    const infoWindow = new google.maps.InfoWindow();
    const bounds = new google.maps.LatLngBounds();

    mapData.forEach((item) => {
        const lat = Number(item.lat ?? item.Lat);
        const lng = Number(item.lng ?? item.Lng);

        if (!Number.isFinite(lat) || !Number.isFinite(lng)) {
            return;
        }

        const name = item.name ?? item.Name ?? 'UArtFan';
        const venue = item.venue ?? item.Venue ?? '';
        const address = item.address ?? item.Address ?? '';
        const googleMapsUrl = item.googleMapsUrl ?? item.GoogleMapsUrl ?? '#';
        const exhibitions = item.exhibitions ?? item.Exhibitions ?? [];
        const position = { lat, lng };
        const marker = new google.maps.Marker({
            position,
            map,
            title: name
        });

        const exhibitionList = exhibitions.length
            ? `<ul>${exhibitions.map(exhibition => {
                const title = typeof exhibition === 'string'
                    ? exhibition
                    : exhibition.title ?? exhibition.Title ?? 'Exhibition';
                const url = typeof exhibition === 'string'
                    ? ''
                    : exhibition.url ?? exhibition.Url ?? '';

                return url
                    ? `<li><a href="${escapeHtml(url)}">${escapeHtml(title)}</a></li>`
                    : `<li>${escapeHtml(title)}</li>`;
            }).join('')}</ul>`
            : '<p>No current exhibitions listed.</p>';

        marker.addListener('click', () => {
            infoWindow.setContent(`
                <div class="map-info-window">
                    <strong>${escapeHtml(name)}</strong>
                    <span>${escapeHtml(venue)}</span>
                    <small>${escapeHtml(address)}</small>
                    ${exhibitionList}
                    <a href="${googleMapsUrl}" target="_blank" rel="noopener">Open address in Google Maps</a>
                </div>
            `);
            infoWindow.open(map, marker);
        });

        bounds.extend(position);
    });

    if (mapData.length > 1) {
        map.fitBounds(bounds, 48);
    }

    requestUserMapLocation(map);
};

function requestUserMapLocation(map) {
    if (!navigator.geolocation || !map) {
        return;
    }

    const hasAsked = sessionStorage.getItem('uartfan-location-asked') === 'true';
    if (hasAsked) {
        return;
    }

    sessionStorage.setItem('uartfan-location-asked', 'true');
    navigator.geolocation.getCurrentPosition(
        (position) => {
            const userPosition = {
                lat: position.coords.latitude,
                lng: position.coords.longitude
            };
            const nearestCity = getNearestUkrainianCity(userPosition);
            const label = document.querySelector('[data-map-location-label]');

            new google.maps.Marker({
                position: userPosition,
                map,
                title: 'Your location',
                icon: {
                    path: google.maps.SymbolPath.CIRCLE,
                    scale: 8,
                    fillColor: '#c92020',
                    fillOpacity: 1,
                    strokeColor: '#ffffff',
                    strokeWeight: 2
                }
            });

            map.panTo(userPosition);
            map.setZoom(12);

            if (label && nearestCity) {
                label.textContent = `Your location: near ${nearestCity}`;
            }
        },
        () => {
            // Browser denied or could not read location; keep the selected city map.
        },
        { enableHighAccuracy: true, timeout: 8000, maximumAge: 300000 }
    );
}

function getNearestUkrainianCity(position) {
    const cityCenters = window.uArtFanCityCenters || {};
    let nearestCity = '';
    let nearestDistance = Number.POSITIVE_INFINITY;

    Object.entries(cityCenters).forEach(([city, center]) => {
        const lat = Number(center.lat ?? center.Lat);
        const lng = Number(center.lng ?? center.Lng);

        if (!Number.isFinite(lat) || !Number.isFinite(lng)) {
            return;
        }

        const distance = Math.hypot(position.lat - lat, position.lng - lng);
        if (distance < nearestDistance) {
            nearestDistance = distance;
            nearestCity = city;
        }
    });

    return nearestCity;
}

function escapeHtml(value) {
    return String(value)
        .replace(/&/g, '&amp;')
        .replace(/</g, '&lt;')
        .replace(/>/g, '&gt;')
        .replace(/"/g, '&quot;')
        .replace(/'/g, '&#039;');
}

const cropInput = document.querySelector('[data-image-crop-input]');
const cropCanvas = document.querySelector('[data-crop-canvas]');
const cropDataInput = document.querySelector('[data-cropped-image-data]');
const cropZoom = document.querySelector('[data-crop-zoom]');
const cropX = document.querySelector('[data-crop-x]');
const cropY = document.querySelector('[data-crop-y]');
let cropImage = null;

function renderCropPreview() {
    if (!cropCanvas || !cropImage || !cropDataInput) {
        return;
    }

    const context = cropCanvas.getContext('2d');
    const zoom = Number(cropZoom?.value || 1);
    const offsetX = Number(cropX?.value || 0);
    const offsetY = Number(cropY?.value || 0);
    const canvasSize = cropCanvas.width;
    const baseScale = Math.max(canvasSize / cropImage.width, canvasSize / cropImage.height);
    const scale = baseScale * zoom;
    const drawWidth = cropImage.width * scale;
    const drawHeight = cropImage.height * scale;
    const maxOffsetX = Math.max(0, (drawWidth - canvasSize) / 2);
    const maxOffsetY = Math.max(0, (drawHeight - canvasSize) / 2);
    const x = (canvasSize - drawWidth) / 2 + (offsetX / 100) * maxOffsetX;
    const y = (canvasSize - drawHeight) / 2 + (offsetY / 100) * maxOffsetY;

    context.clearRect(0, 0, canvasSize, canvasSize);
    context.drawImage(cropImage, x, y, drawWidth, drawHeight);
    cropDataInput.value = cropCanvas.toDataURL('image/png');
}

cropInput?.addEventListener('change', () => {
    const file = cropInput.files?.[0];
    if (!file) {
        return;
    }

    const reader = new FileReader();
    reader.onload = () => {
        cropImage = new Image();
        cropImage.onload = renderCropPreview;
        cropImage.src = reader.result;
    };
    reader.readAsDataURL(file);
});

[cropZoom, cropX, cropY].forEach((control) => {
    control?.addEventListener('input', renderCropPreview);
});

const avatarInput = document.querySelector('[data-avatar-input]');
const avatarPreview = document.querySelector('[data-avatar-preview]');

avatarInput?.addEventListener('change', () => {
    const file = avatarInput.files?.[0];
    if (!file || !avatarPreview) {
        return;
    }

    const reader = new FileReader();
    reader.onload = () => {
        avatarPreview.src = reader.result;
    };
    reader.readAsDataURL(file);
});
