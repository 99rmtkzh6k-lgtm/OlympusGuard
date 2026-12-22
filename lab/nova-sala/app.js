"use strict";
const $=id=>document.getElementById(id), PAGE_SIZE=12;
let items=[], category="Todos", access="Todos os acessos", query="", sort="featured", page=1, showPreviews=true;
const favorites=new Set();
try{const raw=JSON.parse(localStorage.getItem("zeuvoryx-free-classics-favorites")||"[]");if(Array.isArray(raw))raw.forEach(x=>favorites.add(String(x)));}catch{}
const categories=["Todos","Arcade e consoles","Corrida e esporte","PC e ação","RPG e estratégia","Aventura e puzzle","Favoritos"];
const accessOptions=["Todos os acessos","Completo grátis","Demo jogável","Shareware","Grátis parcial","Download oficial","Navegador"];
const norm=v=>String(v).normalize("NFD").replace(/[\u0300-\u036f]/g,"").toLowerCase();
const el=(tag,className,text)=>{const a=document.createElement(tag);if(className)a.className=className;if(text!==undefined)a.textContent=text;return a;};
function setCategory(value){category=value;page=1;render();}
function saveFav(){try{localStorage.setItem("zeuvoryx-free-classics-favorites",JSON.stringify([...favorites]));}catch{}}
function favUpdate(){$("favCount").textContent=favorites.size}
function filters(id,options,selected,select){const f=$(id);f.replaceChildren();for(const c of options){const b=el("button","filter"+(c===selected?" active":""),c);b.type="button";b.setAttribute("aria-pressed",String(c===selected));b.addEventListener("click",()=>select(c));f.append(b);}}
const themes={"Arcade e consoles":["arcade","ARCADE / CONSOLE"],"Corrida e esporte":["race","RACING / SPORT"],"PC e ação":["action","PC / ACTION"],"RPG e estratégia":["strategy","RPG / STRATEGY"],"Aventura e puzzle":["adventure","ADVENTURE / PUZZLE"]};
function createCard(g){
 const card=el("article","game media-card"); const top=el("div","card-top");
 const heading=el("div","card-heading");heading.append(el("h3","media-title",g.title),el("div","media-provider",g.provider));top.append(heading);
 const star=el("button","fav"+(favorites.has(g.id)?" active":""),favorites.has(g.id)?"★":"☆");
 star.type="button";star.title="Favoritar "+g.title;star.setAttribute("aria-label","Favoritar "+g.title);star.setAttribute("aria-pressed",String(favorites.has(g.id)));star.addEventListener("click",()=>{if(favorites.has(g.id))favorites.delete(g.id);else favorites.add(g.id);saveFav();favUpdate();if(category==="Favoritos"){render();return;}star.classList.toggle("active",favorites.has(g.id));star.textContent=favorites.has(g.id)?"★":"☆";star.setAttribute("aria-pressed",String(favorites.has(g.id)));});top.append(star);card.append(top);
 if(showPreviews&&g.preview){
  const wrap=el("div","card-preview-action");
  const b=el("button","preview-on-tv",g.preview.type==="youtube"?"▶ Ver prévia na TV":"Abrir referência na sala");
  b.type="button";b.addEventListener("click",()=>window.ClassicsRoom?.selectGame(g.id,true));
  wrap.append(b);card.append(wrap);
 }
 const meta=el("div","card-info");const chips=el("div","game-chips");chips.append(el("span","kind "+(g.kind==="Completo grátis"?"full":g.kind==="Demo jogável"?"demo":"other"),g.kind),el("span","access-type",g.access));meta.append(chips,el("div","card-category",g.note));
 if(g.preview){const attribution=el("div","preview-source");attribution.append(el("span","preview-label",g.preview.type==="steam"?"Edição na Steam: "+g.preview.label:g.preview.label));const source=el("a","preview-link",g.preview.type==="steam"?"Ver arte na fonte":"Ver vídeo na fonte");source.href=g.preview.source;source.target="_blank";source.rel="noopener noreferrer";attribution.append(source);if(g.optionalEdition){const edition=el("a","preview-link","Edição completa opcional na Steam");edition.href=g.optionalEdition.source;edition.target="_blank";edition.rel="noopener noreferrer";attribution.append(edition);}meta.append(attribution);}card.append(meta);
 const foot=el("div","card-footer");const link=el("a","external",g.access==="Navegador"?(g.kind==="Demo jogável"?"Jogar demo grátis":"Jogar gratuitamente"):"Ver download grátis");link.href=g.url;link.target="_blank";link.rel="noopener noreferrer";link.referrerPolicy="no-referrer";link.setAttribute("aria-label","Abrir "+g.title+" em "+g.provider+", site externo");foot.append(link);card.append(foot);return card;
}
function getFiltered(){let f=items.filter(g=>(category==="Todos"||(category==="Favoritos"?favorites.has(g.id):g.category===category))&&(access==="Todos os acessos"||g.kind===access||g.access===access)&&norm([g.title,g.category,g.keywords,g.provider,g.note].join(" ")).includes(norm(query)));if(sort==="az")f.sort((a,b)=>a.title.localeCompare(b.title,"pt-BR"));return f;}
function render(){
 filters("filters",categories,category,setCategory);filters("accessFilters",accessOptions,access,v=>{access=v;page=1;render()});favUpdate();
 const list=getFiltered(), pages=Math.max(1,Math.ceil(list.length/PAGE_SIZE));page=Math.min(page,pages);const first=(page-1)*PAGE_SIZE,last=Math.min(first+PAGE_SIZE,list.length),grid=$("grid");
 $("resultCount").textContent=list.length?first+1+"–"+last+" de "+list.length+" jogos":"Nenhum resultado";grid.replaceChildren();
 if(!list.length)grid.append(el("div","empty",category==="Favoritos"?"Adicione jogos à sua lista tocando na estrela dos cartões.":"Nenhum clássico encontrado. Tente outro termo ou categoria."));else list.slice(first,last).forEach(g=>grid.append(createCard(g)));
 const p=$("pagination");p.replaceChildren();if(pages>1){const prev=el("button","pagebtn","Anterior"),info=el("span","pageinfo","Página "+page+" de "+pages),next=el("button","pagebtn","Próxima");prev.disabled=page===1;next.disabled=page===pages;prev.onclick=()=>jump(page-1);next.onclick=()=>jump(page+1);p.append(prev,info,next);}
}
function jump(p){page=p;render();$("catalogo").scrollIntoView({behavior:"auto"});}
$("search").addEventListener("input",e=>{query=e.target.value.trim();page=1;render()});
$("sort").addEventListener("change",e=>{sort=e.target.value;page=1;render()});
$("previews").addEventListener("change",e=>{showPreviews=e.target.checked;render()});
$("favNav").onclick=()=>{access="Todos os acessos";query="";$("search").value="";setCategory("Favoritos");$("catalogo").scrollIntoView({behavior:"smooth"})};
$("legalOpen").onclick=$("legalFooter").onclick=()=>$("legalDialog").showModal();
$("legalClose").onclick=()=>$("legalDialog").close();
$("legalDialog").onclick=e=>{if(e.target===$("legalDialog"))$("legalDialog").close()};
items=Array.isArray(window.ZEUVORYX_CATALOG)?window.ZEUVORYX_CATALOG:[];
if(items.length===100)render();else $("resultCount").textContent="Catálogo local indisponível.";
