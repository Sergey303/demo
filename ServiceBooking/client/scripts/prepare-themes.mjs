import { copyFileSync, mkdirSync } from "node:fs";
import { fileURLToPath } from "node:url";
import { join } from "node:path";
const root=fileURLToPath(new URL("../",import.meta.url));
const source=join(root,"node_modules/primereact/resources/themes");
const target=join(root,"public/themes");
const themes=["lara-light-teal","lara-light-blue","lara-light-purple","lara-dark-blue"];
mkdirSync(join(target,"fonts"),{recursive:true});
for(const theme of themes)copyFileSync(join(source,theme,"theme.css"),join(target,theme+".css"));
for(const file of ["InterVariable.woff2","InterVariable-Italic.woff2"])
 copyFileSync(join(source,themes[0],"fonts",file),join(target,"fonts",file));
copyFileSync(join(root,"node_modules/primereact/LICENSE.md"),join(target,"LICENSE-PrimeReact.md"));
