# Время — клиентский интерфейс
The UI uses PrimeReact and the operation-specific React Query hooks generated from the compiled manual ASP.NET Core controllers. No handwritten booking REST transport is used. The copied AppForge auth context/runtime retains credentials in memory. Reloading a page requires login again.

Build: `npm ci && npm run build`. Local development: `npm run dev -- --host 127.0.0.1` (Vite proxies /api to 127.0.0.1:5279). Use ../run-demo.py for full-stack launch with a disposable PostgreSQL instance and the local webhook receiver.

Regenerate contracts with ../regenerate-contract.sh; replace client/src/generated-ts from generated/booking-client as an explicit generated-artifact sync, preserving the hand-written UI. Production static build at dist/. Configure same-origin API routing and SPA fallback for /calendar/<slug>.

UI: use the palette icon in the header to select Lara light teal, light blue, light purple, or dark blue. Choice is stored locally. Theme CSS/fonts are copied from installed PrimeReact during prebuild/predev (no CDN dependency). Success feedback uses PrimeReact Toast; schedule save compares the semantic rule set to its saved snapshot.
