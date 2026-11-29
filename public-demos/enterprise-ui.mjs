import {createEnterprise,QUESTIONS,A_PROOF,B_PROOF} from './enterprise-model.mjs';
const $=id=>document.getElementById(id);
const el=(tag,text,cls)=>{const n=document.createElement(tag);if(text!==undefined)n.textContent=text;if(cls)n.className=cls;return n;};
const link=(file,label)=>{const a=el('a',label);a.href='https://github.com/Sergey303/demo/blob/main/enterprise-demo/'+file;return a;};
const english=(node)=>{node.lang='en';return node;};
const quote=s=>s.proof?english(el('blockquote',s.quote)):el('blockquote',s.quote);
const append=(node,...children)=>{node.append(...children);return node;};
const model=createEnterprise();
const labels={replay:'Запись реального ответа · REPLAY',extractive:'Ответ по разрешённым фрагментам · BROWSER-MODEL',refusal:'Нельзя ответить по имеющимся материалам · BROWSER-MODEL',conflict:'Учебный конфликт · BROWSER-MODEL'};
const grantNames={doc:'Сотрудник видит инструкцию',audio:'Сотрудник видит запись разговора',alice:'Грант выбранного профиля',bob:'Грант выбранного профиля'};
function sourceCard(s,i){
  const details=el('details',undefined,'ea-source');
  details.id='ea-source-'+(i+1);
  const name=s.title==='refund-policy.md'?'Инструкция о возврате':s.title==='refund-audio.wav'?'Запись разговора':s.title;
  details.append(el('summary',(i+1)+'. '+name+' — проверить фрагмент'),el('p',s.title+' · '+s.origin,'muted'));
  if(s.job)details.append(el('p','Job UUID: '+s.job,'ea-id'));
  if(s.location)details.append(el('p',s.location));
  if(s.translation)details.append(el('p','Перевод: '+s.translation));
  if(s.quote)details.append(quote(s));
  else details.append(el('p','Точный оригинал и диапазон не предъявлены в протоколе. Ответ Qwen не является цитатой документа.'));

  if(s.proof)details.append(link(s.proof,'Открыть историческое подтверждение'));
  return details;
}
function render(){
  const {settings:s,result:r}=model.snapshot();
  $('ea-corpus').value=s.corpus;$('ea-profile').value=s.profile;$('ea-mode').value=s.mode;
  $('ea-profile-box').hidden=s.corpus!=='B';$('ea-mode-box').hidden=s.corpus!=='A';
  $('ea-question').replaceChildren(...Object.entries(QUESTIONS).filter(([id])=>s.corpus==='A'||id==='refund').map(([id,text])=>{const o=el('option',id==='refund'?'Срок возврата':'Условия доставки');o.value=id;return o;}));
  $('ea-question').value=s.question;$('ea-current-question').textContent=QUESTIONS[s.question];
  const ids=s.corpus==='A'?['doc','audio']:s.corpus==='B'?[s.profile]:[];
  const visible=s.corpus==='A'?[...(s.grants.doc?['Инструкция компании о возврате']:[]),...(s.grants.audio?['Запись разговора о возврате']:[])]:s.corpus==='B'?(s.grants[s.profile]?['Инструкция, разрешённая этому сотруднику']:[]):['Инструкция A','Инструкция B'];
  $('ea-materials-list').replaceChildren(...(visible.length?visible:['Нет доступных материалов']).map(x=>el('li',x)));
  $('ea-situation').textContent={A:'Найдите правило и проверьте, на чём основан ответ.',B:'У двух сотрудников разные разрешения. Смените сотрудника и сравните источники.',C:'Два документа содержат разные сроки, а приоритет не установлен.'}[s.corpus];
  $('ea-grants').replaceChildren(...ids.map(id=>{
    const label=el('label',undefined,'ea-check'),check=el('input');check.type='checkbox';check.id='ea-grant-'+id;check.checked=s.grants[id];
    check.onchange=()=>{change('grant',{id,enabled:check.checked});$('ea-grant-'+id)?.focus();};
    return append(label,check,document.createTextNode(' '+grantNames[id]));
  }));
  if(!ids.length)$('ea-grants').append(el('p','Обе учебные инструкции разрешены, приоритет не задан.'));
  const out=$('ea-output');out.replaceChildren();$('ea-sources').replaceChildren();
  if(!r)out.append(el('p','Выполните новый запрос — нажмите «Найти ответ в материалах».'));
  else{
    out.append(el('p',labels[r.kind],'ea-badge'));
    if(r.translation){
      out.append(el('p',r.translation,'ea-answer'));
      const original=el('details',undefined,'ea-original');original.append(el('summary','Оригинальный ответ Qwen (английский)'),english(el('p',r.answer)));out.append(original);
    }else if(r.answer)out.append(el('p',r.answer,'ea-answer'));
    if(r.translation)out.append(el('p','Ответ выше — русский перевод записи.','muted'));
    if(r.kind==='extractive'){
      out.append(el('p',r.sources[0].translation,'ea-answer'),el('p','Перевод разрешённой выдержки. Новый ответ Qwen не генерируется.','muted'));
    }
    if(r.sources.length){$('ea-sources').append(el('h4','На чём основан ответ?'),...r.sources.map(sourceCard));}
    else $('ea-sources').append(el('p','Цитаты отсутствуют.','muted'));
  }
  const trace=$('ea-trace');
  trace.replaceChildren(el('p','Корпус '+s.corpus+' · '+(s.corpus==='B'?'учебный профиль '+s.profile:'без переключения профиля')),
    el('p','Вопрос: '+QUESTIONS[s.question]),el('p',r?labels[r.kind]+' · semantic_verified=false':'Выполните новый запрос.'));
  if(r?.kind==='replay')trace.append(english(el('p',r.answer)),el('p','Перевод: '+r.translation),el('p','Исходный вопрос записи: When can customers request a refund?'),el('p',s.corpus==='A'?'Исторические параметры A: top_k=5, mode=generated; вопрос переведён.':'B: исторический /enterprise-search/agent/run, фиксированный профиль; вопрос переведён.'));
  if(r)trace.append(el('p','Причина: '+r.reason+' · доступных источников в выводе: '+r.sources.length),
    ...r.sources.map(sourceCardForTrace));
}
function sourceCardForTrace(s){
  const box=el('article',undefined,'ea-trace-source');box.append(el('h4',s.title),el('p',s.origin));
  if(s.location)box.append(el('p',s.location));
  if(s.job)box.append(el('p','Job UUID: '+s.job,'ea-id'));
  if(s.quote)box.append(quote(s));else box.append(el('p','Точный quote не подтверждён.'));
  if(s.translation)box.append(el('p','Перевод: '+s.translation));
  if(s.proof)box.append(link(s.proof,'Протокол'));
  return box;
}
function change(k,v){if(model.change(k,v))render();}
$('ea-corpus').onchange=e=>change('corpus',e.target.value);
$('ea-profile').onchange=e=>change('profile',e.target.value);
$('ea-question').onchange=e=>change('question',e.target.value);
$('ea-mode').onchange=e=>change('mode',e.target.value);
$('ea-run').onclick=()=>{model.run();render();if(matchMedia('(max-width:680px)').matches)$('ea-result-title').focus();};
$('ea-back-question').onclick=e=>{e.preventDefault();$('ea-corpus').focus();};
$('ea-reset').onclick=()=>{if(confirm('Восстановить исходный набор и разрешения?')){model.reset();$('ea-settings').open=false;$('ea-tech').open=false;render();$('ea-run').focus();}};
$('ea-video').onclick=()=>{if($('ea-video-slot').children.length)return;const v=el('video');v.controls=true;v.tabIndex=0;v.setAttribute('aria-label','Историческое видео A');v.preload='metadata';v.poster='qwen.png';v.src='qwen.mp4';$('ea-video-slot').append(v);$('ea-video').disabled=true;$('ea-video-status').textContent='Историческое видео открыто. Для запуска нажмите воспроизведение.';v.focus();};
const rows=[
 ['WAV/Markdown, Whisper/ONNX/PG','LIVE A · 09.11.2026',A_PROOF,'PDF/OCR, русский ASR, большой корпус'],
 ['Дословный ответ, следующий запрос после revoke','LIVE EXACT · 09.11.2026','EVIDENCE-2026-11-09-ANSWER.md','Семантическая проверка всех выдержек'],
 ['Qwen3:8b, два источника','LIVE MODEL · 09.11.2026',A_PROOF,'Независимый benchmark faithfulness'],
 ['Отзыв в ходе генерации, JSON/ID','SCRIPTED-MODEL / PG / UNIT · 09.11.2026',A_PROOF,'Живая гонка Qwen, не абсолютный TOCTOU'],
 ['Два запроса агента с MCP; затем отдельный signed HTTP search после revoke','LIVE MODEL / PG / HTTP · 15.11.2026',B_PROOF,'SSO, не удаление ранее полученных копий'],
 ['Ограниченная MCP схема','SCRIPTED REGRESSION · 15.11.2026','EP11-MULTIUSER.md','Production security, универсальный агент'],
 ['Недостаток сведений и конфликт','BROWSER-MODEL · P1','DEMO_PRODUCT_BRIEF.md','Live-конфликт версий или калибровка отказа'],
 ['Скорость и экономика','LIVE A/B · исторические наблюдения',A_PROOF,'Latency/SLO, throughput, окупаемость']
];
for(const [title,kind,file,limit] of rows){
  const row=append(el('article',undefined,'ea-evidence-row'),el('h4',title),el('p',kind),link(file,'Протокол'),el('p','Не доказано: '+limit,'muted'));
  if(title==='Скорость и экономика')row.append(el('p','Наблюдения: 54,2 с видео всего A; 45/55 с полных операций B.'),link(B_PROOF,'Протокол B'));
  $('ea-evidence').append(row);
}
// Entry is a navigation hint, not identity or authorization.
const entry=document.body.dataset.entry==='automation'||(document.body.dataset.entry!=='engineering-only'&&new URLSearchParams(location.search).get('entry')==='automation');
if(entry){
  for(const a of document.querySelectorAll('.ea-order')){a.href='../../automation/?entry=enterprise-ai#contact';a.textContent='Обсудить процесс';}
  for(const a of document.querySelectorAll('.ea-return')){a.href='../../automation/#examples';a.textContent='К примерам Automation';}
}
render();
$("ea-run").disabled=false;
