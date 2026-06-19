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

function buildCard(card, allStatuses, allSources, hideSources = false) {
    const { displayName, total, statusCounts, sourceCounts } = card;

    const visibleStatuses = allStatuses.filter(s => !HIDDEN_STATUSES.includes(s.toLowerCase()));

    // ── Progress bar segments ──
    const segments = visibleStatuses
        .filter(s => (statusCounts[s] ?? 0) > 0)
        .map(s => {
            const pct = total > 0 ? ((statusCounts[s] / total) * 100).toFixed(1) : 0;
            return `<div class="progress-segment"
                         style="width:${pct}%; background:${statusColor(s)};"
                         title="${s}: ${statusCounts[s]}"></div>`;
        }).join('');

    // ── Status pills ──
    const pills = visibleStatuses.map(s => {
        const count = statusCounts[s] ?? 0;
        return `
            <div class="status-pill">
                <span class="status-dot" style="background:${statusColor(s)};"></span>
                <span>${s}</span>
                <span class="status-count">${count}</span>
            </div>`;
    }).join('');

    // ── Source rows (optional) ──
    let sourceSection = '';
    if (!hideSources) {
        const activeSources = allSources.filter(s => (sourceCounts[s] ?? 0) > 0);
        const sourceContent = activeSources.length === 0
            ? `<span class="no-data">No source data</span>`
            : `<div class="source-row">${activeSources.map(s => {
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
            }).join('')}</div>`;

        sourceSection = `
            <hr class="card-divider">
            <div>
                <p class="source-label">Source</p>
                ${sourceContent}
            </div>`;
    }

    return `
        <div class="stat-card">
            <div class="card-header">
                <span class="card-title">${displayName}</span>
                <span class="card-total">${total} total</span>
            </div>
            <div class="progress-bar">${total > 0 ? segments : ''}</div>
            <div class="status-row">${pills}</div>
            ${sourceSection}
        </div>`;
}

// ─────────────────────────────────────────────
// BUILD THE GRAND TOTAL BANNER CARD
// ─────────────────────────────────────────────

function buildTotalCard(allCards, allStatuses, allSources) {
    const visibleStatuses = allStatuses.filter(s => !HIDDEN_STATUSES.includes(s.toLowerCase()));

    // Aggregate status counts across every card
    const statusTotals = {};
    visibleStatuses.forEach(s => statusTotals[s] = 0);
    allCards.forEach(card => {
        visibleStatuses.forEach(s => {
            statusTotals[s] = (statusTotals[s] ?? 0) + (card.statusCounts[s] ?? 0);
        });
    });

    const grandTotal = Object.values(statusTotals).reduce((a, b) => a + b, 0);

    // Aggregate source counts across every card (excluding PC-Sets which has no sources)
    const sourceTotals = {};
    allSources.forEach(s => sourceTotals[s] = 0);
    allCards.forEach(card => {
        if (!card.sourceCounts) return;
        allSources.forEach(s => {
            sourceTotals[s] = (sourceTotals[s] ?? 0) + (card.sourceCounts[s] ?? 0);
        });
    });

    // ── Progress bar ──
    const segments = visibleStatuses
        .filter(s => statusTotals[s] > 0)
        .map(s => {
            const pct = grandTotal > 0 ? ((statusTotals[s] / grandTotal) * 100).toFixed(1) : 0;
            return `<div class="progress-segment"
                         style="width:${pct}%; background:${statusColor(s)};"
                         title="${s}: ${statusTotals[s]}"></div>`;
        }).join('');

    // ── Status pills ──
    const pills = visibleStatuses.map(s => `
        <div class="status-pill">
            <span class="status-dot" style="background:${statusColor(s)};"></span>
            <span>${s}</span>
            <span class="status-count">${statusTotals[s]}</span>
        </div>`).join('');

    // ── Source totals ──
    const activeSources = allSources.filter(s => (sourceTotals[s] ?? 0) > 0);
    const sourceSection = activeSources.length === 0
        ? ''
        : `
            <hr class="card-divider" style="border-color: rgba(255,255,255,0.15);">
            <div>
                <p class="source-label" style="color: #94a3b8;">Source</p>
                <div class="source-row">${activeSources.map(s => {
                    const cnt = sourceTotals[s];
                    const pct = grandTotal > 0 ? ((cnt / grandTotal) * 100).toFixed(1) : 0;
                    return `
                        <div class="source-item">
                            <span class="source-name" style="color:#475569;" title="${s}">${s}</span>
                            <div class="source-bar-wrap">
                                <div class="source-bar-fill" style="width:${pct}%; background:#6366f1;"></div>
                            </div>
                            <span class="source-count" style="color:#1E293B;">${cnt}</span>
                        </div>`;
                }).join('')}</div>
            </div>`;

    return `
        <div class="stat-card total-card">
            <div class="card-header">
                <span class="card-title">All Inventory</span>
                <div style="display:flex; align-items:center; gap:10px;">
                    <span class="card-total">${grandTotal} total</span>
                    <button class="download-btn" onclick="downloadPDF()">
                        <svg xmlns="http://www.w3.org/2000/svg" width="16" height="16" viewBox="0 0 24 24" fill="none"
                             stroke="currentColor" stroke-width="2" stroke-linecap="round" stroke-linejoin="round">
                            <path d="M21 15v4a2 2 0 0 1-2 2H5a2 2 0 0 1-2-2v-4"/>
                            <polyline points="7 10 12 15 17 10"/>
                            <line x1="12" y1="15" x2="12" y2="3"/>
                        </svg>
                        Download PDF
                    </button>
                </div>
            </div>
            <div class="progress-bar">${grandTotal > 0 ? segments : ''}</div>
            <div class="status-row">${pills}</div>
            ${sourceSection}
        </div>`;
}

