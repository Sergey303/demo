import { lazy, type ReactNode } from "react";
const PermissionsPage = lazy(() => import("./generated-ts/permissions/pages/PermissionsPage.generated").then((module) => ({ default: module.PermissionsPage })));
const RolepermissionsPage = lazy(() => import("./generated-ts/rolepermissions/pages/RolepermissionsPage.generated").then((module) => ({ default: module.RolepermissionsPage })));
const RolesPage = lazy(() => import("./generated-ts/roles/pages/RolesPage.generated").then((module) => ({ default: module.RolesPage })));

export interface GeneratedPage {
  route: string;
  title: string;
  element: ReactNode;
}

export const generatedPages: GeneratedPage[] = [
  { route: "/permissions", title: "Permissions", element: <PermissionsPage /> },
  { route: "/rolepermissions", title: "Rolepermissions", element: <RolepermissionsPage /> },
  { route: "/roles", title: "Roles", element: <RolesPage /> },
];
