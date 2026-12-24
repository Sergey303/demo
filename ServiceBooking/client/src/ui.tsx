import { createContext, useCallback, useContext, useEffect, useRef, useState, type ReactNode } from "react";
import { Button } from "primereact/button";
import { Menu } from "primereact/menu";
import { Toast } from "primereact/toast";
type Notify = (summary: string, severity?: "success"|"info"|"warn"|"error")=>void;
const FeedbackContext=createContext<Notify>(()=>{});
export function FeedbackProvider({children}:{children:ReactNode}){
 const toast=useRef<Toast>(null);
 const notify=useCallback<Notify>((summary,severity="success")=>toast.current?.show({severity,summary,life:3500}),[]);
 return <FeedbackContext.Provider value={notify}><Toast ref={toast} position="top-right"/>{children}</FeedbackContext.Provider>;
}
export const useFeedback=()=>useContext(FeedbackContext);
const themes=[
 {key:"lara-light-teal",label:"Бирюзовая",icon:"pi pi-sun"},
 {key:"lara-light-blue",label:"Синяя",icon:"pi pi-sun"},
 {key:"lara-light-purple",label:"Фиолетовая",icon:"pi pi-sun"},
 {key:"lara-dark-blue",label:"Тёмная",icon:"pi pi-moon"}
] as const;
type Theme=(typeof themes)[number]["key"];
function initialTheme():Theme{
 try{const value=localStorage.getItem("booking-theme");if(themes.some(t=>t.key===value))return value as Theme;}catch{}
 return "lara-light-teal";
}
export function ThemePicker(){
 const [theme,changeTheme]=useState<Theme>(initialTheme);
 const menu=useRef<Menu>(null);
 useEffect(()=>{
  const link=document.getElementById("booking-theme") as HTMLLinkElement|null;
  const href="/themes/"+theme+".css";
  if(link&&link.getAttribute("href")!==href)link.href=href;
  document.documentElement.dataset.theme=theme;
  try{localStorage.setItem("booking-theme",theme)}catch{}
 },[theme]);
 return <><Menu ref={menu} popup id="theme-menu" model={themes.map(t=>({label:t.label,icon:t.key===theme?"pi pi-check":t.icon,command:()=>changeTheme(t.key)}))}/>
 <Button text rounded icon="pi pi-palette" className="theme-button" aria-label="Выбрать тему" aria-controls="theme-menu" aria-haspopup="menu" title="Выбрать тему" onClick={e=>menu.current?.toggle(e)}/></>;
}
