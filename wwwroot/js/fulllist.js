//Temporary Data
const list_label = [
  {name: "All"},{name: "Mouse"},{name: "Keyboard"},{name:"LAN"}
];
//Temporary Data


const label = document.getElementById("sidebar-label");

list_label.forEach(list_label => {
  const name = document.createElement("div");
  
  name.textContent = list_label.name;
  label.appendChild(name);
} );



const data = [
  {no: 1, tag:"123", serial:"321", status:"active"},{no:2, tag:"456", serial:"654", status:"inactive"}
];

const tbody = document.getElementById("table-body");

data.forEach(data => {
  const row = document.createElement("tr");
  
  const tdcheckbox = document.createElement("td");
  const checkbox = document.createElement("input");
  checkbox.type = "checkbox";
  tdcheckbox.appendChild(checkbox);
  row.appendChild(tdcheckbox);
  
  const no = document.createElement("td");
  no.textContent = (data.no);
  row.appendChild(no);
  
  const tag = document.createElement("td");
  tag.textContent = (data.tag);
  row.appendChild(tag);
  
  const serial = document.createElement("td");
  serial.textContent = (data.serial);
  row.appendChild(serial);
  
  const status = document.createElement("td");
  status.textContent = (data.status);
  row.appendChild(status);
  
  tbody.appendChild(row);
  
});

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
const unit2 = document.getElementById("add-unit-box2");
const next_unit_form = document.getElementById("next-unit");
const save_item = document.getElementById("save-item");
const save_unit = document.getElementById("save-unit");
const save_data = document.getElementById("save-data");
const discard_changes = document.getElementById("discard-data");
const close = document.querySelectorAll(".discard-changes");
const back = document.getElementById("goback");
const back_unit2 = document.getElementById("back");
const cancel_save = document.querySelector(".discard-save");
const confirm_discard = document.getElementById("confirm-discard-unit");

overlay.style.display = "none";

button_overlay.addEventListener("click", (a) => {
  a.preventDefault();
  overlay.style.display = "flex";
  item.style.display = "block";
  unit.style.display = "none";
  unit2.style.display = "none";
  save_data.style.display = "none";
  discard_changes.style.display ="none";
})





back_unit2.addEventListener("click", (a) => {
  unit2.style.display = "none";
  item.style.display = "none";
  save_data.style.display = "none";
  unit.style.display = "block";
});

next_unit_form.addEventListener("click",(a) => {
  a.preventDefault();
  unit.style.display = "none";
  item.style.display = "none";
  save_data.style.display = "none";
  unit2.style.display = "block";
});

tab.forEach(tabs => {
  tabs.addEventListener("click", () => {
    tab.forEach(i => i.classList.remove("active"));
    tabs.classList.add("active");
    
    if(tabs.id === "item") {
      unit.style.display = "none";
      unit2.style.display = "none";
      save_data.style.display = "none";
      item.style.display = "block";
    }
    else if (tabs.id ==="unit") {
      item.style.display ="none"
      unit2.style.display = "none";
      save_data.style.display = "none";
      unit.style.display = "block";
    }
  });
});


save_data.style.display = "none";
discard_changes.style.display = "none";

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
    else if(unit2.style.display === "block") last_view = "unit2";
    else if(save_data.style.display === "flex") last_view = "save_data";
  });
});

cancel_save.addEventListener("click", (e) => {
  e.preventDefault();
  e.stopPropagation();
  save_data.style.display ="none";
  
  if(last_view === "item") item.style.display = "block";
  else if(last_view === "unit2") unit2.style.display = "block";
})

back.addEventListener("click", (e) => {
  e.preventDefault();
  discard_changes.style.display ="none"
  
  if(last_view === "item") item.style.display = "block";
  else if(last_view === "unit") unit.style.display = "block";
  else if(last_view === "unit2") unit2.style.display = "block";
  else if(last_view === "save_data") save_data.style.display = "flex";
})


function hasInput() {
  const active_form = 
        item.style.display === "block" ? item :
        unit.style.display === "block" ? unit :
        unit2.style.display === "block" ? unit2 : null;
  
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

    // save last view first
    if (item.style.display === "block") last_view = "item";
    else if (unit.style.display === "block") last_view = "unit";
    else if (unit2.style.display === "block") last_view = "unit2";
    else if (save_data.style.display === "flex") last_view = "save_data";

    if (hasInput()) {
      item.style.display = "none";
      unit.style.display = "none";
      unit2.style.display = "none";
      save_data.style.display = "none";
      discard_changes.style.display = "flex";
    } else {
      overlay.style.display = "none";
    }
  });
});




save_item.addEventListener("click", (e) => {
  e.preventDefault();
  last_view = "item";
  item.style.display = "none";
  unit.style.display = "none";
  unit2.style.display = "none";
  save_data.style.display = "flex";
  makeform("item");
});

save_unit.addEventListener("click", (e) => {
  e.preventDefault();
  last_view = "unit2";
  unit.style.display = "none";
  unit2.style.display = "none";
  item.style.display = "none";
  save_data.style.display = "flex";
  makeform("unit");
});


function makeform(button_used) {
  
  let data;
  if(button_used === "item") {
    data = {
      type: document.querySelector('input[name="type"]').value,
      Tag: document.querySelector('input[name="tag"]').value,
      serial: document.querySelector('input[name="serial"]').value,
      status: document.querySelector('input[name="status"]').value
    };
  } 
    
  }
  
  fetch("/save", {    
    method: "POST",
    headers: { "Content-Type": "application/json" },
    body: JSON.stringify(data)
  })
  .then(res => res.json())
  .then(result => console.log("Success:", result))
  .catch(err => console.error("Error:", err));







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
  
  document.querySelectorAll("#add-asset-box input, #add-unit-box input, #add-unit-box2 input")
    .forEach(input => {
    if(input.type !== "hidden" && !input.readOnly) input.value = "";
  });
  
  selectedi.textContent = "Inactive";
  status_inputi.value = "inactive";
  selectedu.textContent = "1";
  status_inputu.value = "1";
  
  overlay.style.display = "none";
  
})