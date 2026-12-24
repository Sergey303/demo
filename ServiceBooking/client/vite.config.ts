import react from "@vitejs/plugin-react";
import { defineConfig } from "vite";
const proxy = { "/api": process.env.BOOKING_API_URL || "http://127.0.0.1:5279" };
export default defineConfig({plugins:[react()],server:{proxy},preview:{proxy}});
