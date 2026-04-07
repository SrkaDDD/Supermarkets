// NaPoPustu.me – Consumer JS

// ── Favorites ────────────────────────────────────────────────────────────────

window._favIds = new Set();

function markFavHearts() {
    document.querySelectorAll('.fav-btn').forEach(function(btn) {
        var pid = parseInt(btn.dataset.productId);
        btn.textContent = window._favIds.has(pid) ? '🧡' : '🤍';
        btn.classList.toggle('active', window._favIds.has(pid));
    });
}

function toggleFavorite(productId, btn) {
    fetch('/Favorites/Toggle?productId=' + productId, { method: 'POST' })
        .then(function(r) { return r.json(); })
        .then(function(data) {
            if (data.isFavorite) {
                window._favIds.add(productId);
                btn.textContent = '🧡';
                btn.classList.add('active');
            } else {
                window._favIds.delete(productId);
                btn.textContent = '🤍';
                btn.classList.remove('active');
            }
            if (typeof window.onFavoriteToggled === 'function')
                window.onFavoriteToggled(productId, data.isFavorite, btn);
        })
        .catch(function(e) { console.error('toggleFavorite error:', e); });
}

// ── Toast notifications ───────────────────────────────────────────────────────
function showToast(message, type = 'success') {
    let container = document.querySelector('.consumer-toast-container');
    if (!container) {
        container = document.createElement('div');
        container.className = 'consumer-toast-container';
        document.body.appendChild(container);
    }

    const toast = document.createElement('div');
    const bg = type === 'success' ? '#198754' : type === 'error' ? '#E63946' : '#0dcaf0';
    toast.style.cssText = `
        background:${bg}; color:white; padding:12px 20px; border-radius:10px;
        font-size:0.9rem; font-weight:600; box-shadow:0 4px 20px rgba(0,0,0,0.15);
        margin-bottom:8px; opacity:0; transition:opacity 0.3s; pointer-events:auto;
        text-align:center; white-space:nowrap;
    `;
    toast.textContent = message;
    container.appendChild(toast);

    requestAnimationFrame(() => { toast.style.opacity = '1'; });
    setTimeout(() => {
        toast.style.opacity = '0';
        setTimeout(() => toast.remove(), 300);
    }, 3000);
}

// Active bottom nav
(function () {
    const path = window.location.pathname.toLowerCase();
    document.querySelectorAll('.bottom-nav-item').forEach(item => {
        const href = item.getAttribute('href')?.toLowerCase() ?? '';
        if (href && path.startsWith(href) && href !== '/') {
            item.classList.add('active');
        }
    });
})();

// Quantity controls (fridge, cart)
function initQtyControls() {
    document.querySelectorAll('[data-qty-minus]').forEach(btn => {
        btn.addEventListener('click', function () {
            const target = document.getElementById(this.dataset.qtyMinus);
            if (target) {
                const current = parseInt(target.textContent) || 1;
                if (current > 1) {
                    target.textContent = current - 1;
                    triggerQtyChange(this, current - 1);
                }
            }
        });
    });

    document.querySelectorAll('[data-qty-plus]').forEach(btn => {
        btn.addEventListener('click', function () {
            const target = document.getElementById(this.dataset.qtyPlus);
            if (target) {
                const current = parseInt(target.textContent) || 1;
                target.textContent = current + 1;
                triggerQtyChange(this, current + 1);
            }
        });
    });
}

function triggerQtyChange(btn, newQty) {
    const event = new CustomEvent('qtyChange', { detail: { qty: newQty, btn } });
    document.dispatchEvent(event);
}

// Add to shopping list (local storage)
const CART_KEY = 'np_shopping_list';

function getLocalCart() {
    try { return JSON.parse(localStorage.getItem(CART_KEY) || '[]'); }
    catch { return []; }
}

function saveLocalCart(cart) {
    localStorage.setItem(CART_KEY, JSON.stringify(cart));
}

function addToLocalCart(product) {
    const cart = getLocalCart();
    const existing = cart.find(x => x.id === product.id);
    if (existing) {
        existing.qty = (existing.qty || 1) + 1;
    } else {
        cart.push({ ...product, qty: 1 });
    }
    saveLocalCart(cart);
    updateCartCount();
    showToast(`${product.name} dodano u listu ✓`);
    const item = cart.find(x => x.id === product.id);
    if (item) syncItemToServer(item);
}

function removeFromLocalCart(productId) {
    const cart = getLocalCart().filter(x => x.id !== productId);
    saveLocalCart(cart);
    updateCartCount();
    syncDeleteFromServer(productId);
}

