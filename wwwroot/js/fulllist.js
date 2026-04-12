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
  if(!select_item_box.contains(a.target)) {
    optionsi.style.display="none";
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
})

tab.forEach(tabs => {
  tabs.addEventListener("click", () => {
    tab.forEach(i => i.classList.remove("active"));
    tabs.classList.add("active");
    
    if(tabs.id === "item") {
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
  click.addEventListener("click", (a) => {
    a.preventDefault();
        
    if(item.style.display === "block") last_view = "item";
    else if(unit.style.display === "block") last_view = "unit";
    else if(save_data.style.display === "flex") last_view = "save_data";
  });
});

cancel_save.addEventListener("click", (e) => {
  e.preventDefault();
  e.stopPropagation();
  save_data.style.display = "none";
  enableHeader();
  if(last_view === "item") item.style.display = "block";
  else if(last_view === "unit") unit.style.display = "block";
})

back.addEventListener("click", (e) => {
  e.preventDefault();
  discard_changes.style.display = "none";
  enableHeader();
  if(last_view === "item") item.style.display = "block";
  else if(last_view === "unit") unit.style.display = "block";
  else if(last_view === "save_data") save_data.style.display = "flex";
})

function hasInput() {
  const active_form = 
        item.style.display === "block" ? item :
        unit.style.display === "block" ? unit : null;
  
  if(!active_form) return false;
  
  //  removed selectedu reference
  const hasTyped = [...active_form.querySelectorAll("input:not([type='hidden']):not([readonly])")]
                    .some(input => input.value.trim() !== "");

  return hasTyped;
}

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

//  removed old select_unit_box, selectedu, optionsu, selectu, status_inputu code

confirm_discard.addEventListener("click", (a) => {
  a.preventDefault();
  
  document.querySelectorAll("#add-asset-box input, #add-unit-box input")
    .forEach(input => {
      if(input.type !== "hidden" && !input.readOnly) input.value = "";
    });
  
  //  removed selectedu reset
  selectedi.textContent = "Inactive";
  status_inputi.value = "inactive";

  //  reset unit dropdowns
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

let allData = [];
let activeCategory = "All";
let activeStatus = null;
let currentPage = 1;
const rowsPerPage = 20;

function renderTable() {
    const tbody = document.getElementById("table-body");
    tbody.innerHTML = "";

    let filtered = allData;

    if (activeCategory !== "All") {
        filtered = filtered.filter(entry =>
            entry.item.category.toLowerCase() === activeCategory.toLowerCase()
        );
    }

    if (activeStatus) {
        filtered = filtered.filter(entry =>
            entry.item.status.toLowerCase() === activeStatus.toLowerCase()
        );
    }

    const start = (currentPage - 1) * rowsPerPage;
    const end = start + rowsPerPage;
    const paginatedData = filtered.slice(start, end);

    paginatedData.forEach((entry, index) => {
        const d = entry.item;
        const row = document.createElement("tr");

        const no = document.createElement("td");
        no.textContent = start + index + 1;
        row.appendChild(no);

        const category = document.createElement("td");
        category.textContent = d.category.charAt(0).toUpperCase() + d.category.slice(1).toLowerCase();
        row.appendChild(category);

        const tag = document.createElement("td");
        tag.textContent = d.tag;
        row.appendChild(tag);

        const serial = document.createElement("td");
        serial.textContent = d.serial;
        row.appendChild(serial);

        const unit_no = document.createElement("td");
        unit_no.textContent = d.unit_no ?? "-";
        row.appendChild(unit_no);

        const statusTd = document.createElement("td");
        const statusSpan = document.createElement("span");
        statusSpan.textContent = d.status;
        statusSpan.classList.add("status", d.status.toLowerCase());
        statusTd.appendChild(statusSpan);
        row.appendChild(statusTd);

        tbody.appendChild(row);
    });

    renderPagination(filtered.length);
}

function renderPagination(totalItems) {
    const totalPages = Math.ceil(totalItems / rowsPerPage);
    document.getElementById("pageInfo").textContent = `Page ${currentPage} of ${totalPages}`;
    document.getElementById("prevPage").disabled = currentPage === 1;
    document.getElementById("nextPage").disabled = currentPage === totalPages;
}

document.getElementById("prevPage").addEventListener("click", () => {
    if (currentPage > 1) {
        currentPage--;
        renderTable();
    }
});

document.getElementById("nextPage").addEventListener("click", () => {
    currentPage++;
    renderTable();
});

async function makeform(type) {
    if (type === "item") {
        const payload = {
            type: document.getElementById("type-item-input").value,
            tag: document.querySelector("#add-asset-box input[name='tag']").value,
            serial: document.querySelector("#add-asset-box input[name='serial']").value,
            status: document.getElementById("status-item-input").value
        };

        const confirm_save = document.getElementById("confirm-save-unit");
        confirm_save.addEventListener("click", async () => {
            const response = await fetch("/api/inventory/additem", {
                method: "POST",
                headers: { "Content-Type": "application/json" },
                body: JSON.stringify(payload)
            });

            if (response.ok) {
                document.querySelector("#add-asset-box input[name='tag']").value = "";
                document.querySelector("#add-asset-box input[name='serial']").value = "";
                document.getElementById("type-item-input").value = "";
                document.getElementById("type-selected").textContent = "Select Type";
                selectedi.textContent = "Inactive";
                status_inputi.value = "inactive";
                overlay.style.display = "none";
                resetTabs();
                await loadData();
            } else {
                alert("Failed to save item.");
            }
        }, { once: true });
    }
    else if (type === "unit") {
        const payload = {
            room: parseInt(document.getElementById('unit-room').value) || null,
            monitorId: parseInt(document.querySelector('.unit-dropdown[data-column="monitor"] .unit-selected-id').value) || null,
            keyboardId: parseInt(document.querySelector('.unit-dropdown[data-column="keyboard"] .unit-selected-id').value) || null,
            mouseId: parseInt(document.querySelector('.unit-dropdown[data-column="mouse"] .unit-selected-id').value) || null,
            lanId: parseInt(document.querySelector('.unit-dropdown[data-column="lan"] .unit-selected-id').value) || null,
            avrId: parseInt(document.querySelector('.unit-dropdown[data-column="avr"] .unit-selected-id').value) || null,
            hdmiId: parseInt(document.querySelector('.unit-dropdown[data-column="hdmi"] .unit-selected-id').value) || null,
            powercordId: parseInt(document.querySelector('.unit-dropdown[data-column="powercord"] .unit-selected-id').value) || null,
        };

        const hasAnyValue = payload.room || payload.monitorId || payload.keyboardId ||
                            payload.mouseId || payload.lanId || payload.avrId ||
                            payload.hdmiId || payload.powercordId;

        if (!hasAnyValue) {
            alert("Please fill in at least one field.");
            save_data.style.display = "none";
            enableHeader();
            unit.style.display = "block";
            return;
        }

        const confirm_save = document.getElementById("confirm-save-unit");
        confirm_save.addEventListener("click", async () => {
            const response = await fetch("/api/registerunit/addunit", {
                method: "POST",
                headers: { "Content-Type": "application/json" },
                body: JSON.stringify(payload)
            });

            if (response.ok) {
                document.getElementById('unit-room').value = '';
                document.querySelectorAll('.unit-dropdown').forEach(d => {
                    d.querySelector('.unit-search').value = '';
                    d.querySelector('.unit-selected-id').value = '';
                    d.dataset.selectedId = '';
                });
                overlay.style.display = "none";
                resetTabs();
            } else {
                alert("Failed to save unit.");
            }
        }, { once: true });
    }
}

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
        div.textContent = categ.name.charAt(0).toUpperCase() + categ.name.slice(1).toLowerCase();
        div.addEventListener("click", () => {
            document.querySelectorAll("#category div").forEach(d => d.classList.remove("active-category"));
            div.classList.add("active-category");
            activeCategory = categ.name;
            currentPage = 1;
            renderTable();
        });
        categories.appendChild(div);

        const typeOption = document.createElement("p");
        typeOption.textContent = categ.name.charAt(0).toUpperCase() + categ.name.slice(1).toLowerCase();
        typeOption.classList.add("select");
        typeOption.setAttribute("value", categ.name);
        document.querySelector("#add-type-select .option").appendChild(typeOption);
    });

    const type_select_box = document.getElementById("add-type-select");
    const type_selected = document.getElementById("type-selected");
    const type_input = document.getElementById("type-item-input");
    const type_options = type_select_box.querySelector(".option");

    type_select_box.addEventListener("click", (e) => {
        e.stopPropagation();
        type_options.style.display = type_options.style.display === "none" ? "block" : "none";
    });

    type_select_box.querySelectorAll(".select").forEach(opt => {
        opt.addEventListener("click", () => {
            type_selected.textContent = opt.textContent;
            type_input.value = opt.getAttribute("value");
        });
    });

    document.addEventListener("click", (e) => {
        if (!type_select_box.contains(e.target)) {
            type_options.style.display = "none";
        }
    });
}
loadCategories();

async function loadData() {
    const response = await fetch("/api/inventory/list");
    allData = await response.json();
    renderTable();
}
loadData();

document.querySelectorAll(".MCHleft .active, .MCHleft .inactive, .MCHleft .defect").forEach(btn => {
    btn.addEventListener("click", () => {
        const clicked = btn.textContent.trim().toLowerCase();
        if (activeStatus === clicked) {
            activeStatus = null;
            btn.classList.remove("active-status");
        } else {
            document.querySelectorAll(".MCHleft .active, .MCHleft .inactive, .MCHleft .defect")
                .forEach(b => b.classList.remove("active-status"));
            activeStatus = clicked;
            btn.classList.add("active-status");
        }
        renderTable();
    });
});

async function initUnitDropdowns() {
    const idRes = await fetch('/api/registerunit/nextid');
    const idData = await idRes.json();
    document.getElementById('unit-no').value = String(idData.nextId).padStart(3, '0');

    const dropdowns = document.querySelectorAll('.unit-dropdown');
    for (const dropdown of dropdowns) {
        const column = dropdown.dataset.column;
        const searchInput = dropdown.querySelector('.unit-search');
        const optionsDiv = dropdown.querySelector('.unit-dropdown-options');
        const hiddenInput = dropdown.querySelector('.unit-selected-id');

        const res = await fetch(`/api/unit/available/${column}`);
        const items = await res.json();

        //  remove old listeners by cloning
        const newSearchInput = searchInput.cloneNode(true);
        searchInput.parentNode.replaceChild(newSearchInput, searchInput);

        function renderOptions(filter = '') {
            optionsDiv.innerHTML = '';
            const filtered = items.filter(i => i.tag && i.tag.toLowerCase().includes(filter.toLowerCase()));
            
            if (filtered.length === 0) {
                optionsDiv.innerHTML = '<div class="unit-option-empty">No items available</div>';
            }

            filtered.forEach(item => {
                const div = document.createElement('div');
                div.classList.add('unit-option');
                div.textContent = item.tag;
                div.addEventListener('click', () => {
                    newSearchInput.value = item.tag;
                    hiddenInput.value = item.id;
                    dropdown.dataset.selectedId = item.id;
                    optionsDiv.style.display = 'none';
                });
                optionsDiv.appendChild(div);
            });

            optionsDiv.style.display = filtered.length > 0 || filter ? 'block' : 'none';
        }

        newSearchInput.addEventListener('focus', () => renderOptions(newSearchInput.value));
        newSearchInput.addEventListener('input', () => {
            hiddenInput.value = '';
            dropdown.dataset.selectedId = '';
            renderOptions(newSearchInput.value);
        });

        document.addEventListener('click', (e) => {
            if (!dropdown.contains(e.target)) {
                optionsDiv.style.display = 'none';
            }
        });
    }
}