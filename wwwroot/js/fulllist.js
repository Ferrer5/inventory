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
  discard_changes.style.display ="none";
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
    else if (tabs.id ==="unit") {
      item.style.display ="none"
      save_data.style.display = "none";
      unit.style.display = "block";
    }
  });
});





/*
save_item.addEventListener("click", (e) =>{
  e.preventDefault();
  makeform("item");
})

save_unit.addEventListener("click", (e) => {
  e.preventDefault();
  e.stopPropagation();
  makeform("unit");
})
*/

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
  save_data.style.display ="none";
  
  enableHeader();
  
  if(last_view === "item") item.style.display = "block";
  else if(last_view === "unit") unit.style.display = "block";
})



back.addEventListener("click", (e) => {
  e.preventDefault();
  discard_changes.style.display ="none"
  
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
  
  const hasTyped = [...active_form.querySelectorAll("input:not([type='hidden']):not([readonly])")]
                    .some(input => input.value.trim() !== "");

  const dropdownChanged = selectedi.textContent.trim() === "Active" || 
                          selectedu.textContent.trim() !== "1";

  return hasTyped || dropdownChanged; 
  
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





const select_unit_box = document.getElementById("add-unit-select");
const selectedu = select_unit_box.querySelector(".selected");
const optionsu = select_unit_box.querySelector(".option");
const selectu = select_unit_box.querySelectorAll(".select");
const status_inputu = document.getElementById("status-unit-input");


select_unit_box.addEventListener("click", (a) => {
  a.stopPropagation();
  optionsu.style.display = optionsu.style.display === "none" ? "block" : "none"
})

selectu.forEach(select => {
  select.addEventListener("click", () => {
    selectedu.textContent = select.textContent;
    status_inputu.value = select.getAttribute("value");
  });
});

document.addEventListener("click", (a) => {
  if(!select_unit_box.contains(a.target)) {
    optionsu.style.display="none";
  }
});


confirm_discard.addEventListener("click", (a) => {
  a.preventDefault();
  
  document.querySelectorAll("#add-asset-box input, #add-unit-box input")
    .forEach(input => {
    if(input.type !== "hidden" && !input.readOnly) input.value = "";
  });
  
  selectedi.textContent = "Inactive";
  status_inputi.value = "inactive";
  selectedu.textContent = "1";
  status_inputu.value = "1";
  
  resetTabs();
  
  overlay.style.display = "none";
  
})

function resetTabs() {
  tab.forEach(t => t.classList.remove("active"));
  document.getElementById("item").classList.add("active");
}


const data = [{name:"All"},{name: "Mouse"},{name: "Keyboard"}];

const categories = document.getElementById("category");

data.forEach(categ => {
  const div = document.createElement("div");
  
  div.textContent = categ.name;
  categories.appendChild(div);
})


const data_td = [
  {no: 1, category:"LAN", tag:"123", serial:"321", unit_no:"101",status:"active"},{no:2, category:"LAN", tag:"456", serial:"654", unit_no:"102", status:"inactive"}, {no:2, category:"LAN", tag:"123", serial:"543", unit_no:"103", status:"defect"}
];

const tbody = document.getElementById("table-body");

data_td.forEach(data => {
  const row = document.createElement("tr");
  
  const tdcheckbox = document.createElement("td");
  const checkbox = document.createElement("input");
  
  const no = document.createElement("td");
  no.textContent = (data.no);
  row.appendChild(no);
  
  const category = document.createElement("td");
  category.textContent = (data.category);
  row.appendChild(category);
  
  const tag = document.createElement("td");
  tag.textContent = (data.tag);
  row.appendChild(tag);
  
  const serial = document.createElement("td");
  serial.textContent = (data.serial);
  row.appendChild(serial);
  
  const unit_no = document.createElement("td");
  unit_no.textContent = (data.unit_no);
  row.appendChild(unit_no);
  
  const statusTd = document.createElement("td");

const statusSpan = document.createElement("span");
statusSpan.textContent = data.status;
statusSpan.classList.add("status", data.status.toLowerCase());

statusTd.appendChild(statusSpan);
row.appendChild(statusTd);
  
  tbody.appendChild(row);
});