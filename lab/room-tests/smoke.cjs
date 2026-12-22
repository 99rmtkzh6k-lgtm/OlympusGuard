const assert=require("node:assert/strict"), fs=require("node:fs"),vm=require("node:vm"),path=require("node:path");
const root=path.resolve(__dirname,"../nova-sala"), read=f=>fs.readFileSync(path.join(root,f),"utf8");
const html=read("index.html"), ids=new Map(), docHandlers={},winHandlers={};
class E{
 constructor(tag="div"){this.tagName=tag;this.children=[];this.dataset={};this.attrs={};this._classes=new Set();this.classList={add:x=>this._classes.add(x),remove:x=>this._classes.delete(x),contains:x=>this._classes.has(x),toggle:(x,b)=>{let q=b===undefined?!this._classes.has(x):b;q?this._classes.add(x):this._classes.delete(x);return q}};this.checked=false;this.hidden=false;this.disabled=false;this.offsetLeft=0;this.clientWidth=100;this.scrollLeft=0}
 set textContent(v){this.text=String(v);this.children=[]}get textContent(){return (this.text||"")+this.children.map(c=>c.textContent??"").join("")}
 setAttribute(k,v){this.attrs[k]=String(v)} getAttribute(k){return this.attrs[k]} removeAttribute(k){delete this.attrs[k];delete this[k]}
 append(...a){this.children.push(...a)}replaceChildren(...a){this.children=a;this.text=""}
 addEventListener(k,f){this["on"+k]=f}scrollIntoView(){}showModal(){this.open=true}close(){this.open=false}
}
for(const m of html.matchAll(/\bid="([^"]+)"/g)){assert(!ids.has(m[1]),"duplicate "+m[1]);ids.set(m[1],new E())}
for(const m of html.matchAll(/<input[^>]*id="([^"]+)"[^>]*checked/g))ids.get(m[1]).checked=true;
const $=id=>{assert(ids.has(id),"missing element "+id);return ids.get(id)};
const document={getElementById:$,createElement:t=>new E(t),createTextNode:t=>{let e=new E("#text");e.textContent=t;return e},addEventListener:(k,f)=>docHandlers[k]=f,hidden:false};
const store=new Map(),window={addEventListener:(k,f)=>winHandlers[k]=f};let spoken="";
window.speechSynthesis={cancel(){spoken=""},getVoices(){return [{localService:true,lang:"pt-BR"}]},speak(u){spoken=u.text;u.onstart?.()}};
const ctx=vm.createContext({window,document,URL,console,localStorage:{getItem:k=>store.get(k),setItem:(k,v)=>store.set(k,v)},SpeechSynthesisUtterance:function(t){this.text=t}});
for(const f of ["catalog-data.js","app.js","tunnel-data.js","history-data.js","front-room.js"])vm.runInContext(read(f),ctx,{filename:f});
const cat=JSON.parse(read("catalog.json"));assert.equal(cat.length,100);assert.equal(JSON.stringify(window.ZEUVORYX_CATALOG),JSON.stringify(cat));assert.equal(new Set(cat.map(g=>g.id)).size,100);
assert(cat.every(g=>new URL(g.url).protocol==="https:"));assert.equal(cat.filter(g=>g.preview.type==="youtube").length,71);
assert.equal($("resultCount").textContent,"1–12 de 100 jogos");assert.equal($("eraRail").children.length,11);assert.equal($("roomConsole").textContent,"Atari 2600");
assert.equal($("tvDisplay").children[0].tagName,"div");
$("consolePower").onclick();assert.equal($("tvDisplay").children.length,1);assert.equal($("tvDisplay").children[0].tagName,"iframe");
$("nextGame").onclick();assert.equal($("tvDisplay").children[0].tagName,"div");assert.equal($("tvTitle").textContent,"Mega Man 4");
$("eraRail").children[0].onclick();$("robotHost").onclick();assert.match($("historyText").textContent,/1977/);assert.match(spoken,/Joe Decuir/);assert($("frontRoom").classList.contains("speaking"));$("historyStop").onclick();assert.equal(spoken,"");$("historyClose").onclick();assert($("historyPanel").hidden);
$("nightMode").onclick();assert($("frontRoom").classList.contains("night"));$("dayMode").onclick();assert(!$("frontRoom").classList.contains("night"));
$("eraRail").children[10].onclick();assert.equal($("roomConsole").textContent,"PlayStation 5");assert.equal($("playAction").href,"#catalogo");
window.ClassicsRoom.selectGame("classic-18",true);assert.equal($("tvDisplay").children[0].tagName,"div");assert.match($("watchAction").href,/steam/);
window.ClassicsRoom.selectGame("classic-1",true);assert.equal($("tvDisplay").children[0].tagName,"iframe");window.ClassicsRoom.selectGame("classic-2",true);assert.equal($("tvDisplay").children.length,1);
document.hidden=true;docHandlers.visibilitychange();assert.equal($("tvDisplay").children[0].tagName,"div");
$("search").oninput({target:{value:"Doom"}});assert.match($("resultCount").textContent,/2 jogos/);$("search").oninput({target:{value:""}});assert.equal($("resultCount").textContent,"1–12 de 100 jogos");
$("legalOpen").onclick();assert($("legalDialog").open);$("legalClose").onclick();assert(!$("legalDialog").open);
for(const g of cat){window.ClassicsRoom.selectGame(g.id,true);assert.equal($("tvTitle").textContent,g.title);assert.equal($("playAction").href,new URL(g.url).href);assert.equal($("tvDisplay").children.length,1);assert.equal($("tvDisplay").children[0].tagName,g.preview.type==="youtube"?"iframe":"div")}
$("tunnelPreviews").checked=false;$("tunnelPreviews").onchange();window.ClassicsRoom.selectGame("classic-1",true);assert.equal($("tvDisplay").children[0].tagName,"div");
assert(!read("app.js").includes('createElement("iframe")'));assert(!read("front-room.js").includes("setInterval"));assert(!html.includes("chatgpt.site"));
for(const m of html.matchAll(/(?:src|href)="([^"]+)"/g)){let u=m[1];if(!u.startsWith("#")&&!u.startsWith("https:"))assert(fs.existsSync(path.join(root,u)),"missing asset "+u)}
console.log("PASS: exact 100 catalog entries; every game selects correct external URL and max one player; 11 eras; history local voice stub and stop; day/night; search; legal; no old game window; local assets.");
