const editBtn = document.getElementById('edit-grid-btn');
const pullOutBtn = document.getElementById('pull-out-btn');
const table = document.querySelector('table.units');
const searchInput = document.getElementById('searchInput');
const overlay = document.getElementById('popup-overlay');
const popupInput = document.getElementById('popup-input');
const popupConfirm = document.getElementById('popup-confirm');
const popupCancel = document.getElementById('popup-cancel');

// Confirmation modal
const confirmOverlay = document.getElementById('confirm-overlay');
const confirmMessage = document.getElementById('confirm-message');
const confirmYes = document.getElementById('confirm-yes');
const confirmNo = document.getElementById('confirm-no');

let editMode = false;
let pullOutMode = false;
let dragSrc = null;
let dragColIndex = null;
let activeTd = null;

// ── Confirmation modal ────────────────────────────────────────
function showConfirm(message, onConfirm) {
  confirmMessage.textContent = message;
  confirmOverlay.classList.add('active');

  const cleanup = () => {
    confirmOverlay.classList.remove('active');
    confirmYes.removeEventListener('click', onYes);
    confirmNo.removeEventListener('click', onNo);
    confirmOverlay.removeEventListener('click', onOutside);
  };

  const onYes = () => { cleanup(); onConfirm(); };
  const onNo = () => cleanup();
  const onOutside = e => { if (e.target === confirmOverlay) cleanup(); };

  confirmYes.addEventListener('click', onYes);
  confirmNo.addEventListener('click', onNo);
  confirmOverlay.addEventListener('click', onOutside);
}

// ── Edit / drag mode ──────────────────────────────────────────
editBtn.addEventListener('click', () => {
  if (pullOutMode) {
    pullOutMode = false;
    pullOutBtn.classList.remove('active-edit');
    table.querySelectorAll('tbody td').forEach(td => td.classList.remove('pullout-mode', 'pulled-out'));
  }

  editMode = !editMode;
  editBtn.classList.toggle('active-edit', editMode);
  const cells = table.querySelectorAll('tbody td');
  cells.forEach(td => {
    if (editMode) {
      if (!td.classList.contains('no-drag')) {
        td.setAttribute('draggable', 'true');
        td.classList.add('draggable');
      }
    } else {
      td.removeAttribute('draggable');
      td.classList.remove('draggable', 'drag-over');
    }
  });
});

table.addEventListener('dragstart', e => {
  const td = e.target.closest('td');
  if (!td || !editMode) return;
  dragSrc = td;
  dragColIndex = td.cellIndex;
  td.classList.add('dragging');
});

table.addEventListener('dragend', e => {
  const td = e.target.closest('td');
  if (!td) return;
  td.classList.remove('dragging');
  table.querySelectorAll('td').forEach(c => c.classList.remove('drag-over'));
});

table.addEventListener('dragover', e => {
  e.preventDefault();
  const td = e.target.closest('td');
  if (!td || !editMode || td === dragSrc) return;
  if (td.cellIndex !== dragColIndex) return;
  table.querySelectorAll('td').forEach(c => c.classList.remove('drag-over'));
  td.classList.add('drag-over');
});

table.addEventListener('drop', e => {
  e.preventDefault();
  const td = e.target.closest('td');
  if (!td || !editMode || td === dragSrc) return;
  if (td.cellIndex !== dragColIndex) return;

  showConfirm('Swap these values?', async () => {
    const srcHTML = dragSrc.innerHTML;
    const destHTML = td.innerHTML;
    const srcPulled = dragSrc.classList.contains('pulled-out');
    const destPulled = td.classList.contains('pulled-out');

    dragSrc.innerHTML = destHTML;
    td.innerHTML = srcHTML;

    dragSrc.classList.toggle('pulled-out', destPulled);
    dragSrc.style.textAlign = destPulled ? 'center' : '';
    td.classList.toggle('pulled-out', srcPulled);
    td.style.textAlign = srcPulled ? 'center' : '';

    table.querySelectorAll('td').forEach(c => c.classList.remove('drag-over'));

    const unitAId = parseInt(dragSrc.closest('tr').dataset.unitId);
    const unitBId = parseInt(td.closest('tr').dataset.unitId);
    const headers = [...table.querySelectorAll('thead th')];
    const column = headers[dragColIndex].textContent.trim().toLowerCase();

    await fetch('/api/unit/swap', {
      method: 'POST',
      headers: { 'Content-Type': 'application/json' },
      body: JSON.stringify({ unitAId, unitBId, column })
    });
  });
});

