(() => {
"use strict";
const $ = id => document.getElementById(id), eras = window.ZEUVORYX_ERAS, histories = window.ZEUVORYX_HISTORY, catalog = window.ZEUVORYX_CATALOG;
const stage=$("frontRoom"), display=$("tvDisplay"), rail=$("eraRail");
let selectedEra=0, selectedGame=null, isPlaying=false, historyOpen=false, utterance=null, session=0;
const elem=(tag,cls,txt)=>{const e=document.createElement(tag);if(cls)e.className=cls;if(txt!==undefined)e.textContent=txt;return e};
function https(v){try{const u=new URL(v);return u.protocol==="https:"&&!u.username&&!u.password?u.href:null}catch{return null}}
function setAnchor(el,url,text){const safe=https(url);el.textContent=text;if(safe){el.href=safe;el.target="_blank";el.rel="noopener noreferrer"}else{el.removeAttribute("href");el.removeAttribute("target")}}
function stopVoice(){session++;try{window.speechSynthesis?.cancel()}catch{}utterance=null;stage.classList.remove("speaking");$("historyStatus").textContent=""}
function getHistory(){return histories[selectedEra]||null}
function findEra(g){const direct=histories.findIndex(h=>h.games.includes(g.id));return direct}
function current(){
 if(selectedGame)return {title:selectedGame.title,source:selectedGame.preview?.label||selectedGame.provider,preview:selectedGame.preview,play:selectedGame};
 const e=eras[selectedEra], h=histories[selectedEra];
 return {title:e.game,source:e.source,preview:{type:"youtube",id:e.video,source:"https://www.youtube.com/watch?v="+e.video},play:catalog.find(g=>g.id===h.games[0]),historic:true};
}
function clearPlayer(){display.replaceChildren();isPlaying=false;$("consolePower").setAttribute("aria-pressed","false");stage.classList.remove("tv-live")}
function playerButton(){
 const c=current();clearPlayer();
 $("consolePower").disabled=c.preview?.type!=="youtube"||!$("tunnelPreviews").checked;
 const preview=elem("div","screen-poster");
 preview.append(elem("span","poster-kicker",selectedEra<0?"CLÁSSICOS PARA PC":eras[selectedEra].console+" · "+eras[selectedEra].year),elem("h2","screen-title",c.title));
 if(c.preview?.type==="youtube"){
  const b=elem("button","screen-play","▶");b.type="button";b.setAttribute("aria-label","Reproduzir prévia de "+c.title);
  b.disabled=!$("tunnelPreviews").checked;b.onclick=()=>loadVideo();preview.append(b);
  preview.append(elem("span","screen-note",b.disabled?"Vídeo desativado · Ative a opção abaixo":"Toque para reproduzir o vídeo de origem"));
 }else{
  const a=elem("a","screen-store","Ver referência na fonte ↗");setAnchor(a,c.preview?.source||c.play?.url,"Ver referência na fonte ↗");preview.append(a);preview.append(elem("span","screen-note","Esta entrada não possui vídeo cadastrado."));
 }
 display.append(preview);
}
function loadVideo(){
 const c=current();
 if(!$("tunnelPreviews").checked||c.preview?.type!=="youtube"||!/^[A-Za-z0-9_-]{11}$/.test(c.preview.id))return;
 stopVoice();clearPlayer();const frame=elem("iframe","single-player");
 frame.title="Prévia: "+c.title;frame.src="https://www.youtube-nocookie.com/embed/"+c.preview.id+"?autoplay=1&rel=0&playsinline=1";
 frame.allow="autoplay; encrypted-media; picture-in-picture; fullscreen";frame.allowFullscreen=true;frame.referrerPolicy="strict-origin-when-cross-origin";
 display.append(frame);isPlaying=true;stage.classList.add("tv-live");$("consolePower").setAttribute("aria-pressed","true");
}
function refreshHistory(){
 const h=getHistory(), e=eras[selectedEra];
 $("historyTitle").textContent=h?e.console+" · "+e.year:"A era dos jogos para PC";
 $("historyText").textContent=h?h.by+". "+h.text:"Jogos de computador fizeram parte de várias gerações. No catálogo, confira a origem, o tipo de acesso e a edição disponibilizada de cada título. A sala não executa os jogos nem instala programas.";
 setAnchor($("historySource"),h?.source||"https://www.dosgamesarchive.com/about","Consultar fonte histórica ↗");
}
function speak(){
 stopVoice();if(isPlaying)playerButton();
 const synth=window.speechSynthesis;
 if(!synth||typeof SpeechSynthesisUtterance!=="function"){$("historyStatus").textContent="Voz indisponível; leia a história acima.";return}
 const voices=synth.getVoices();const local=voices.filter(v=>v.localService&&/^pt(-|_)/i.test(v.lang));const voice=local.find(v=>/^pt[-_]BR$/i.test(v.lang))||local[0];
 if(!voice){$("historyStatus").textContent="Sem voz portuguesa local disponível no Windows. O texto permanece disponível.";return}
 const id=++session;const u=new SpeechSynthesisUtterance($("historyText").textContent);u.voice=voice;u.lang=voice.lang;u.rate=.94;utterance=u;
 u.onstart=()=>{if(id===session){stage.classList.add("speaking");$("historyStatus").textContent="Narrando…"}};
 u.onend=()=>{if(id===session){utterance=null;stage.classList.remove("speaking");$("historyStatus").textContent="Narração concluída."}};
 u.onerror=()=>{if(id===session){utterance=null;stage.classList.remove("speaking");$("historyStatus").textContent="Não foi possível reproduzir a voz local."}};
 try{synth.speak(u);$("historyStatus").textContent="Preparando a narração…"}catch{$("historyStatus").textContent="Voz indisponível."}
}
function showHistory(autoSpeak=true){
 historyOpen=true;$("historyPanel").hidden=false;$("robotHost").setAttribute("aria-expanded","true");refreshHistory();
 if(autoSpeak)speak();
}
function closeHistory(){historyOpen=false;stopVoice();$("historyPanel").hidden=true;$("robotHost").setAttribute("aria-expanded","false")}
function render(){
 stopVoice();const c=current(), e=eras[selectedEra], h=getHistory();
 $("roomYear").textContent=e?e.year:"PC";
 $("roomConsole").textContent=e?e.console:"Computador / arcade";
 $("consoleName").textContent=e?e.console.toUpperCase():"PC / ARCADE";
 $("consoleModel").dataset.model=h?h.model:"pc";
 $("tvTitle").textContent=c.title;$("tvSource").textContent=(c.historic?"Referência histórica · ":"")+c.source;
 setAnchor($("watchAction"),c.preview?.source,c.preview?.type==="youtube"?"▶ Assistir no YouTube":"↗ Ver edição na fonte");
 const play=$("playAction");
 if(c.play){setAnchor(play,c.play.url,c.historic&&c.title!==c.play.title?"▸ Acessar opção grátis: "+c.play.title:c.play.kind==="Demo jogável"?"▸ Jogar demo grátis":c.play.access==="Navegador"?"▸ Acessar jogo grátis":"▸ Ver acesso gratuito");play.onclick=null;play.title=c.play.provider+" · "+c.play.kind+" · "+c.play.note}
 else{play.href="#catalogo";play.removeAttribute("target");play.textContent="▸ Consultar catálogo grátis";play.title="Não há acesso gratuito confirmado a este título na curadoria original."}
 Array.from(rail.children).forEach((b,i)=>{b.classList.toggle("current-era",i===selectedEra);b.setAttribute("aria-pressed",String(i===selectedEra))});
 $("eraPrev").disabled=selectedEra===0;$("eraNext").disabled=selectedEra===eras.length-1;
 playerButton();if(historyOpen)refreshHistory();
}
function chooseEra(i){selectedEra=Math.min(eras.length-1,Math.max(0,i));selectedGame=null;render();const b=rail.children[selectedEra];rail.scrollLeft=Math.max(0,b.offsetLeft-rail.offsetLeft-rail.clientWidth/2+b.clientWidth/2)}
function selectGame(id,playNow=false){const g=catalog.find(x=>x.id===id);if(!g)return;selectedGame=g;selectedEra=findEra(g);render();if(playNow&&g.preview?.type==="youtube")loadVideo();stage.scrollIntoView({block:"start",behavior:"smooth"})}
function nextGame(){const c=current();const i=c.play?catalog.findIndex(g=>g.id===c.play.id):-1;selectGame(catalog[(i+1)%catalog.length].id,false)}
function setMode(night){stage.classList.toggle("night",night);$("dayMode").setAttribute("aria-pressed",String(!night));$("nightMode").setAttribute("aria-pressed",String(night))}
eras.forEach((e,i)=>{
 const button=elem("button","era-button");button.type="button";button.setAttribute("aria-label",e.year+" — "+e.console);
 const mini=elem("span","mini-console "+histories[i].model);mini.append(elem("i","",""));button.append(mini,elem("span","era-year",e.year),elem("strong","",e.console));button.onclick=()=>chooseEra(i);rail.append(button);
 const li=elem("li");const a=elem("a");setAnchor(a,histories[i].source,e.console+" · história");li.append(a,document.createTextNode(" · "));
 const v=elem("a");setAnchor(v,"https://www.youtube.com/watch?v="+e.video,e.game+" — "+e.source);li.append(v);
 if(histories[i].extra){li.append(document.createTextNode(" · "));const x=elem("a");setAnchor(x,histories[i].extra,"Fonte complementar");li.append(x)}
 $("eraCredits").append(li);
});
$("dayMode").onclick=()=>setMode(false);$("nightMode").onclick=()=>setMode(true);
$("eraPrev").onclick=()=>chooseEra(selectedEra<0?0:selectedEra-1);$("eraNext").onclick=()=>chooseEra(selectedEra<0?0:selectedEra+1);
$("tunnelPreviews").onchange=()=>playerButton();$("consolePower").onclick=()=>isPlaying?playerButton():loadVideo();$("consoleNext").onclick=$("nextGame").onclick=nextGame;
$("robotHost").onclick=()=>historyOpen?closeHistory():showHistory();$("historySpeak").onclick=speak;$("historyStop").onclick=stopVoice;$("historyClose").onclick=closeHistory;
$("consoleCredits").onclick=()=>$("legalOpen").click();
document.addEventListener("visibilitychange",()=>{if(document.hidden){stopVoice();if(isPlaying)playerButton()}});
window.addEventListener("pagehide",()=>{stopVoice();clearPlayer()});
window.ClassicsRoom={selectGame};render();
})();
