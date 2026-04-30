const today = new Date();

  const options = {
    year: 'numeric',
    month: 'long',
    day: 'numeric'
  };

const formattedDate = today.toLocaleDateString('en-US', options);
document.getElementById("current-date").textContent = formattedDate;





const roomdata = [{no:1, category:"Keyboard", tag:123456, serial:321645},{no:1, category:"Keyboard", tag:123456, serial:321645},{no:1, category:"Keyboard", tag:123456, serial:321645},{no:1, category:"Keyboard", tag:123456, serial:321645},{no:1, category:"Keyboard", tag:123456, serial:321645}];

const tbody = document.getElementById("table-body");

roomdata.forEach(data => {
  
  const row = document.createElement("tr");
  
  const no = document.createElement("td");
  no.textContent = data.no;
  row.appendChild(no);
  
  const categ = document.createElement("td");
  categ.textContent = data.category;
  row.appendChild(categ);
  
  const tag = document.createElement("td");
  tag.textContent = data.tag;
  row.appendChild(tag);
  
  const serial = document.createElement("td");
  serial.textContent = data.serial;
  row.appendChild(serial);
  
  
  tbody.appendChild(row);
});


const buildings = [
  {
    name: "Futuris Building",
    rooms: {
      all: [
        { no: 1, category: "Keyboard", tag: 123456, serial: 321645 },
        { no: 2, category: "Mouse", tag: 111111, serial: 222222 },
      ],
      1: [{ no: 1, category: "Keyboard", tag: 123456, serial: 321645 }],
      2: [{ no: 2, category: "Mouse", tag: 111111, serial: 222222 }],
    }
  },
  {
    name: "Computer Laboratory",
    rooms: {
      all: [
        { no: 1, category: "Monitor", tag: 999999, serial: 888888 },
      ],
      1: [{ no: 1, category: "Monitor", tag: 999999, serial: 888888 }],
    }
  }
];

let currentBuilding = buildings[0]; // default to first building

function renderBuilding(building) {
  currentBuilding = building;

  document.querySelector("#item_mapping p").textContent = building.name;

  const header = document.getElementById("item_mapping_header");
  header.innerHTML = "";

  const roomKeys = ["all", ...Object.keys(building.rooms).filter(k => k !== "all")];


  roomKeys.forEach((key, index) => {

    const p = document.createElement("p");

    p.textContent = key === "all" ? "All" : key;
    if (index === 0) p.classList.add("room_label", "active-room");
    p.style.cursor = "pointer";

    p.addEventListener("click", () => {
      document.querySelectorAll("#item_mapping_header p").forEach(l => l.classList.remove("active-room"));
      p.classList.add("active-room");
      renderRoomTable(key, building.rooms);
    });

    header.appendChild(p);
  });

  // Default show all
  renderRoomTable("all", building.rooms);
}

function renderRoomTable(building, rooms) {
  const tbody = document.getElementById("table-body");
  tbody.innerHTML = "";

  const data = rooms[building] || [];

  if (data.length === 0) {
    tbody.innerHTML = `<tr><td colspan="4" style="text-align:center; color:#ccc; padding:20px;">No items</td></tr>`;
    return;
  }

  data.forEach(item => {

    const row = document.createElement("tr");

    row.innerHTML = `
      <td>${item.no}</td>
      <td>${item.category}</td>
      <td>${item.tag}</td>
      <td>${item.serial}</td>
    `;
    tbody.appendChild(row);
  });
}


// Initial render
renderBuilding(buildings[0]);

const arrowBtn = document.querySelector("#item_mapping img:last-child");
const dropdown = document.getElementById("building-dropdown");

// Populate dropdown with building options
buildings.forEach((building, index) => {
  const option = document.createElement("p");
  option.textContent = building.name;
  option.addEventListener("click", () => {
    renderBuilding(building);
    dropdown.classList.remove("open");
    arrowBtn.classList.remove("flipped");
  });
  dropdown.appendChild(option);
});

// Toggle dropdown on arrow click
arrowBtn.addEventListener("click", () => {
  dropdown.classList.toggle("open");
  arrowBtn.classList.toggle("flipped");
});