// ─────────────────────────────────────────────
// PDF DOWNLOAD
// ─────────────────────────────────────────────

function downloadPDF() {
    const btn = document.querySelector('.download-btn');
    btn.disabled = true;
    btn.textContent = 'Preparing...';

    // Small delay so button state renders before print dialog opens
    setTimeout(() => {
        window.print();
        btn.disabled = false;
        btn.innerHTML = `
            <svg xmlns="http://www.w3.org/2000/svg" width="16" height="16" viewBox="0 0 24 24" fill="none"
                 stroke="currentColor" stroke-width="2" stroke-linecap="round" stroke-linejoin="round">
                <path d="M21 15v4a2 2 0 0 1-2 2H5a2 2 0 0 1-2-2v-4"/>
                <polyline points="7 10 12 15 17 10"/>
                <line x1="12" y1="15" x2="12" y2="3"/>
            </svg>
            Download PDF`;
    }, 100);
}
// ─────────────────────────────────────────────
// LOAD & RENDER
// ─────────────────────────────────────────────

async function loadStatistics() {
    const [data, pcData] = await Promise.all([
        apiFetch('/Statistics/GetStatistics'),
        apiFetch('/Statistics/GetPcSets')
    ]);

    const skeleton  = document.getElementById('stats-skeleton');
    const grid      = document.getElementById('stats-grid');
    const totalWrap = document.getElementById('stats-total');

    if (!data || !data.cards) {
        skeleton.remove();
        grid.innerHTML = `<p class="no-data">No statistics data available.</p>`;
        grid.style.display = 'block';
        return;
    }

    const { cards, statuses, sources } = data;

    // Merge PC-Sets in — flag it so source section is hidden
    const pcCard = pcData?.card ? { ...pcData.card, hideSources: true } : null;
    const allCards = pcCard ? [...cards, pcCard] : [...cards];

    // Grand total banner
    totalWrap.innerHTML = buildTotalCard(allCards, statuses, sources);
    totalWrap.style.display = 'block';

    // Individual cards
    grid.innerHTML = allCards
        .map(card => buildCard(card, statuses, sources, card.hideSources ?? false))
        .join('');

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