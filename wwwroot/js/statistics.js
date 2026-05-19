// ─────────────────────────────────────────────
// STATUS COLOR MAP
// ─────────────────────────────────────────────

const STATUS_COLORS = {
    active:   '#22c55e',
    inactive: '#a4afff',
    lost:     '#fcd6ac',
    defect:   '#B03020',
    borrowed: '#c5fff8',
};

// Statuses to hide from the cards
const HIDDEN_STATUSES = ['done using', 'replace'];

function statusColor(name) {
    return STATUS_COLORS[name?.toLowerCase()] ?? '#a78bfa';
}

// ─────────────────────────────────────────────
// HELPER — generic fetch
// ─────────────────────────────────────────────

async function apiFetch(url) {
    try {
        const res = await fetch(url);
        if (!res.ok) throw new Error(`HTTP ${res.status}`);
        return await res.json();
    } catch (err) {
        console.error(`Failed to fetch ${url}:`, err);
        return null;
    }
}

// ─────────────────────────────────────────────
// BUILD A SINGLE CARD
// ─────────────────────────────────────────────

function buildCard(card, allStatuses, allSources) {
    const { displayName, total, statusCounts, sourceCounts } = card;

    // Filter out statuses we don't want to show
    const visibleStatuses = allStatuses.filter(s => !HIDDEN_STATUSES.includes(s.toLowerCase()));

    // ── Progress bar segments ──
    const segments = visibleStatuses
        .filter(s => (statusCounts[s] ?? 0) > 0)
        .map(s => {
            const pct = total > 0 ? ((statusCounts[s] / total) * 100).toFixed(1) : 0;
            const color = statusColor(s);
            return `<div class="progress-segment"
                         style="width:${pct}%; background:${color};"
                         title="${s}: ${statusCounts[s]}"></div>`;
        }).join('');

    // ── Status pills ──
    const pills = visibleStatuses.map(s => {
        const count = statusCounts[s] ?? 0;
        const color = statusColor(s);
        return `
            <div class="status-pill">
                <span class="status-dot" style="background:${color};"></span>
                <span>${s}</span>
                <span class="status-count">${count}</span>
            </div>`;
    }).join('');

    // ── Source rows ──
    const activeSources = allSources.filter(s => (sourceCounts[s] ?? 0) > 0);
    let sourceContent;

    if (activeSources.length === 0) {
        sourceContent = `<span class="no-data">No source data</span>`;
    } else {
        const rows = activeSources.map(s => {
            const cnt = sourceCounts[s] ?? 0;
            const pct = total > 0 ? ((cnt / total) * 100).toFixed(1) : 0;
            return `
                <div class="source-item">
                    <span class="source-name" title="${s}">${s}</span>
                    <div class="source-bar-wrap">
                        <div class="source-bar-fill" style="width:${pct}%;"></div>
                    </div>
                    <span class="source-count">${cnt}</span>
                </div>`;
        }).join('');
        sourceContent = `<div class="source-row">${rows}</div>`;
    }

    return `
        <div class="stat-card">
            <div class="card-header">
                <span class="card-title">${displayName}</span>
                <span class="card-total">${total} total</span>
            </div>
            <div class="progress-bar">${total > 0 ? segments : ''}</div>
            <div class="status-row">${pills}</div>
            <hr class="card-divider">
            <div>
                <p class="source-label">Source</p>
                ${sourceContent}
            </div>
        </div>`;
}

// ─────────────────────────────────────────────
// LOAD & RENDER
// ─────────────────────────────────────────────

async function loadStatistics() {
    const data = await apiFetch('/Statistics/GetStatistics');

    const skeleton = document.getElementById('stats-skeleton');
    const grid     = document.getElementById('stats-grid');

    if (!data || !data.cards || data.cards.length === 0) {
        skeleton.remove();
        grid.innerHTML = `<p class="no-data">No statistics data available.</p>`;
        grid.style.display = 'block';
        return;
    }

    const { cards, statuses, sources } = data;

    grid.innerHTML = cards
        .map(card => buildCard(card, statuses, sources))
        .join('');

    // Hide skeleton, show grid
    skeleton.style.opacity    = '0';
    skeleton.style.transition = 'opacity 0.3s ease';
    setTimeout(() => {
        skeleton.remove();
        grid.style.display = 'grid';
    }, 300);
}

// ─────────────────────────────────────────────
// INIT
// ─────────────────────────────────────────────

window.addEventListener('DOMContentLoaded', () => {
    loadStatistics();
});

