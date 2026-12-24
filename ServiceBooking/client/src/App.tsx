import { useEffect, useState } from "react";
import { useQueryClient } from "@tanstack/react-query";
import { Button } from "primereact/button";
import { InputText } from "primereact/inputtext";
import { InputOtp } from "primereact/inputotp";
import { Dropdown } from "primereact/dropdown";
import { InputNumber } from "primereact/inputnumber";
import { Dialog } from "primereact/dialog";
import { Card } from "primereact/card";
import { Tag } from "primereact/tag";
import { Message } from "primereact/message";
import { BrowserHttpError } from "./generated-ts/runtime/browserHttpClient";
import { ThemePicker, useFeedback } from "./ui";
import { useAuth } from "./auth/AuthProvider";
import { setAuthSession } from "./auth/authApi";
import { usePhoneAuthControllerRequestCodeMutation as useRequest } from "./generated-ts/operations/usePhoneAuthControllerRequestCodeMutation.react-mutation.generated";
import { usePhoneAuthControllerVerifyCodeMutation as useVerify } from "./generated-ts/operations/usePhoneAuthControllerVerifyCodeMutation.react-mutation.generated";
import { useBookingWorkflowControllerMeQuery as useMe } from "./generated-ts/operations/useBookingWorkflowControllerMeQuery.react-query.generated";
import { useBookingWorkflowControllerCreateBusinessMutation as useCreate } from "./generated-ts/operations/useBookingWorkflowControllerCreateBusinessMutation.react-mutation.generated";
import { useBookingWorkflowControllerGetScheduleQuery as useSchedule } from "./generated-ts/operations/useBookingWorkflowControllerGetScheduleQuery.react-query.generated";
import { useBookingWorkflowControllerPutScheduleMutation as useSaveSchedule } from "./generated-ts/operations/useBookingWorkflowControllerPutScheduleMutation.react-mutation.generated";
import { useBookingWorkflowControllerCalendarQuery as useCalendar } from "./generated-ts/operations/useBookingWorkflowControllerCalendarQuery.react-query.generated";
import { useBookingWorkflowControllerBookMutation as useBook } from "./generated-ts/operations/useBookingWorkflowControllerBookMutation.react-mutation.generated";
import { useBookingWorkflowControllerMyBookingsQuery as useBookings } from "./generated-ts/operations/useBookingWorkflowControllerMyBookingsQuery.react-query.generated";
import { useBookingWorkflowControllerCancelMutation as useCancel } from "./generated-ts/operations/useBookingWorkflowControllerCancelMutation.react-mutation.generated";
import { useBookingWorkflowControllerOwnerBookingsQuery as useRoster } from "./generated-ts/operations/useBookingWorkflowControllerOwnerBookingsQuery.react-query.generated";
import type { ScheduleRuleInput } from "./generated-ts/booking-workflow/types/ScheduleRuleInput.generated";
import type { BusinessView } from "./generated-ts/booking-workflow/types/BusinessView.generated";
import type { SlotView } from "./generated-ts/booking-workflow/types/SlotView.generated";
const days = ["Пн","Вт","Ср","Чт","Пт","Сб","Вс"].map((label,i)=>({label,value:i+1}));
const modes = [{label:"Индивидуально",value:"Individual"},{label:"Группа",value:"Group"}];
const signature=(rules:ScheduleRuleInput[])=>rules.map(x=>[x.weekday,x.startMinute,x.endMinute,x.mode,x.capacity].join("|")).sort().join(";");
const makeRule = ():ScheduleRuleInput => ({weekday:1,startMinute:600,endMinute:660,mode:"Individual",capacity:1});
const fmt=(utc:string,tz:string,kind:"date"|"time"|"both"="both")=>new Intl.DateTimeFormat("ru-RU",{timeZone:tz,...(kind==="time"?{}:{day:"numeric",month:"short",weekday:"short"}),...(kind==="date"?{}:{hour:"2-digit",minute:"2-digit"})}).format(new Date(utc));
const time=(m:number)=>[Math.floor(m/60),m%60].map(x=>String(x).padStart(2,"0")).join(":");
const times=Array.from({length:47},(_,i)=>({label:time(i*30),value:i*30}));
const endTimes=(start:number)=>Array.from({length:Math.floor((1440-start)/60)},(_,i)=>({label:time(start+(i+1)*60),value:start+(i+1)*60}));
const scheduleError=(rules:ScheduleRuleInput[])=>{
 if(rules.length>70)return "Не более 70 рабочих интервалов.";
 for(const [i,r] of rules.entries()){
  if(r.startMinute<0||r.endMinute>1440||r.endMinute<=r.startMinute||(r.endMinute-r.startMinute)%60!==0)return "Интервал "+(i+1)+": продолжительность должна быть кратна 60 минутам.";
  if(!Number.isInteger(r.capacity)||r.mode==="Group"&&(r.capacity<2||r.capacity>100))return "Интервал "+(i+1)+": для группы укажите от 2 до 100 мест.";
  if(rules.some((v,j)=>j<i&&v.weekday===r.weekday&&v.startMinute<r.endMinute&&r.startMinute<v.endMinute))return "Интервал "+(i+1)+" пересекается с другим интервалом в тот же день.";
 }
 return "";
};
const nextRule=(rules:ScheduleRuleInput[]):ScheduleRuleInput|undefined=>{
 for(let weekday=1;weekday<=7;weekday++)for(const startMinute of [600,660,720,780,840,900,960,1020,1080,1140,1200,1260,1320,1380,0,60,120,180,240,300,360,420,480,540]){
  if(!rules.some(r=>r.weekday===weekday&&r.startMinute<startMinute+60&&startMinute<r.endMinute))return {...makeRule(),weekday,startMinute,endMinute:startMinute+60};
 }
};
const authError=(error:unknown)=>error instanceof BrowserHttpError?(error.status===401?"Неверный код подтверждения. Для демо используйте 0000.":error.status===400?"Проверьте номер телефона и имя/фамилию нового пользователя.":"Не удалось войти. Повторите попытку."):"Не удалось войти. Повторите попытку.";
const saveError=(error:unknown)=>error instanceof BrowserHttpError&&error.status===409?"Расписание конфликтует с уже подтверждённой записью. Измените время или количество мест.":"Не удалось сохранить расписание. Проверьте рабочие интервалы.";
function Err({error}:{error:unknown}){return error?<Message severity="error" text="Не удалось выполнить действие. Проверьте данные, доступность места и повторите попытку."/>:null;}
function Empty({children}:{children:React.ReactNode}){return <p className="muted">{children}</p>;}
const publicDemo = import.meta.env.VITE_BOOKING_PUBLIC_DEMO === "true";
const fakePhone = () => "+1000" + String(crypto.getRandomValues(new Uint32Array(1))[0] % 10000000).padStart(7,"0");
function Login({onAuthenticated}:{onAuthenticated?:()=>void}={}){
 const [phone,P]=useState(()=>{if(!publicDemo)return "";try{return localStorage.getItem("booking-last-demo-phone")||fakePhone()}catch{return fakePhone()}}),[firstName,F]=useState(""),[lastName,L]=useState(""),[code,C]=useState(""),[step,S]=useState(false);
 const req=useRequest(),verify=useVerify(),cache=useQueryClient();
 useEffect(()=>{if(step)document.querySelector<HTMLInputElement>(".login .p-inputotp input")?.focus()},[step]);
 return <Card className="login"><h2>Войти или зарегистрироваться</h2><Empty>В демо код подтверждения — 0000. SMS не отправляется.</Empty>{publicDemo&&<Message severity="warn" text="Общедоступное демо. Используйте только вымышленные имена и тестовый номер +1000…; введённые данные могут быть доступны другим посетителям."/>}
 <form onSubmit={async e=>{e.preventDefault();try{if(!step){await req.mutateAsync({phone});S(true);}else{const r=await verify.mutateAsync({phone,code,firstName:firstName.trim()||(publicDemo?"Демо":undefined),lastName:lastName.trim()||(publicDemo?"Клиент":undefined)});if(publicDemo){try{localStorage.setItem("booking-last-demo-phone",phone)}catch{}}cache.clear();setAuthSession(r);onAuthenticated?.();}}catch{}}}>
 <label>Телефон<InputText type="tel" placeholder={publicDemo?"+10000000101":"+7 900 000 00 00"} value={phone} onChange={e=>{P(e.target.value);S(false);C("");req.reset();verify.reset();}} required/></label>{publicDemo&&<Button type="button" label="Другой тестовый номер" icon="pi pi-refresh" outlined onClick={()=>{P(fakePhone());F("");L("");C("");S(false);req.reset();verify.reset()}}/>}
 {step&&<><div className="formrow"><label>Имя<InputText maxLength={80} value={firstName} onChange={e=>F(e.target.value)} placeholder="Новому клиенту"/></label><label>Фамилия<InputText maxLength={80} value={lastName} onChange={e=>L(e.target.value)} placeholder="Новому клиенту"/></label></div>{publicDemo&&<Empty>Можно оставить имя и фамилию пустыми: для нового номера будут использованы «Демо Клиент».</Empty>}<label>Код<InputOtp length={4} integerOnly value={code} onChange={e=>C(String(e.value??""))}/></label></>}
 {!!(req.error||verify.error)&&<Message severity="error" text={authError(req.error||verify.error)}/>}<Button icon={step?"pi pi-sign-in":"pi pi-mobile"} label={step?"Войти":"Получить код"} type="submit" loading={req.isPending||verify.isPending} disabled={!phone.trim()||step&&code.length!==4}/></form></Card>
}
function CreateBusiness(){
 const [name,N]=useState(""),[zone,Z]=useState(Intl.DateTimeFormat().resolvedOptions().timeZone||"Asia/Novosibirsk");const m=useCreate();
 return <Card><h2>Создайте свой календарь</h2><Empty>Настройте рабочие дни и поделитесь ссылкой.</Empty><form onSubmit={e=>{e.preventDefault();m.mutate({name:name.trim()||null,timeZoneId:zone});}}><label>Название (необязательно)<InputText maxLength={140} value={name} onChange={e=>N(e.target.value)} placeholder="Например, Студия танцев"/></label><label>Часовой пояс<Dropdown value={zone} options={Array.from(new Set([zone,"Asia/Novosibirsk","Europe/Moscow","Asia/Yekaterinburg","Asia/Vladivostok","UTC"]))} onChange={e=>Z(e.value)}/></label><Err error={m.error}/><Button icon="pi pi-plus-circle" type="submit" label="Создать" loading={m.isPending}/></form></Card>
}
function Schedule({business:b}:{business:BusinessView}){
 const q=useSchedule(),m=useSaveSchedule(),r=useRoster();const [rules,R]=useState<ScheduleRuleInput[]>([]),[saved,Saved]=useState<ScheduleRuleInput[]|null>(null);
 const notify=useFeedback();
 useEffect(()=>{if(q.data&&saved===null){R(q.data.rules);Saved(q.data.rules)}},[q.data,saved]);
 const dirty=saved!==null&&signature(rules)!==signature(saved);const validation=scheduleError(rules);const additional=nextRule(rules);
 const save=async()=>{if(!dirty||m.isPending||validation)return;try{const response=await m.mutateAsync({rules});R(response.rules);Saved(response.rules);notify("Расписание сохранено")}catch(error){notify(saveError(error),"error")}};
 const patch=(i:number,p:Partial<ScheduleRuleInput>)=>R(a=>a.map((x,j)=>i===j?{...x,...p}:x));
 const url=window.location.origin+"/calendar/"+b.slug;
 return <><Card><h2>{b.name}</h2><Empty>Поделитесь ссылкой с клиентами · {b.timeZoneId}</Empty><div className="share"><InputText readOnly value={url}/><Button label="Копировать" icon="pi pi-copy" onClick={async()=>{try{await navigator.clipboard.writeText(url);notify("Ссылка скопирована")}catch{notify("Не удалось скопировать ссылку","error")}}}/><a className="open-link" href={url} target="_blank" rel="noreferrer"><i className="pi pi-external-link" aria-hidden="true"/> Открыть</a></div></Card>
 <Card><div className="heading"><div><h2>Расписание</h2><Empty>60 минут · ближайшие 30 дней</Empty></div><Button label="Добавить" icon="pi pi-plus" outlined disabled={saved===null||m.isPending||!additional||rules.length>=70} onClick={()=>R(a=>{const next=nextRule(a);return next?[...a,next]:a})}/></div>
 <div className="rules">{rules.map((x,i)=><div className="rule" key={i}><label>День<Dropdown disabled={m.isPending} options={days} value={x.weekday} onChange={e=>patch(i,{weekday:e.value})}/></label><label>С<Dropdown disabled={m.isPending} value={x.startMinute} options={times} onChange={e=>{const start=e.value as number;const length=Math.max(60,x.endMinute-x.startMinute);const end=start+Math.min(length,Math.floor((1440-start)/60)*60);patch(i,{startMinute:start,endMinute:end})}}/></label><label>До<Dropdown disabled={m.isPending} value={x.endMinute} options={endTimes(x.startMinute)} onChange={e=>patch(i,{endMinute:e.value})}/></label><label>Формат<Dropdown disabled={m.isPending} options={modes} value={x.mode} onChange={e=>patch(i,{mode:e.value,capacity:e.value==="Individual"?1:Math.max(2,x.capacity)})}/></label><label>Мест<InputNumber value={x.capacity} min={x.mode==="Group"?2:1} max={100} disabled={m.isPending||x.mode==="Individual"} onValueChange={e=>patch(i,{capacity:e.value??2})}/></label><Button text icon="pi pi-trash" aria-label="Удалить" disabled={m.isPending} onClick={()=>R(a=>a.filter((_,j)=>i!==j))}/></div>)}</div>
 {!rules.length&&<Empty>Добавьте первый рабочий интервал.</Empty>}<Err error={q.error}/>{validation&&<Message severity="warn" text={validation}/>}<div className="schedule-actions"><Button icon="pi pi-save" label="Сохранить расписание" loading={m.isPending} disabled={!dirty||m.isPending||!!validation} onClick={()=>void save()}/>{dirty&&<span className="muted">Есть несохранённые изменения</span>}</div></Card>
 <Card><h2>Записи клиентов</h2>{r.data?.bookings.length?r.data.bookings.map(x=><div className="booking" key={x.id}><div><strong>{x.firstName} {x.lastName}</strong><Empty>{fmt(x.startsAtUtc,b.timeZoneId)} · {x.phone}</Empty></div><Tag value={x.status==="Confirmed"?"Подтверждена":"Отменена"} severity={x.status==="Confirmed"?"success":"secondary"}/></div>):<Empty>Пока записей нет.</Empty>}<Err error={r.error}/></Card></>
}
function MyBookings(){
 const q=useBookings(),notify=useFeedback(),m=useCancel();
 const cancel=async(id:string)=>{if(!window.confirm("Отменить запись?"))return;try{await m.mutateAsync({id});notify("Запись отменена")}catch{notify("Не удалось отменить запись","error")}};
 return <Card><h2>Мои записи</h2>{q.isLoading?<Empty>Загрузка…</Empty>:q.data?.bookings.length?q.data.bookings.map(x=><div className="booking" key={x.id}><div><strong>{x.businessName}</strong><Empty>{fmt(x.startsAtUtc,x.timeZoneId)} · {x.mode==="Group"?"Группа":"Индивидуально"}</Empty></div>{x.status==="Confirmed"?<Button label="Отменить" icon="pi pi-times-circle" outlined severity="danger" disabled={new Date(x.startsAtUtc)<=new Date()} loading={m.isPending} onClick={()=>void cancel(x.id)}/>:<Tag value="Отменена" severity="secondary"/>}</div>):<Empty>У вас пока нет записей.</Empty>}<Err error={q.error||m.error}/></Card>
}
function Calendar({slug}:{slug:string}){
 const {session}=useAuth();const q=useCalendar({slug});const notify=useFeedback();const m=useBook();const [selected,S]=useState<SlotView|null>(null),[date,D]=useState(""),[authOpen,A]=useState(false);
 const book=async()=>{if(!selected||m.isPending)return;try{await m.mutateAsync({slug,body:{slotId:selected.id}});notify("Запись подтверждена!")}catch{notify("Не удалось подтвердить запись","error")}};
 const a=q.data;const dates=a?Array.from(new Set(a.slots.map(s=>fmt(s.startsAtUtc,a.timeZoneId,"date")))):[];
 useEffect(()=>{if(dates.length&&!dates.includes(date))D(dates[0]);},[dates.join("|"),date]);
 if(q.isLoading)return <Card>Загрузка…</Card>;if(!a)return <Card><h2>Календарь не найден</h2><Err error={q.error}/></Card>;
 const slots=a.slots.filter(s=>fmt(s.startsAtUtc,a.timeZoneId,"date")===date);
 return <><Card><div className="heading"><div><h1>{a.name}</h1><Empty>Выберите день и время · 60 минут</Empty></div><Tag value="Онлайн-запись" severity="success"/></div><div className="dates">{dates.map(d=><Button key={d} icon="pi pi-calendar" label={d} outlined={d!==date} disabled={m.isPending} onClick={()=>{D(d);S(null);m.reset()}}/>)}</div>
 <div className="slots">{slots.map(x=><button key={x.id} className={"slot "+(selected?.id===x.id?"selected":"")} disabled={x.available===0||m.isPending} onClick={()=>{S(x);m.reset()}}><strong><i className="pi pi-clock" aria-hidden="true"/> {fmt(x.startsAtUtc,a.timeZoneId,"time")}</strong><span>{x.mode==="Group"?"Группа":"Индивидуально"}</span><small>{x.available?"Свободно: "+x.available:"Нет мест"}</small></button>)}</div>{!slots.length&&<Empty>Нет доступных интервалов.</Empty>}
 {selected&&!m.isSuccess&&<div className="confirm"><strong>{fmt(selected.startsAtUtc,a.timeZoneId)}</strong>{session?<Button label={m.isPending?"Записываем…":"Записаться"} icon="pi pi-check" disabled={m.isSuccess||m.isPending} loading={m.isPending} onClick={()=>void book()}/>:<Button label="Записаться" icon="pi pi-sign-in" onClick={()=>A(true)}/>}</div>}
 {m.isSuccess&&m.data&&<Message severity="success" text={"Запись подтверждена: "+m.data.businessName+" · "+fmt(m.data.startsAtUtc,m.data.timeZoneId)+" · "+(m.data.mode==="Group"?"Группа":"Индивидуально")}/>}<Err error={m.error}/></Card><Dialog visible={authOpen&&!session} onHide={()=>A(false)} modal draggable={false} resizable={false} header="Подтверждение телефона" style={{width:"32rem",maxWidth:"95vw"}}><Login onAuthenticated={()=>{A(false);void book()}}/></Dialog>{session&&<MyBookings/>}</>
}
function Dashboard(){const {session}=useAuth();const me=useMe({enabled:!!session});const [tab,T]=useState("bookings");
 if(!session)return <div className="landing"><div><span className="eyebrow">Удобная онлайн-запись</span><h1>Ваше время.<br/>Ваши клиенты.</h1><Empty>Создайте расписание за несколько минут. Клиенты сами выберут удобное время.</Empty></div><Login/></div>;
 return <><h1>Здравствуйте{me.data?", "+me.data.firstName:""}!</h1><div className="dates"><Button icon="pi pi-calendar-clock" label="Мои записи" outlined={tab!=="bookings"} onClick={()=>T("bookings")}/><Button icon="pi pi-briefcase" label="Мой бизнес" outlined={tab!=="business"} onClick={()=>T("business")}/></div><Err error={me.error}/>{tab==="bookings"?<MyBookings/>:me.isLoading?<Card>Загрузка…</Card>:me.data?.business?<Schedule business={me.data.business}/>:<CreateBusiness/>}</>
}
export function App(){const {session,logout,loading}=useAuth();const slug=location.pathname.match(/^\/calendar\/([a-zA-Z0-9-]+)\/?$/)?.[1];return <><header><div className="header-inner"><a href="/" className="brand"><i className="pi pi-calendar" aria-hidden="true"/> Время<span>.</span></a><div className="right"><span className="demo">Демо-режим</span><ThemePicker/>{session&&<Button text label="Выйти" icon="pi pi-sign-out" loading={loading} onClick={()=>void logout()}/>}</div></div></header><main>{slug?<Calendar slug={slug}/>:<Dashboard/>}</main><footer>Время · демонстрационный прототип онлайн-записи</footer></>}
