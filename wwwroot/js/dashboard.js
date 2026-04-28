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

const buttons = document.querySelectorAll(".toggle-btn");
const slider = document.querySelector(".slider");
const pending_list = document.getElementById("request");
const return_list = document.getElementById("return");

return_list.style.display = "none";

  buttons.forEach((btn,index )=> {
    btn.addEventListener('click', () => {
      buttons.forEach(b => b.classList.remove('active'));
      btn.classList.add('active');
      slider.style.transform = `translateX(${index * 100}%)`;


      if(index === 0) {
        pending_list.style.display = "block";
        return_list.style.display = "none";
      } else {
        return_list.style.display = "block";
        pending_list.style.display = "none";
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

const data = [
  { day: "today", date: "12-03-2026", time: "12:06", unit: "PC - 001", status: "defect", tag: "HDMI-123-456-789" },
  { day: "today", date: "12-03-2026", time: "12:06", unit: "PC - 001", status: "defect", tag: "HDMI-123-456-789" }
];

data.forEach(item => {
  document.getElementById("activity-log-day").textContent = item.day;
  document.getElementById("activity-log-date").textContent = item.date;

  const row = document.createElement("div");
  row.className = "activity-log-data";
  row.style.cssText = "display:flex; justify-content:space-between; align-items:center; padding:8px 0;";
  row.innerHTML = `
    <div style="display:flex; gap:8px; align-items:center;">
      <span>${item.time}</span>
      <span>•</span>
      <span>${item.unit}</span>
      <span>-</span>
      <span>${item.tag}</span>
    </div>
    <span>${item.status}</span>
  `;
  container.appendChild(row);
  container.appendChild(document.createElement("hr"));
});

const data1 = [{unit:123, issue:"HDMI", loc:"room 2", date:"12-03-2006", time:"01:25 AM", status:"defect"},{unit:123, issue:"HDMI", loc:"room 2", date:"12-03-2006", time:"01:25 AM", status:"defect"}];

const defect_report = document.getElementById("defect-report-table");

data1.forEach(data=>{
  const row = document.createElement("tr");
  
  const unit = document.createElement("td");
  row.appendChild(unit).textContent = data.unit;
  
  const issue = document.createElement("td");
  row.appendChild(issue).textContent = data.issue;
  
  const loc = document.createElement("td");
  row.appendChild(loc).textContent = data.loc;
  
  const date = document.createElement("td");
  row.appendChild(date).textContent = data.date;
  
  const time = document.createElement("td");
  row.appendChild(time).textContent = data.time;
  
  const status = document.createElement("td");
  row.appendChild(status).textContent = data.status;
  
  defect_report.appendChild(row);
})





buttons.forEach(btn => {
  btn.addEventListener("click", () => {
    buttons.forEach(b => b.classList.remove("active"));
    btn.classList.add("active");

    if (btn.textContent === "Activity log") {
      activity.style.display = "block";
    } else {
      activity.style.display = "none";
    }
  });
});