// ── Pull-out mode ─────────────────────────────────────────────
pullOutBtn.addEventListener('click', () => {
  if (editMode) {
    editMode = false;
    editBtn.classList.remove('active-edit');
    table.querySelectorAll('tbody td').forEach(td => {
      td.removeAttribute('draggable');
      td.classList.remove('draggable', 'drag-over');
    });
  }

  pullOutMode = !pullOutMode;
  pullOutBtn.classList.toggle('active-edit', pullOutMode);
  const cells = table.querySelectorAll('tbody td');
  cells.forEach(td => td.classList.toggle('pullout-mode', pullOutMode));
});

// ── Cell click (pull-out) ─────────────────────────────────────
table.addEventListener('click', e => {
  const td = e.target.closest('td');
  if (!td) return;

  if (e.target.classList.contains('plus-icon')) {
    openPopup(td);
    return;
  }

  if (!pullOutMode) return;
  if (td.classList.contains('no-drag')) return;
  if (td.classList.contains('pulled-out')) return;

  showConfirm('Pull out this value?', async () => {
    td.dataset.original = td.innerHTML;
    td.innerHTML = '<span class="plus-icon">+</span>';
    td.classList.add('pulled-out');

    const unitId = parseInt(td.closest('tr').dataset.unitId);
    const headers = [...table.querySelectorAll('thead th')];
    const column = headers[td.cellIndex].textContent.trim().toLowerCase();

    await fetch('/api/unit/pullout', {
      method: 'POST',
      headers: { 'Content-Type': 'application/json' },
      body: JSON.stringify({ unitId, column })
    });
  });
});

// ── Value popup ───────────────────────────────────────────────
function openPopup(td) {
  activeTd = td;
  popupInput.value = '';
  popupInput.style.display = 'block';
  overlay.classList.add('active');
  popupInput.focus();
}

function confirmValue() {
  const val = popupInput.value.trim();
  if (val && activeTd) {
    activeTd.innerHTML = '';
    activeTd.textContent = val;
    activeTd.classList.remove('pulled-out');
    activeTd.style.textAlign = '';
    delete activeTd.dataset.original;
  }
  closePopup();
}

function closePopup() {
  overlay.classList.remove('active');
  activeTd = null;
  popupInput.value = '';
  popupInput.style.display = 'block';
  const select = document.getElementById('popup-select');
  if (select) select.remove();
}

popupConfirm.addEventListener('click', confirmValue);
popupCancel.addEventListener('click', closePopup);

popupInput.addEventListener('keydown', e => {
  if (e.key === 'Enter') confirmValue();
  if (e.key === 'Escape') closePopup();
});

overlay.addEventListener('click', e => {
  if (e.target === overlay) closePopup();
});

// ── Search filter ─────────────────────────────────────────────
searchInput.addEventListener('input', () => {
  const query = searchInput.value.trim().toLowerCase();
  const rows = table.querySelectorAll('tbody tr');

  rows.forEach(row => {
    if (!query) {
      row.style.display = '';
      return;
    }
    const match = Array.from(row.querySelectorAll('td')).some(td =>
      td.innerText.trim().toLowerCase().includes(query)
    );
    row.style.display = match ? '' : 'none';
  });
});

// ── Load units ────────────────────────────────────────────────
async function loadUnits() {
  const response = await fetch("/api/unit/list");
  const data = await response.json();
  const tbody = document.querySelector("table.units tbody");
  tbody.innerHTML = "";

  data.forEach(u => {
    const row = document.createElement("tr");
    row.dataset.unitId = u.id;

    function makeCell(tag, status, noDrag = false) {
      const td = document.createElement("td");
      if (noDrag) td.classList.add("no-drag");
      if (tag) {
        td.innerHTML = `${tag} <span class="status-dot ${status ? status.toLowerCase() : ''}"></span>`;
      } else {
        td.innerHTML = `<span class="plus-icon">+</span>`;
        td.classList.add('pulled-out');
      }
      return td;
    }

    row.appendChild(Object.assign(document.createElement("td"), { textContent: u.pc_set, className: "no-drag" }));
    row.appendChild(Object.assign(document.createElement("td"), { textContent: u.room ?? "-", className: "no-drag" }));
    row.appendChild(makeCell(u.monitor, u.monitor_status));
    row.appendChild(makeCell(u.keyboard, u.keyboard_status));
    row.appendChild(makeCell(u.mouse, u.mouse_status));
    row.appendChild(makeCell(u.lan, u.lan_status));
    row.appendChild(makeCell(u.avr, u.avr_status));
    row.appendChild(makeCell(u.hdmi, u.hdmi_status));
    row.appendChild(makeCell(u.powercord, u.powercord_status));

    tbody.appendChild(row);
  });
}
loadUnits();