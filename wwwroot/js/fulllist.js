const select_item_box = document.getElementById("add-asset-select");
    const selectedi = select_item_box.querySelector(".selected");
    const optionsi = select_item_box.querySelector(".option");
    const selecti = select_item_box.querySelectorAll(".select");
    const status_inputi = document.getElementById("status-item-input");

    select_item_box.addEventListener("click", (a) => {
        a.stopPropagation();
        optionsi.style.display = optionsi.style.display === "none" ? "block" : "none"
    })

    selecti.forEach(select => {
        select.addEventListener("click", () => {
            selectedi.textContent = select.textContent;
            status_inputi.value = select.getAttribute("value");
        });
    });

    document.addEventListener("click", (a) => {
        if (!select_item_box.contains(a.target)) {
            optionsi.style.display = "none";
        }
    });

    const button_overlay = document.querySelector(".newasset");
    const overlay = document.getElementById("overlay");
    const tab = document.querySelectorAll("#overlay-card-header p");
    const item = document.getElementById("add-asset-box");
    const unit = document.getElementById("add-unit-box");
    const save_item = document.getElementById("save-item");
    const save_unit = document.getElementById("save-unit");
    const save_data = document.getElementById("save-data");
    const discard_changes = document.getElementById("discard-data");
    const close = document.querySelectorAll(".discard-changes");
    const back = document.getElementById("goback");
    const cancel_save = document.querySelector(".discard-save");
    const confirm_discard = document.getElementById("confirm-discard-unit");
    const overlayHeader = document.getElementById("overlay-card-header");

    function enableHeader() {
        overlayHeader.classList.remove("overlay-disabled");
    }

    button_overlay.addEventListener("click", (a) => {
        a.preventDefault();
        enableHeader();
        overlay.style.display = "flex";
        item.style.display = "block";
        unit.style.display = "none";
        save_data.style.display = "none";
        discard_changes.style.display = "none";
        initUnitDropdowns();
    })

    tab.forEach(tabs => {
        tabs.addEventListener("click", () => {
            tab.forEach(i => i.classList.remove("active"));
            tabs.classList.add("active");

            if (tabs.id === "item") {
                unit.style.display = "none";
                save_data.style.display = "none";
                item.style.display = "block";
            }
            else if (tabs.id === "unit") {
                item.style.display = "none";
                save_data.style.display = "none";
                unit.style.display = "block";
                initUnitDropdowns();
            }
        });
    });

    let last_view = "item";

    close.forEach(click => {
        click.addEventListener("click", (e) => {
            e.preventDefault();

            if (item.style.display === "block") last_view = "item";
            else if (unit.style.display === "block") last_view = "unit";
            else if (save_data.style.display === "flex") last_view = "save_data";

            if (hasInput()) {
                item.style.display = "none";
                unit.style.display = "none";
                save_data.style.display = "none";
                discard_changes.style.display = "flex";
                overlayHeader.classList.add("overlay-disabled");
            } else {
                resetTabs();
                overlay.style.display = "none";
            }
        });
    });

    cancel_save.addEventListener("click", (e) => {
        e.preventDefault();
        e.stopPropagation();
        save_data.style.display = "none";
        enableHeader();
        if (last_view === "item") item.style.display = "block";
        else if (last_view === "unit") unit.style.display = "block";
    })

    back.addEventListener("click", (e) => {
        e.preventDefault();
        discard_changes.style.display = "none";
        enableHeader();
        if (last_view === "item") item.style.display = "block";
        else if (last_view === "unit") unit.style.display = "block";
        else if (last_view === "save_data") save_data.style.display = "flex";
    })

    function hasInput() {
        const active_form =
            item.style.display === "block" ? item :
                unit.style.display === "block" ? unit : null;

        if (!active_form) return false;

        const hasTyped = [...active_form.querySelectorAll("input:not([type='hidden']):not([readonly])")]
            .some(input => input.value.trim() !== "");

        return hasTyped;
    }

    save_item.addEventListener("click", (e) => {
        e.preventDefault();
        last_view = "item";
        item.style.display = "none";
        unit.style.display = "none";
        save_data.style.display = "flex";
        overlayHeader.classList.add("overlay-disabled");
        makeform("item");
    });

    save_unit.addEventListener("click", (e) => {
        e.preventDefault();
        last_view = "unit";
        unit.style.display = "none";
        item.style.display = "none";
        save_data.style.display = "flex";
        overlayHeader.classList.add("overlay-disabled");
        makeform("unit");
    });

    confirm_discard.addEventListener("click", (a) => {
        a.preventDefault();

        document.querySelectorAll("#add-asset-box input, #add-unit-box input")
            .forEach(input => {
                if (input.type !== "hidden" && !input.readOnly) input.value = "";
            });

        selectedi.textContent = "Inactive";
        status_inputi.value = "inactive";

        document.querySelectorAll('.unit-dropdown').forEach(d => {
            d.querySelector('.unit-search').value = '';
            d.querySelector('.unit-selected-id').value = '';
            d.dataset.selectedId = '';
        });

        resetTabs();
        overlay.style.display = "none";
    })

    function resetTabs() {
        tab.forEach(t => t.classList.remove("active"));
        document.getElementById("item").classList.add("active");
    }

    document.addEventListener("click", (e) => {
        if (!e.target.classList.contains("action-btn")) {
            document.querySelectorAll(".action-menu").forEach(m => m.style.display = "none");
        }
    });

    // ─── table state ────────────────────────────────────────────────────────────
    let allData = [];
    let activeCategory = "All";
    let activeStatus = null;
    let currentPage = 1;
    const rowsPerPage = 20;
    let activeSearch = "";

    const searchInput = document.querySelector(".MCHleft input[name='find']");
    searchInput.addEventListener("input", () => {
        activeSearch = searchInput.value.trim().toLowerCase();
        renderTable();
    });

    function renderTable() {
        const tbody = document.getElementById("table-body");
        tbody.innerHTML = "";

        let filtered = allData;

        if (activeCategory !== "All") {
            filtered = filtered.filter(entry =>
                entry.category.toLowerCase() === activeCategory.toLowerCase()
            );
        }

        if (activeStatus) {
            filtered = filtered.filter(entry =>
                entry.status && entry.status.toLowerCase() === activeStatus.toLowerCase()
            );
        }

        if (activeSearch) {
            filtered = filtered.filter(entry =>
                (entry.tag      ?? "").toLowerCase().includes(activeSearch) ||
                (entry.category ?? "").toLowerCase().includes(activeSearch) ||
                (entry.serial   ?? "").toLowerCase().includes(activeSearch) ||
                (entry.building ?? "").toLowerCase().includes(activeSearch) ||
                (entry.room     ?? "").toLowerCase().includes(activeSearch) ||
                (entry.from     ?? "").toLowerCase().includes(activeSearch) ||
                (entry.status   ?? "").toLowerCase().includes(activeSearch)
            );
        }

        const start = 0;

        filtered.forEach((entry, index) => {
            const row = document.createElement("tr");

            const no = document.createElement("td");
            no.textContent = start + index + 1;
            row.appendChild(no);

            const category = document.createElement("td");
            category.textContent = entry.category ?? "-";
            row.appendChild(category);

            const tag = document.createElement("td");
            tag.textContent = entry.tag ?? "-";
            row.appendChild(tag);

            const serial = document.createElement("td");
            serial.textContent = entry.serial ?? "-";
            row.appendChild(serial);

            const unit_no = document.createElement("td");
            unit_no.textContent = entry.unit_no ?? "-";
            row.appendChild(unit_no);

            const building = document.createElement("td");
            building.textContent = entry.building ?? "-";
            row.appendChild(building);

            const room = document.createElement("td");
            room.textContent = entry.room ?? "-";
            row.appendChild(room);

            const from = document.createElement("td");
            from.textContent = entry.from ?? "-";
            row.appendChild(from);

            const statusTd = document.createElement("td");
            const statusSpan = document.createElement("span");
            statusSpan.textContent = entry.status ?? "-";
            statusSpan.classList.add("status", (entry.status ?? "").toLowerCase());
            statusTd.appendChild(statusSpan);
            row.appendChild(statusTd);

            const actionTd = document.createElement("td");
            const blockedStatuses = ['active', 'borrowed'];
            const isBlocked = blockedStatuses.includes((entry.status ?? '').toLowerCase());

            actionTd.innerHTML = `
                <button class="action-btn edit-btn" type="button">Edit</button>
                <button class="action-btn delete-btn" type="button" ${isBlocked ? 'disabled title="Cannot delete an active or borrowed item"' : ''}>Delete</button>
            `;

            if (!isBlocked) {
                actionTd.querySelector(".delete-btn").addEventListener("click", async () => {
                    if (!confirm(`Delete "${entry.tag ?? "this item"}"?`)) return;
                    const res = await fetch(`/api/action/delete/${entry.type_key}/${entry.id}`, {
                        method: "DELETE"
                    });
                    if (res.ok) {
                        await loadData();
                        showNotification('SUCCESS!', 'Item deleted successfully.');
                    } else {
                        showNotification('FAILED!', 'Failed to delete item.');
                    }
                });
            }
            actionTd.querySelector(".edit-btn").addEventListener("click", () => {
                openEditOverlay(entry);
            });

            row.appendChild(actionTd);
            tbody.appendChild(row);
        });
    }

    // ─── edit overlay ────────────────────────────────────────────────────────────
    function escapeHtml(value) {
        return String(value ?? "")
            .replace(/&/g, "&amp;")
            .replace(/</g, "&lt;")
            .replace(/>/g, "&gt;")
            .replace(/"/g, "&quot;")
            .replace(/'/g, "&#039;");
    }

    function initEditDropdown(modal, config) {
        const dropdown = modal.querySelector(`#${config.id}`);
        const input = dropdown.querySelector(".edit-dropdown-search");
        const hidden = dropdown.querySelector(".edit-dropdown-id");
        const options = dropdown.querySelector(".edit-dropdown-options");
        let selectedName = config.initialName ?? "";
        let mouseDownOnOption = false;

        hidden.value = config.initialId ?? "";
        input.value = selectedName;

        function renderOptions(filter = "") {
            options.innerHTML = "";
            const normalizedFilter = filter.toLowerCase();
            const filtered = config.items.filter(item =>
                (item.name ?? "").toLowerCase().includes(normalizedFilter)
            );

            if (filtered.length === 0) {
                if (config.allowNew && filter.trim()) {
                    const notice = document.createElement("div");
                    notice.classList.add("edit-dropdown-empty");
                    notice.textContent = `"${filter.trim()}" not found — will be created as new entry.`;
                    options.appendChild(notice);
                    hidden.value = `__new__${filter.trim()}`;
                } else {
                    options.innerHTML = '<div class="edit-dropdown-empty">No results</div>';
                }
            }

            filtered.forEach(item => {
                const option = document.createElement("div");
                option.classList.add("edit-dropdown-option");
                option.textContent = item.name;
                option.addEventListener("mousedown", () => {
                    mouseDownOnOption = true;
                });
                option.addEventListener("click", () => {
                    input.value = item.name;
                    selectedName = item.name;
                    hidden.value = item.id;
                    options.style.display = "none";
                    mouseDownOnOption = false;
                });
                options.appendChild(option);
            });

            options.style.display = "block";
        }

        input.addEventListener("focus", () => renderOptions(input.value));
        input.addEventListener("input", () => {
            hidden.value = "";
            renderOptions(input.value);
        });
        input.addEventListener("blur", () => {
            setTimeout(() => {
                if (!mouseDownOnOption) {
                    if (!hidden.value || (!hidden.value.startsWith("__new__") && !parseInt(hidden.value))) {
                        input.value = selectedName;
                        hidden.value = config.initialId ?? "";
                    }
                    options.style.display = "none";
                }
                mouseDownOnOption = false;
            }, 150);
        });
    }

    async function openEditOverlay(entry) {
        const existing = document.getElementById("edit-overlay");
        if (existing) existing.remove();

        const optionsResponse = await fetch("/api/action/edit-options");
        const editOptions = await optionsResponse.json();

        const modal = document.createElement("div");
        modal.id = "edit-overlay";
        modal.style.cssText = `
            position:fixed; top:0; left:0; width:100%; height:100%;
            background:rgba(0,0,0,0.3); display:flex;
            justify-content:center; align-items:center; z-index:99;
        `;

        const isInUnit = entry.unit_no != null;

        modal.innerHTML = `
            <div style="background:white; border-radius:12px; width:420px; overflow:hidden; box-shadow:0 8px 24px rgba(0,0,0,0.15);">
                <div style="background:#282828; padding:14px 16px; display:flex; justify-content:space-between; align-items:center;">
                    <span style="color:white; font-size:14px; font-weight:500;">Edit Item</span>
                    <button id="edit-close-btn" style="background:none; border:none; color:white; font-size:18px; cursor:pointer;">✕</button>
                </div>
                <div style="padding:20px; display:flex; flex-direction:column; gap:14px;">
                    <div>
                        <p style="font-size:12px; color:#686868; margin-bottom:6px;">Tag</p>
                        <input id="edit-tag" class="add-asset-input" style="margin:0;" value="${escapeHtml(entry.tag)}">
                    </div>
                    <div>
                        <p style="font-size:12px; color:#686868; margin-bottom:6px;">Serial Number</p>
                        <input id="edit-serial" class="add-asset-input" style="margin:0;" value="${escapeHtml(entry.serial)}">
                    </div>
                    <div>
                        <p style="font-size:12px; color:#686868; margin-bottom:6px;">Building</p>
                        <div id="edit-building-dropdown" class="edit-dropdown">
                            <input class="add-asset-input edit-dropdown-search" style="margin:0;" placeholder="Search building...">
                            <div class="edit-dropdown-options" style="display:none;"></div>
                            <input type="hidden" class="edit-dropdown-id">
                        </div>
                    </div>
                    <div>
                        <p style="font-size:12px; color:#686868; margin-bottom:6px;">Room</p>
                        <div id="edit-room-dropdown" class="edit-dropdown">
                            <input class="add-asset-input edit-dropdown-search" style="margin:0;" placeholder="Search room...">
                            <div class="edit-dropdown-options" style="display:none;"></div>
                            <input type="hidden" class="edit-dropdown-id">
                        </div>
                    </div>
                    <div>
                        <p style="font-size:12px; color:#686868; margin-bottom:6px;">From</p>
                        <div id="edit-from-dropdown" class="edit-dropdown">
                            <input class="add-asset-input edit-dropdown-search" style="margin:0;" placeholder="Search source...">
                            <div class="edit-dropdown-options" style="display:none;"></div>
                            <input type="hidden" class="edit-dropdown-id">
                        </div>
                    </div>
                    <div>
                        <p style="font-size:12px; color:#686868; margin-bottom:6px;">Status</p>
                        <select id="edit-status" class="add-asset-input" style="margin:0; font-size:14px;">
                            <option value="active"   ${(entry.status ?? '').toLowerCase() === 'active'   ? 'selected' : ''}>Active</option>
                            ${!isInUnit ? `
                            <option value="inactive" ${(entry.status ?? '').toLowerCase() === 'inactive' ? 'selected' : ''}>Inactive</option>
                            ` : ''}
                            <option value="defect"   ${(entry.status ?? '').toLowerCase() === 'defect'   ? 'selected' : ''}>Defect</option>
                        </select>
                        ${isInUnit ? `<p style="font-size:11px; color:#888; margin-top:4px;">This item is part of a unit — Inactive is not available.</p>` : ''}
                    </div>
                </div>
                <div style="padding:0 20px 20px; display:flex; gap:10px; justify-content:flex-end;">
                    <button id="edit-cancel-btn" style="padding:9px 20px; border-radius:8px; border:1px solid #ddd; background:white; font-size:13px; cursor:pointer;">Cancel</button>
                    <button id="edit-save-btn"   style="padding:9px 20px; border-radius:8px; border:none; background:#282828; color:white; font-size:13px; cursor:pointer;">Save</button>
                </div>
            </div>
        `;

        document.body.appendChild(modal);

        initEditDropdown(modal, {
            id: "edit-building-dropdown",
            items: editOptions.buildings ?? [],
            initialId: entry.building_id,
            initialName: entry.building
        });
        initEditDropdown(modal, {
            id: "edit-room-dropdown",
            items: editOptions.rooms ?? [],
            initialId: entry.room_id,
            initialName: entry.room
        });
        initEditDropdown(modal, {
            id: "edit-from-dropdown",
            items: editOptions.froms ?? [],
            initialId: entry.from_id,
            initialName: entry.from,
            allowNew: true
        });

        document.getElementById("edit-close-btn").addEventListener("click", () => modal.remove());
        document.getElementById("edit-cancel-btn").addEventListener("click", () => modal.remove());
        modal.addEventListener("click", (e) => { if (e.target === modal) modal.remove(); });

        document.getElementById("edit-save-btn").addEventListener("click", async () => {
            const selectedStatus = document.getElementById("edit-status").value;
            if (selectedStatus === "defect") {
                openDefectRemarks(entry, modal);
                return;
            }
            await saveEdit(entry, modal);
        });
    }

    function openDefectRemarks(entry, editModal) {
        const existing = document.getElementById("defect-remarks-overlay");
        if (existing) existing.remove();

        const now = new Date();
        const localDate = now.toLocaleDateString("en-CA");

        const popup = document.createElement("div");
        popup.id = "defect-remarks-overlay";
        popup.style.cssText = `
            position:fixed; top:0; left:0; width:100%; height:100%;
            background:rgba(0,0,0,0.4); display:flex;
            justify-content:center; align-items:center; z-index:100;
        `;

        popup.innerHTML = `
            <div style="background:white; border-radius:12px; width:380px;
                        box-shadow:0 8px 24px rgba(0,0,0,0.18); overflow:hidden;">
                <div style="background:#991B1B; padding:14px 16px; display:flex;
                            justify-content:space-between; align-items:center;">
                    <span style="color:white; font-size:14px; font-weight:500;">Mark as Defect</span>
                    <button id="defect-close-btn"
                            style="background:none; border:none; color:white;
                                   font-size:18px; cursor:pointer;">✕</button>
                </div>
                <div style="padding:20px; display:flex; flex-direction:column; gap:14px;">
                    <div>
                        <p style="font-size:12px; color:#686868; margin-bottom:6px;">Item</p>
                        <p style="font-size:13px; font-weight:500; color:#282828;">
                            ${escapeHtml(entry.tag)} — ${escapeHtml(entry.category)}
                        </p>
                    </div>
                    <div>
                        <p style="font-size:12px; color:#686868; margin-bottom:6px;">Date</p>
                        <p style="font-size:13px; color:#282828;">${localDate}</p>
                    </div>
                    <div>
                        <p style="font-size:12px; color:#686868; margin-bottom:6px;">
                            Remarks <span style="color:#991B1B;">*</span>
                        </p>
                        <textarea id="defect-remarks-text"
                            style="width:100%; height:90px; border:1px solid #ddd;
                                   border-radius:8px; padding:10px; font-size:13px;
                                   resize:none; font-family:inherit; box-sizing:border-box;"
                            placeholder="Describe the defect..."></textarea>
                        <p id="defect-remarks-error"
                           style="color:#991B1B; font-size:11px; margin-top:4px; display:none;">
                            Remarks is required.
                        </p>
                    </div>
                </div>
                <div style="padding:0 20px 20px; display:flex; gap:10px; justify-content:flex-end;">
                    <button id="defect-back-btn"
                            style="padding:9px 20px; border-radius:8px; border:1px solid #ddd;
                                   background:white; font-size:13px; cursor:pointer;">Back</button>
                    <button id="defect-confirm-btn"
                            style="padding:9px 20px; border-radius:8px; border:none;
                                   background:#991B1B; color:white; font-size:13px; cursor:pointer;">
                        Confirm Defect
                    </button>
                </div>
            </div>
        `;

        document.body.appendChild(popup);

        document.getElementById("defect-close-btn").addEventListener("click", () => popup.remove());
        document.getElementById("defect-back-btn").addEventListener("click", () => popup.remove());

        document.getElementById("defect-confirm-btn").addEventListener("click", async () => {
            const remarks = document.getElementById("defect-remarks-text").value.trim();
            if (!remarks) {
                document.getElementById("defect-remarks-error").style.display = "block";
                return;
            }

            const editSaved = await saveEdit(entry, editModal);
            if (!editSaved) { popup.remove(); return; }

            const defectRes = await fetch("/api/action/defect-info", {
                method: "POST",
                headers: { "Content-Type": "application/json" },
                body: JSON.stringify({
                    date:   now.toISOString(),
                    text:   remarks,
                    type:   entry.type_key,
                    itemId: entry.id
                })
            });

            if (!defectRes.ok) {
                showNotification('FAILED!', 'Item status updated but failed to save defect remarks.');
            }

            popup.remove();
            await loadData();
        });
    }

    async function saveEdit(entry, modal) {
        const rawFromId = modal.querySelector("#edit-from-dropdown .edit-dropdown-id").value;

        const payload = {
            tag:        document.getElementById("edit-tag").value,
            serial:     document.getElementById("edit-serial").value,
            buildingId: parseInt(modal.querySelector("#edit-building-dropdown .edit-dropdown-id").value) || null,
            roomId:     parseInt(modal.querySelector("#edit-room-dropdown .edit-dropdown-id").value) || null,
            fromId:     rawFromId.startsWith("__new__") ? null : (parseInt(rawFromId) || null),
            newFrom:    rawFromId.startsWith("__new__") ? rawFromId.replace("__new__", "") : null,
            status:     document.getElementById("edit-status").value
        };

        const res = await fetch(`/api/action/edit/${entry.type_key}/${entry.id}`, {
            method: "PUT",
            headers: { "Content-Type": "application/json" },
            body: JSON.stringify(payload)
        });

        if (!res.ok) {
            showNotification('FAILED!', 'Failed to update item.');
            return false;
        }

        modal.remove();
        showNotification('SUCCESS!', 'Item updated successfully.');
        await loadData();
        return true;
    }

    // ─── add item / unit ─────────────────────────────────────────────────────────
    let pendingPayload = null;
    let pendingType = null;

    async function makeform(type) {
        if (type === "item") {
            const typeField     = resolveUnitField('#add-asset-box .unit-dropdown[data-column="type"] .unit-selected-id');
            const buildingField = resolveUnitField('#add-asset-box .unit-dropdown[data-column="building"] .unit-selected-id');
            const roomField     = resolveUnitField('#add-asset-box .unit-dropdown[data-column="room"] .unit-selected-id');
            const fromField     = resolveUnitField('#add-asset-box .unit-dropdown[data-column="from"] .unit-selected-id');

            const typeValue = typeField.newName ?? typeField.id?.toString() ?? '';

            pendingPayload = {
                type:        typeValue,
                tag:         document.querySelector("#add-asset-box input[name='tag']").value,
                serial:      document.querySelector("#add-asset-box input[name='serial']").value,
                status:      document.getElementById("status-item-input").value,
                fromId:      fromField.id,
                newFrom:     fromField.newName,
                buildingId:  buildingField.id,
                newBuilding: buildingField.newName,
                roomId:      roomField.id,
                newRoom:     roomField.newName,
            };
            pendingType = "item";
        }
        else if (type === "unit") {
            const building = resolveUnitField('#add-unit-box .unit-dropdown[data-column="building"] .unit-selected-id');
            const room     = resolveUnitField('#add-unit-box .unit-dropdown[data-column="room"] .unit-selected-id');

            const payload = {
                tag:         document.getElementById("unit-no").value,
                sysunitId:   parseInt(document.querySelector('#add-unit-box .unit-dropdown[data-column="sysunit"] .unit-selected-id').value) || null,
                buildingId:  building.id,
                newBuilding: building.newName,
                roomId:      room.id,
                newRoom:     room.newName,
                monitorId:   parseInt(document.querySelector('#add-unit-box .unit-dropdown[data-column="monitor"] .unit-selected-id').value) || null,
                keyboardId:  parseInt(document.querySelector('#add-unit-box .unit-dropdown[data-column="keyboard"] .unit-selected-id').value) || null,
                mouseId:     parseInt(document.querySelector('#add-unit-box .unit-dropdown[data-column="mouse"] .unit-selected-id').value) || null,
                lanId:       parseInt(document.querySelector('#add-unit-box .unit-dropdown[data-column="lan"] .unit-selected-id').value) || null,
                avrId:       parseInt(document.querySelector('#add-unit-box .unit-dropdown[data-column="avrs"] .unit-selected-id').value) || null,
                hdmiId:      parseInt(document.querySelector('#add-unit-box .unit-dropdown[data-column="hdmi"] .unit-selected-id').value) || null,
                powercordId: parseInt(document.querySelector('#add-unit-box .unit-dropdown[data-column="powercord"] .unit-selected-id').value) || null,
                powercordCpuId: parseInt(document.querySelector('#add-unit-box .unit-dropdown[data-column="powercordcpu"] .unit-selected-id').value) || null,  // ← add
            };

            const hasUnit     = !!payload.sysunitId;
            const hasBuilding = !!(payload.buildingId || payload.newBuilding);
            const hasRoom     = !!(payload.roomId || payload.newRoom);
                    
            if (!hasUnit || !hasBuilding || !hasRoom) {
                showNotification('DENIED!', 'Unit, Building, and Room are required.');
                save_data.style.display = "none";
                enableHeader();
                unit.style.display = "block";
                return;
            }

            pendingPayload = payload;
            pendingType = "unit";
        }
    }

    // ─── single confirm-save listener ────────────────────────────────────────────
    document.getElementById("confirm-save-unit").addEventListener("click", async () => {
        if (!pendingPayload || !pendingType) return;

        const url = pendingType === "item"
            ? "/api/inventory/additem"
            : "/api/registerunit/addunit";

        showSaveLoading(true);
        const response = await fetch(url, {
            method: "POST",
            headers: { "Content-Type": "application/json" },
            body: JSON.stringify(pendingPayload)
        });
        showSaveLoading(false);

        if (response.ok) {
            if (pendingType === "item") {
                document.querySelector("#add-asset-box input[name='tag']").value = "";
                document.querySelector("#add-asset-box input[name='serial']").value = "";
                selectedi.textContent = "Inactive";
                status_inputi.value = "inactive";
            }

            document.querySelectorAll('#add-unit-box .unit-dropdown, #add-asset-box .unit-dropdown').forEach(d => {
                d.querySelector('.unit-search').value = '';
                d.querySelector('.unit-selected-id').value = '';
                d.dataset.selectedId = '';
            });

            pendingPayload = null;
            pendingType = null;
            overlay.style.display = "none";
            resetTabs();
            showNotification('SUCCESS!', `${pendingType === "item" ? "Item" : "Unit"} saved successfully.`);
            await loadData();
        } else {
            showNotification('FAILED!', `Failed to save ${pendingType}.`);
        }
    });

    // ─── categories ──────────────────────────────────────────────────────────────
    async function loadCategories() {
        const categories = document.getElementById("category");
        const response = await fetch("/api/inventory/categories");
        const data = await response.json();
        categories.innerHTML = "";

        const allDiv = document.createElement("div");
        allDiv.textContent = "All";
        allDiv.classList.add("active-category");
        allDiv.addEventListener("click", () => {
            document.querySelectorAll("#category div").forEach(d => d.classList.remove("active-category"));
            allDiv.classList.add("active-category");
            activeCategory = "All";
            currentPage = 1;
            renderTable();
        });
        categories.appendChild(allDiv);

        data.forEach(categ => {
            const div = document.createElement("div");
            div.textContent = categ.display_name;
            div.addEventListener("click", () => {
                document.querySelectorAll("#category div").forEach(d => d.classList.remove("active-category"));
                div.classList.add("active-category");
                activeCategory = categ.display_name;
                currentPage = 1;
                renderTable();
            });
            categories.appendChild(div);
        });
    }

    // ─── load data ───────────────────────────────────────────────────────────────
    async function loadData() {
        const response = await fetch("/api/inventory/list");
        allData = await response.json();
        renderTable();
    }

    // ─── status filter buttons ───────────────────────────────────────────────────
    document.querySelectorAll(".MCHleft .active, .MCHleft .inactive, .MCHleft .defect, .MCHleft .borrow").forEach(btn => {
        btn.addEventListener("click", () => {
            const statusMap = {
                "active":   "active",
                "inactive": "inactive",
                "defect":   "defect",
                "borrow":   "borrowed"
            };
            const clicked = btn.textContent.trim().toLowerCase();
            const mapped = statusMap[clicked] ?? clicked;

            if (activeStatus === mapped) {
                activeStatus = null;
                btn.classList.remove("active-status");
            } else {
                document.querySelectorAll(".MCHleft .active, .MCHleft .inactive, .MCHleft .defect, .MCHleft .borrow")
                    .forEach(b => b.classList.remove("active-status"));
                activeStatus = mapped;
                btn.classList.add("active-status");
            }
            renderTable();
        });
    });

    // ─── unit dropdowns ──────────────────────────────────────────────────────────
    async function initUnitDropdowns() {
        const unitNoField = document.getElementById('unit-no');
        if (unitNoField) {
            try {
                const idRes = await fetch('/api/registerunit/nextid');
                const idData = await idRes.json();
                unitNoField.value = String(idData.nextId).padStart(3, '0');
            } catch {
                unitNoField.value = '';
            }
        }

        const dropdowns = document.querySelectorAll('.unit-dropdown');

        for (const dropdown of dropdowns) {
            const column      = dropdown.dataset.column;
            const searchInput = dropdown.querySelector('.unit-search');
            const optionsDiv  = dropdown.querySelector('.unit-dropdown-options');
            const hiddenInput = dropdown.querySelector('.unit-selected-id');

            const newSearchInput = searchInput.cloneNode(true);
            searchInput.parentNode.replaceChild(newSearchInput, searchInput);

            let debounceTimer = null;

            async function fetchAndRender(query = '') {
                try {
                    const res = await fetch(
                        `/api/unitsearch/available/${column}?q=${encodeURIComponent(query)}`
                    );
                    const items = await res.json();
                    renderOptions(query, items);
                } catch {
                    optionsDiv.innerHTML = '<div class="unit-option-empty">Failed to load</div>';
                    optionsDiv.style.display = 'block';
                }
            }

            function renderOptions(filter, items) {
                optionsDiv.innerHTML = '';
                const trimmed    = filter.trim();
                const exactMatch = items.some(
                    i => (i.tag ?? '').toLowerCase() === trimmed.toLowerCase()
                );

                if (trimmed && !exactMatch) {
                    if (column === 'building' || column === 'room' || column === 'from' || column === 'type') {
                        const notice = document.createElement('div');
                        notice.classList.add('unit-option-empty');
                        notice.textContent = `"${trimmed}" not found — will be created as new ${column}.`;
                        hiddenInput.value           = `__new__${trimmed}`;
                        dropdown.dataset.selectedId = `__new__${trimmed}`;
                        optionsDiv.appendChild(notice);
                    } else {
                        const notice = document.createElement('div');
                        notice.classList.add('unit-option-empty');
                        notice.textContent = 'No items found';
                        hiddenInput.value           = '';
                        dropdown.dataset.selectedId = '';
                        optionsDiv.appendChild(notice);
                    }
                } else if (items.length === 0 && !trimmed) {
                    optionsDiv.innerHTML =
                        '<div class="unit-option-empty">Type to search...</div>';
                }

                items.forEach(item => {
                    const div = document.createElement('div');
                    div.classList.add('unit-option');
                    div.textContent = item.tag;
                    div.addEventListener('click', () => {
                        newSearchInput.value = item.tag;
                        hiddenInput.value           = column === 'type' ? item.tag : item.id;
                        dropdown.dataset.selectedId = column === 'type' ? item.tag : item.id;
                        optionsDiv.style.display    = 'none';
                    });
                    optionsDiv.appendChild(div);
                });

                optionsDiv.style.display = 'block';
            }

            newSearchInput.addEventListener('focus', () => {
                fetchAndRender(newSearchInput.value);
            });

            newSearchInput.addEventListener('input', () => {
                hiddenInput.value           = '';
                dropdown.dataset.selectedId = '';

                clearTimeout(debounceTimer);
                debounceTimer = setTimeout(() => {
                    fetchAndRender(newSearchInput.value);
                }, 250);
            });

            document.addEventListener('click', (e) => {
                if (!dropdown.contains(e.target)) {
                    optionsDiv.style.display = 'none';
                }
            });
        }
    }

    // ─── resolve building/room/from/type __new__ values ─────────────────────────
    function resolveUnitField(selector) {
        const el = document.querySelector(selector);
        const value = el ? el.value : '';

        if (!value) return { id: null, newName: null };

        if (value.startsWith("__new__")) {
            return { id: null, newName: value.replace("__new__", "") };
        }

        return { id: parseInt(value) || value, newName: null };
    }

    function showSaveLoading(show) {
        let loader = document.getElementById("save-loading-overlay");

        if (show) {
            if (!loader) {
                loader = document.createElement("div");
                loader.id = "save-loading-overlay";
                loader.style.cssText = `
                    position: absolute;
                    inset: 0;
                    background: rgba(255,255,255,0.85);
                    display: flex;
                    flex-direction: column;
                    align-items: center;
                    justify-content: center;
                    gap: 12px;
                    border-radius: 8px;
                    z-index: 10;
                `;
                loader.innerHTML = `
                    <div style="
                        width: 28px; height: 28px;
                        border: 3px solid #E3E3E3;
                        border-top-color: #282828;
                        border-radius: 50%;
                        animation: spin 0.7s linear infinite;
                    "></div>
                    <p style="font-size: 13px; color: #686868; margin: 0;">Saving...</p>
                `;

                if (!document.getElementById("spin-keyframe")) {
                    const style = document.createElement("style");
                    style.id = "spin-keyframe";
                    style.textContent = `@keyframes spin { to { transform: rotate(360deg); } }`;
                    document.head.appendChild(style);
                }

                document.getElementById("save-data").style.position = "relative";
                document.getElementById("save-data").appendChild(loader);
            }
            loader.style.display = "flex";
        } else {
            if (loader) loader.style.display = "none";
        }
    }

    // ─── notifications ───────────────────────────────────────────────────────────
    function showNotification(title, message, duration = 3000) {
        const card = document.createElement('div');
        card.className = 'notification-card';
        card.innerHTML = `
            <span class="corner tl"></span>
            <span class="corner tr"></span>
            <span class="corner bl"></span>
            <span class="corner br"></span>
            <p class="notif-title">${title}</p>
            <hr>
            <p class="notif-message">${message}</p>
        `;

        document.body.appendChild(card);
        repositionNotifs();

        requestAnimationFrame(() => {
            requestAnimationFrame(() => card.classList.add('show'));
        });

        function dismiss() {
            card.classList.remove('show');
            card.classList.add('hide');
            card.addEventListener('transitionend', () => {
                card.remove();
                repositionNotifs();
            }, { once: true });
        }

        card.addEventListener('click', dismiss);
        setTimeout(dismiss, duration);
    }

    function repositionNotifs() {
        const cards = document.querySelectorAll('.notification-card');
        let offset = 70;
        cards.forEach(c => {
            c.style.top = offset + 'px';
            offset += c.offsetHeight + 10;
        });
    }

    // ─── init ────────────────────────────────────────────────────────────────────
    window.addEventListener("DOMContentLoaded", () => {
        Promise.all([
            loadCategories(),
            loadData()
        ]).finally(() => {
            hideSkeleton();
        });
    });

    function hideSkeleton() {
        const skeleton = document.getElementById('skeleton-overlay');
        const maincontent = document.getElementById('main-content');
        if (skeleton) {
            skeleton.style.opacity = '0';
            skeleton.style.transition = 'opacity 0.3s ease';
            maincontent.style.backgroundColor = 'white';
            maincontent.style.boxShadow = '0 3px 7px 0 rgba(0, 0, 0, .25)';
            maincontent.style.border = '.6px solid #DCDCDD';
            setTimeout(() => {
                skeleton.remove();
                document.getElementById('main-content-header').style.display = 'flex';
                document.getElementById('main-content-categories').style.display = 'block';
                document.getElementById('table').style.display = 'block';
                document.getElementById('hr-top').style.display = 'block';
                document.getElementById('hr-bottom').style.display = 'block';
            }, 300);
        }
    }