import {replay} from './model.mjs';
export const A_PROOF='EVIDENCE-2026-11-09-QWEN.md';
export const B_PROOF='EP11-LIVE-QWEN-2026-11-15.md';
export const QUESTIONS={refund:'В течение какого срока клиент может запросить возврат?',unknown:'Какие условия доставки?'};
const translation='Клиенты могут запросить возврат в течение 30 дней.';
const profiles={
  alice:{title:'alice-refund-policy.md',job:'ab5aff3f-5b41-4faf-b9b1-4f1d84454000',policy:'Alice Harbor'},
  bob:{title:'bob-refund-policy.md',job:'d36405e7-b784-4263-afbb-824544f000ef',policy:'Bob Valley'}
};
const initial=()=>({corpus:'A',profile:'alice',question:'refund',mode:'generated',grants:{doc:true,audio:true,alice:true,bob:true}});
export function createEnterprise(){
  let settings=initial(),result=null;
  const clone=x=>structuredClone(x);
  function change(key,value){
    if(key==='corpus'&&['A','B','C'].includes(value)){
      if(settings.corpus===value)return false;
      settings.corpus=value;settings.question='refund';settings.mode='generated';
    }else if(key==='profile'&&settings.corpus==='B'&&Object.hasOwn(profiles,value))settings.profile=value;
    else if(key==='question'&&Object.hasOwn(QUESTIONS,value)&&settings.corpus==='A')settings.question=value;
    else if(key==='mode'&&settings.corpus==='A'&&['generated','extractive'].includes(value))settings.mode=value;
    else if(key==='grant'&&value&&typeof value.enabled==='boolean'&&
      (settings.corpus==='A'&&['doc','audio'].includes(value.id)||settings.corpus==='B'&&value.id===settings.profile))settings.grants[value.id]=value.enabled;
    else return false;
    result=null;return true;
  }
  const refusal=(reason,answer)=>({kind:'refusal',reason,answer,sources:[],semanticVerified:false});
  function run(){
    const s=settings;
    if(s.corpus==='A'){
      const grants=['doc','audio'].filter(id=>s.grants[id]);
      if(!grants.length)result=refusal('no_access','Нет разрешённых источников. Ответ не формируется.');
      else if(s.question==='unknown')result=refusal('insufficient','В разрешённых учебных материалах недостаточно сведений о доставке. Уточните у ответственного сотрудника.');
      else {
        const r=replay({grants,scenario:s.question,mode:s.mode});
        const sources=r.sources.map(x=>({...x,translation,proof:A_PROOF,origin:'Исторический фрагмент A'}));
        result={kind:r.recorded?'replay':'extractive',answer:r.recorded?r.answer:null,
          translation:r.recorded?translation:null,sources,semanticVerified:false,
          reason:r.recorded?'exact_replay':'allowed_excerpt'};
      }
    }else if(s.corpus==='B'){
      if(!s.grants[s.profile])result=refusal('no_access','Нет разрешённых источников. Выполните проверку у владельца материалов.');
      else{
        const p=profiles[s.profile];
        result={kind:'replay',reason:'exact_replay',answer:'Customers may request a refund within 30 days under the '+p.policy+' policy.',
          translation:'Клиенты могут запросить возврат в течение 30 дней по правилам '+p.policy+'.',
          sources:[{title:p.title,job:p.job,proof:B_PROOF,origin:'Исторический источник B; точный фрагмент не опубликован'}],semanticVerified:false};
      }
    }else{
      result={kind:'conflict',reason:'conflicting_rules',answer:'В разрешённых материалах указаны разные сроки. Не могу подтвердить применимое правило; уточните у владельца инструкции.',
        sources:[{title:'Инструкция A',quote:'Срок 30 дней.',origin:'Синтетический учебный фрагмент C'},
          {title:'Инструкция B',quote:'Срок 14 дней.',origin:'Синтетический учебный фрагмент C'}],semanticVerified:false};
    }
    return clone(result);
  }
  return {change,run,reset(){settings=initial();result=null;},snapshot:()=>clone({settings,result})};
}