// Close dropdown when clicking outside
document.addEventListener("click", (e) => {
  if (!document.getElementById("item_mapping").contains(e.target)) {
    dropdown.classList.remove("open");
    arrowBtn.classList.remove("flipped");
  }
});






const toggleBtns = document.querySelectorAll(".toggle-btn");
const requestPanel = document.getElementById("request");
const returnPanel = document.getElementById("return");
const slider = document.querySelector("#button-container-swithcher .slider");

// Initial state
returnPanel.style.display = "none";

toggleBtns.forEach((btn, index) => {
  btn.addEventListener("click", () => {
    // Update active class
    toggleBtns.forEach(b => b.classList.remove("active"));
    btn.classList.add("active");

    // Move slider (0% = left, 50% = right)
    slider.style.transform = index === 0 ? "translateX(0%)" : "translateX(100%)";

    // Swap panels
    if (index === 0) {
      requestPanel.style.display = "block";
      returnPanel.style.display = "none";
    } else {
      requestPanel.style.display = "none";
      returnPanel.style.display = "block";
    }
  });
});

  const temp_data = [{name:"clydes limbaga", item:"HDMI", date:"01-12-26"}, 
    {name:"clydes limbaga", item:"HDMI", date:"01-12-26"}, {name:"clydes limbaga", item:"HDMI", date:"01-12-26"}, 
    {name:"clydes limbaga", item:"HDMI", date:"01-12-26"}, {name:"clydes limbaga", item:"HDMI", date:"01-12-26"}, 
    {name:"clydes limbaga", item:"HDMI", date:"01-12-26"}, {name:"clydes limbaga", item:"HDMI", date:"01-12-26"}, 
    {name:"clydes limbaga", item:"HDMI", date:"01-12-26"}, {name:"clydes limbaga", item:"HDMI", date:"01-12-26"}, 
    {name:"clydes limbaga", item:"HDMI", date:"01-12-26"}, {name:"clydes limbaga", item:"HDMI", date:"01-12-26"}, 
    {name:"clydes limbaga", item:"HDMI", date:"01-12-26"}, {name:"clydes limbaga", item:"HDMI", date:"01-12-26"}, 
    {name:"clydes limbaga", item:"HDMI", date:"01-12-26"}, {name:"clydes limbaga", item:"HDMI", date:"01-12-26"}, 
    {name:"clydes limbaga", item:"HDMI", date:"01-12-26"}];

const rowdata = document.getElementById("pending_request");

temp_data.forEach(data => {
  const row = document.createElement("tr");
  
  const name = document.createElement("td");
  name.textContent = data.name;
  row.appendChild(name);
  
  const item = document.createElement("td");
  item.textContent = data.item;
  row.appendChild(item);
  
  const date = document.createElement("td");
  date.textContent = data.date;
  row.appendChild(date);
  
  rowdata.appendChild(row);
  
})


const temp_data2 = [{name:"clydes limbaga", item:"HDMI", date:"01-12-26"}, 
    {name:"clydes limbaga", item:"HDMI", date:"01-12-26"}, {name:"clydes limbaga", item:"HDMI", date:"01-12-26"}, 
    {name:"clydes limbaga", item:"HDMI", date:"01-12-26"}, {name:"clydes limbaga", item:"HDMI", date:"01-12-26"}, 
    {name:"clydes limbaga", item:"HDMI", date:"01-12-26"}, {name:"clydes limbaga", item:"HDMI", date:"01-12-26"}, 
    {name:"clydes limbaga", item:"HDMI", date:"01-12-26"}, {name:"clydes limbaga", item:"HDMI", date:"01-12-26"}, 
    {name:"clydes limbaga", item:"HDMI", date:"01-12-26"}, {name:"clydes limbaga", item:"HDMI", date:"01-12-26"}, 
    {name:"clydes limbaga", item:"HDMI", date:"01-12-26"}, {name:"clydes limbaga", item:"HDMI", date:"01-12-26"}, 
    {name:"clydes limbaga", item:"HDMI", date:"01-12-26"}, {name:"clydes limbaga", item:"HDMI", date:"01-12-26"}, 
    {name:"clydes limbaga", item:"HDMI", date:"01-12-26"}];

