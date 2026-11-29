# Enterprise AI P1 — accepted

28.11.2026. Source baseline 7e76670a292de7e4263872fafcdcba4e24828255.
Scope: public static browser experience only. No changes to live API,
GosVet, AppForge or Reliable Jobs logic. The existing Enterprise A
fixture in the shared model was corrected to the exact historical quotes.

## Browser/model acceptance

- 20/20 Node tests: 14 previous and six new Enterprise model tests.
- EA01–EA12, ET01–ET08: Chromium scenario tests and mounted contact
  journeys. Exact A answer, quotes, location and translation; partial
  and empty grants; unsupported question; independent Alice/Bob grants
  and historical UUIDs; synthetic 30/14-day conflict; technical panel;
  evidence links; reset/cancel; keyboard; 390px mobile.
- Profile/corpus/question/mode/grant changes clear all previous answer,
  sources and technical trace. No hidden or stale cross-profile result.
  Public fixtures are known; this is not an IAM test.
- Historical video only requested after an explicit click, no autoplay.
  No unexpected network requests, fetch/XHR or page errors.
- Original GosVet, AppForge and Reliable Jobs regressions passed.
- Isolated Engineering/Automation candidate: nested mounting, both
  conversion paths, correct development category, Automation source
  marker, local-only brief and return. Standalone Automation includes
  only Enterprise AI and its common static stylesheet. Engineering-only,
  EngDoc-only, Automation-only and combined packages verified.
- Runtime budget and generated Markdown/HTML/SEO checks passed.
  EngDoc's generated JS asset revision refreshed only because vertical.js
  is shared; its content and functionality are unchanged.
- Mobile 390x844: first action visible; full question readable; answer
  focus after request and return to controls. Review captures collected.

## Historical evidence, not new live results

A: EVIDENCE-2026-11-09-QWEN.md and EVIDENCE-2026-11-09-ANSWER.md.
Exact recorded answer and two original fragments; translation separately
marked. No invented UUID or full source material. B:
EP11-LIVE-QWEN-2026-11-15.md, two real Qwen/MCP/ONNX/PG browser agent
requests, separate signed HTTP search after offline grant revocation.
B has recorded answers and verified source names/UUIDs, not invented
quotes. C is a new deterministic synthetic conflict illustration.

No new live Qwen/Whisper/ONNX/PG run in P1. Historical live, scripted
regression and browser model evidence remain separate. Semantic accuracy,
Russian-language quality, production IAM, version conflicts in backend,
throughput, SLA and customer ROI are NOT TESTED. PILOT-ACCEPTANCE.md
remains a prospective template, not a customer report.

## Independent review

Codex CLI source-only review using full supplied specifications,
protocols and source files (shell namespace restriction prevents
sandbox execution). Findings addressed: precise historical B post-revoke
HTTP search vs agent run; correct evidence limitations and timing labels;
pinned historical B code link; language markers; video focus/announcement;
reset semantics; stale result/UUID assertions; mounted CTA and media tests.
Browser checks independently run by the implementer. Additional mobile
and click-before-initialization issues found and corrected in review.

## Owner acceptance and release boundary

29.11.2026: owner explicitly accepted the revised business experience in
chat. Windows RDC device comp remained offline, so interactive Windows
inspection by the implementer was not possible; the review package was
verified on the shared Windows disk and the actual Chromium runs took place
on rdc-project. No claim of a manual Windows RDC session.
The seven captures in public-demos/media/enterprise-ai-p1-*.png depict
the accepted browser model, not new backend/model tests. Original video
and screenshot of 09.11 are retained unchanged. Static portfolio only;
no external deployment or public live API.

## Business UX revision after owner feedback
The first screen was not understandable to the owner. Reworked the
candidate to lead with a support employee's concrete refund question,
a single find-answer button, the Russian translation of the recorded
answer, plain source names and explicit source verification. Advanced
scenario and permission switches are secondary; English originals
and technical evidence remain available. Repeated full model/browser
regression and all three mounted journeys. Updated candidate and captures
on the Windows shared disk. Owner acceptance confirmed on 29.11.2026.
