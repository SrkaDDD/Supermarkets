// NaPoPustu.me – Consumer JS

// Toast notifications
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
}

function removeFromLocalCart(productId) {
    const cart = getLocalCart().filter(x => x.id !== productId);
    saveLocalCart(cart);
    updateCartCount();
}

function updateCartCount() {
    const cart = getLocalCart();
    const count = cart.reduce((s, x) => s + (x.qty || 1), 0);
    document.querySelectorAll('.cart-count').forEach(el => {
        el.textContent = count;
        el.style.display = count > 0 ? '' : 'none';
    });
}

// Init on DOMContentLoaded
document.addEventListener('DOMContentLoaded', function () {
    initQtyControls();
    updateCartCount();
});