const rowdata2 = document.getElementById("pending_return");

temp_data2.forEach(data => {
  const row = document.createElement("tr");

  const name = document.createElement("td");
  name.textContent = data.name;
  row.appendChild(name);

  const item = document.createElement("td");
  item.textContent = data.item;
  row.appendChild(item);

  const date = document.createElement("td");
  date.textContent = data.date;
  row.appendChild(date);

  rowdata2.appendChild(row);

})




const buttons = document.querySelectorAll("#main-content-category button");
const activity = document.querySelector(".activity-log");
const container = document.getElementById("activity-log-data");
const statusColors = {
  defect:  { bg:"#FDF1EF", text:"#B03020" },
  info:    { bg:"#E6F1FBh", text:"#185FA5" },
  new:     { bg:"#E3FED7", text:"#639922" },
  borrow:  { bg:"#E6FFF8", text:"#0A7A5A" },
  offline: { bg:"#ECEDF5", text:"#313552" },
};

//temp data
const data = [
  { day: "today", date: "12-03-2026", time: "12:06", unit: "PC - 001", status: "defect", tag: "HDMI-123-456-789" },
  { day: "today", date: "12-03-2026", time: "12:06", unit: "PC - 001", status: "defect", tag: "HDMI-123-456-789" }
];

data.forEach(item => {
  document.getElementById("activity-log-day").textContent = item.day;
  document.getElementById("activity-log-date").textContent = item.date;

  

  const color = statusColors[item.status] || { bg: "#F0F0F0", text: "#333" };
  const row = document.createElement("div");
  row.className = "activity-log-data";
  row.style.cssText = "display:flex; justify-content:space-between; align-items:center; ";
  row.innerHTML = `
  <div id="table-hr">
    <div class="activity-log-data-js">
      <span class="activity-log-data-js-time">${item.time}</span>
      <span class="activity-log-data-js-dot"></span>
      <span class="activity-log-data-js-tagunit">${item.unit}</span>
      <span class="activity-log-data-js-line">-</span>
      <span class="activity-log-data-js-tagunit">${item.tag}</span>
    </div>
    <span class="activity-log-data-js-status" style="background:${color.bg}; color:${color.text};">${item.status}</span>
    </div>
  `;
  container.appendChild(row);
});


//temp data
const data1 = [{unit:123, issue:"HDMI", building:"futuris",room:3, date:"12-03-2006", time:"01:25 AM", status:"defect"},{unit:123, issue:"HDMI", building:"futuris",room:3, date:"12-03-2006", time:"01:25 AM", status:"defect"}];

const defect_report = document.getElementById("defect-report-table");

data1.forEach(data=>{
  const row = document.createElement("tr");
  
  const unit = document.createElement("td");
  row.appendChild(unit).textContent = data.unit;
  
  const issue = document.createElement("td");
  row.appendChild(issue).textContent = data.issue;
  
  const building = document.createElement("td");
  row.appendChild(building).textContent = data.building;

  const room = document.createElement("td");
  row.appendChild(room).textContent = data.room;

  const date = document.createElement("td");
  row.appendChild(date).textContent = data.date;
  
  const time = document.createElement("td");
  row.appendChild(time).textContent = data.time;
  
  const status = document.createElement("td");
  status.innerHTML = `<span class="status-badge">${data.status}</span>`;

  const color = statusColors[data.status] || { bg: "#F0F0F0", text: "#333" };

status.innerHTML = `
  <span class="status-badge" style="background:${color.bg}; color:${color.text}">
    ${data.status}
  </span>
`;

  

  row.appendChild(status);
  
  defect_report.appendChild(row);
})


document.querySelector(".defect-report").style.display = "none";

buttons.forEach(btn => {
  btn.addEventListener("click", () => {
    buttons.forEach(b => b.classList.remove("active"));
    btn.classList.add("active");

    if (btn.textContent === "Activity log") {
      activity.style.display = "block";
      document.querySelector(".defect-report").style.display = "none";
    } else {
      activity.style.display = "none";
      document.querySelector(".defect-report").style.display = "block";
    }
  });
});