function updateCartCount() {
    const cart = getLocalCart();
    const count = cart.reduce((s, x) => s + (x.naMjeru ? 1 : (x.qty || 1)), 0);
    document.querySelectorAll('.cart-count').forEach(el => {
        el.textContent = count;
        el.style.display = count > 0 ? '' : 'none';
    });
}

function formatQty(item) {
    if (!item) return '0';
    return item.naMjeru ? parseFloat(item.qty).toFixed(1) + ' kg' : item.qty;
}

// Product card qty controls (shop page)
function changeQty(productId, delta, btn, naMjeru) {
    const cart = getLocalCart();
    const existing = cart.find(x => x.id === productId);
    const name = btn.closest('.product-card')?.querySelector('.product-card-name')?.textContent?.trim() || '';

    if (existing) {
        existing.naMjeru = !!naMjeru;  // update from fresh server data
        const step = existing.naMjeru ? 0.1 : 1;
        const newQty = Math.round(Math.max(0, (existing.qty || 1) + delta * step) * 1000) / 1000;
        if (newQty === 0) {
            cart.splice(cart.indexOf(existing), 1);
            syncDeleteFromServer(productId);
        } else {
            existing.qty = newQty;
            syncItemToServer(existing);
        }
    } else if (delta > 0) {
        const na = !!naMjeru;
        const newItem = { id: productId, name, qty: na ? 0.1 : 1, naMjeru: na };
        cart.push(newItem);
        syncItemToServer(newItem);
    }
    saveLocalCart(cart);
    updateCartCount();

    const display = document.getElementById('qty-' + productId);
    const item = cart.find(x => x.id === productId);
    if (display) display.textContent = item ? formatQty(item) : 0;
}

function initCardQty() {
    const cart = getLocalCart();
    cart.forEach(item => {
        const el = document.getElementById('qty-' + item.id);
        if (el) el.textContent = formatQty(item);
    });
}

// ── Server sync — uses Web proxy to avoid JWT expiry issues ──────────────────

function syncItemToServer(item) {
    if (!window.isAuthenticated || !item.id || item.id <= 0) return;
    fetch('/List/CartItem', {
        method: 'PUT',
        headers: { 'Content-Type': 'application/json' },
        body: JSON.stringify({
            productId: item.id,
            productName: item.name || '',
            quantity: item.qty,
            naMjeru: !!item.naMjeru
        })
    }).catch(() => {});
}

function syncDeleteFromServer(productId) {
    if (!window.isAuthenticated || !productId) return;
    fetch('/List/CartItem/' + productId, {
        method: 'DELETE'
    }).catch(() => {});
}

function mergeServerCart(onDone) {
    if (!window.isAuthenticated) { if (onDone) onDone(false); return; }
    fetch('/List/Cart')
    .then(r => r.ok ? r.json() : null)
    .then(serverItems => {
        if (!serverItems || serverItems.notAuthenticated) { if (onDone) onDone(false); return; }

        if (serverItems.length > 0) {
            // Server ima stavke — server je istina, zamijeni lokalno
            const serverCart = serverItems.map(si => ({
                id: si.productId, name: si.productName,
                qty: si.quantity, naMjeru: si.naMjeru,
                price: si.price || 0
            }));
            saveLocalCart(serverCart);
            updateCartCount();
            if (onDone) onDone(true);
        } else {
            // Server prazan — gurni lokalne stavke na server (prva sinhronizacija)
            const local = getLocalCart();
            local.filter(x => x.id > 0).forEach(item => syncItemToServer(item));
            if (onDone) onDone(false);
        }
    })
    .catch(() => { if (onDone) onDone(false); });
}

// Family cart
async function addToFamilyCart(productId, name) {
    try {
        const resp = await fetch('/Family/CartAdd', {
            method: 'POST',
            headers: { 'Content-Type': 'application/x-www-form-urlencoded' },
            body: `productId=${productId}&quantity=1`
        });
        if (resp.ok) showToast('Dodano u porodičnu korpu ✓');
        else showToast('Greška pri dodavanju u korpu', 'error');
    } catch {
        showToast('Greška pri dodavanju u korpu', 'error');
    }
}

// Init on DOMContentLoaded
document.addEventListener('DOMContentLoaded', function () {
    initQtyControls();
    updateCartCount();
    initCardQty();
    mergeServerCart(() => { initCardQty(); });

    if (window.isAuthenticated) {
        fetch('/Favorites/Ids')
            .then(function(r) { return r.ok ? r.json() : []; })
            .then(function(ids) { window._favIds = new Set(ids); markFavHearts(); })
            .catch(function() {});
    }
});
