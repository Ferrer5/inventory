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

const defect_data = {tag: "HDMI-LGU-110725-01", date: "2024-06-01", room: "Room 101"};

document.getElementById("defect_tag").textContent = defect_data.tag;
document.getElementById("defect_date").textContent = defect_data.date;
document.getElementById("defect_room").textContent = defect_data.room;

const issue_data = {unit: "Unit 5", item: "Mouse", date: "2024-06-02"};

document.getElementById("issue_unit").textContent = issue_data.unit;
document.getElementById("issue_item").textContent = issue_data.item;
document.getElementById("issue_date").textContent = issue_data.date;