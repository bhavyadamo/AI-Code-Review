const PptxGenJS = require("pptxgenjs");

const prs = new PptxGenJS();

// Theme colors
const BG = "0F172A";       // dark navy
const ACCENT = "6366F1";   // indigo
const WHITE = "FFFFFF";
const LIGHT = "E2E8F0";
const MUTED = "94A3B8";
const GREEN = "10B981";
const RED = "EF4444";
const YELLOW = "F59E0B";

prs.layout = "LAYOUT_WIDE"; // 13.33 x 7.5

// ─── helper: add a dark slide with a left accent bar ───────────────────────
function baseSlide(title, subtitle) {
  const slide = prs.addSlide();
  // background
  slide.addShape(prs.ShapeType.rect, { x: 0, y: 0, w: "100%", h: "100%", fill: { color: BG } });
  // accent bar
  slide.addShape(prs.ShapeType.rect, { x: 0, y: 0, w: 0.08, h: "100%", fill: { color: ACCENT } });
  if (title) {
    slide.addText(title, {
      x: 0.3, y: 0.25, w: 12.5, h: 0.65,
      fontSize: 28, bold: true, color: WHITE, fontFace: "Segoe UI"
    });
  }
  if (subtitle) {
    slide.addText(subtitle, {
      x: 0.3, y: 0.88, w: 12.5, h: 0.35,
      fontSize: 13, color: MUTED, fontFace: "Segoe UI"
    });
  }
  // divider line
  slide.addShape(prs.ShapeType.line, {
    x: 0.3, y: 1.12, w: 12.7, h: 0,
    line: { color: ACCENT, width: 1.5 }
  });
  return slide;
}

// ─── SLIDE 1: Title ─────────────────────────────────────────────────────────
{
  const slide = prs.addSlide();
  slide.addShape(prs.ShapeType.rect, { x: 0, y: 0, w: "100%", h: "100%", fill: { color: BG } });
  // gradient accent block
  slide.addShape(prs.ShapeType.rect, { x: 0, y: 0, w: 0.12, h: "100%", fill: { color: ACCENT } });
  slide.addShape(prs.ShapeType.rect, { x: 0, y: 5.8, w: "100%", h: 1.7, fill: { color: "1E293B" } });

  slide.addText("AI Code Review Assistant", {
    x: 0.5, y: 1.6, w: 12.3, h: 1.1,
    fontSize: 44, bold: true, color: WHITE, fontFace: "Segoe UI"
  });
  slide.addText("Integrated with Azure DevOps", {
    x: 0.5, y: 2.7, w: 12.3, h: 0.6,
    fontSize: 24, color: ACCENT, fontFace: "Segoe UI", bold: true
  });
  slide.addText("Automated, AI-powered pull request analysis using Gemini 2.5 Flash", {
    x: 0.5, y: 3.4, w: 12.3, h: 0.5,
    fontSize: 15, color: MUTED, fontFace: "Segoe UI"
  });
  slide.addText("Powered by  Gemini AI  ·  Azure DevOps  ·  .NET 8  ·  Angular 17", {
    x: 0.5, y: 6.0, w: 12.3, h: 0.4,
    fontSize: 12, color: MUTED, fontFace: "Segoe UI"
  });
}

// ─── SLIDE 2: Problem ───────────────────────────────────────────────────────
{
  const slide = baseSlide("The Problem", "Why manual code review isn't enough");

  const problems = [
    { icon: "⏱", text: "Manual reviews are slow and inconsistent across teams" },
    { icon: "🐛", text: "Critical bugs and security issues slip through PRs" },
    { icon: "😓", text: "Reviewers lack time to thoroughly analyze every changed file" },
    { icon: "📊", text: "No standardized risk scoring or severity classification" },
    { icon: "🔍", text: "Feedback is scattered — no aggregated pattern-level insights" },
  ];

  problems.forEach((p, i) => {
    const y = 1.4 + i * 1.0;
    // card bg
    slide.addShape(prs.ShapeType.rect, {
      x: 0.3, y, w: 12.5, h: 0.82,
      fill: { color: "1E293B" }, line: { color: "334155", width: 1 },
      rectRadius: 0.08
    });
    slide.addText(p.icon, { x: 0.45, y: y + 0.14, w: 0.55, h: 0.5, fontSize: 20 });
    slide.addText(p.text, {
      x: 1.05, y: y + 0.17, w: 11.5, h: 0.45,
      fontSize: 14, color: LIGHT, fontFace: "Segoe UI"
    });
  });
}

// ─── SLIDE 3: Solution ──────────────────────────────────────────────────────
{
  const slide = baseSlide("Our Solution", "One platform — review, risk, fix");

  const items = [
    { label: "AI Review",   desc: "Gemini 2.5 Flash analyzes PR diffs automatically",        color: ACCENT },
    { label: "Inline Comments", desc: "AI posts feedback directly on Azure DevOps PR threads", color: GREEN },
    { label: "Risk Scoring",    desc: "Critical / High / Medium / Low per pull request",       color: YELLOW },
    { label: "Auto Fix",        desc: "One-click AI fix suggestion committed to your branch",  color: "38BDF8" },
    { label: "Guidance",        desc: "Step-by-step implementation guidance for each issue",   color: "A78BFA" },
  ];

  items.forEach((it, i) => {
    const col = i < 3 ? 0 : 1;
    const row = i < 3 ? i : i - 3;
    const x = col === 0 ? 0.3 : 6.8;
    const y = 1.35 + row * 1.55;
    const w = 6.1;

    slide.addShape(prs.ShapeType.rect, {
      x, y, w, h: 1.35,
      fill: { color: "1E293B" }, line: { color: it.color, width: 1.5 },
      rectRadius: 0.1
    });
    slide.addShape(prs.ShapeType.rect, { x, y, w: 0.07, h: 1.35, fill: { color: it.color }, rectRadius: 0.05 });
    slide.addText(it.label, {
      x: x + 0.2, y: y + 0.15, w: w - 0.3, h: 0.4,
      fontSize: 15, bold: true, color: it.color, fontFace: "Segoe UI"
    });
    slide.addText(it.desc, {
      x: x + 0.2, y: y + 0.55, w: w - 0.3, h: 0.55,
      fontSize: 12.5, color: LIGHT, fontFace: "Segoe UI"
    });
  });
}

// ─── SLIDE 4: Architecture ──────────────────────────────────────────────────
{
  const slide = baseSlide("Architecture", "Two-tier platform with AI orchestration");

  const layers = [
    { label: "Angular 17 Frontend",  desc: "PR Dashboard · Review Panel · Fix Dialog · Risk Badges", color: "38BDF8", x: 0.3 },
    { label: ".NET 8 Web API",        desc: "ReviewOrchestrator · Rate Limiting · In-Memory Cache",  color: ACCENT,   x: 3.55 },
    { label: "Azure DevOps API",      desc: "Fetch PR Diffs · Post Inline Comments · Auto-Resolve",  color: GREEN,    x: 6.8  },
    { label: "Gemini 2.5 Flash",      desc: "Code Analysis · Fix Generation · RCA & Guidance",       color: "F472B6", x: 10.05 },
  ];

  layers.forEach((l) => {
    slide.addShape(prs.ShapeType.rect, {
      x: l.x, y: 1.35, w: 3.0, h: 2.4,
      fill: { color: "1E293B" }, line: { color: l.color, width: 1.5 }, rectRadius: 0.1
    });
    slide.addShape(prs.ShapeType.rect, { x: l.x, y: 1.35, w: 3.0, h: 0.07, fill: { color: l.color }, rectRadius: 0.05 });
    slide.addText(l.label, {
      x: l.x + 0.15, y: 1.55, w: 2.7, h: 0.5,
      fontSize: 13, bold: true, color: l.color, fontFace: "Segoe UI", align: "center"
    });
    slide.addText(l.desc, {
      x: l.x + 0.12, y: 2.2, w: 2.76, h: 1.2,
      fontSize: 11.5, color: LIGHT, fontFace: "Segoe UI", align: "center"
    });
  });

  // arrows between boxes
  [1, 2, 3].forEach((i) => {
    const ax = 0.3 + i * 3.25 - 0.12;
    slide.addShape(prs.ShapeType.line, {
      x: ax, y: 2.55, w: 0.37, h: 0,
      line: { color: MUTED, width: 1.5, endArrowType: "arrow" }
    });
  });

  // Data flow label
  slide.addText("Data Flow: Frontend  →  Backend  →  Azure DevOps  ↔  Gemini AI", {
    x: 0.3, y: 4.05, w: 12.7, h: 0.4,
    fontSize: 12, color: MUTED, fontFace: "Segoe UI", align: "center"
  });

  // Key facts row
  const facts = [
    { v: "10 files", l: "Max per review" },
    { v: "3.5s", l: "Delay between AI calls" },
    { v: "3×", l: "Retry on failure" },
    { v: "Temp 0.1", l: "Deterministic output" },
  ];
  facts.forEach((f, i) => {
    const fx = 0.3 + i * 3.25;
    slide.addShape(prs.ShapeType.rect, { x: fx, y: 4.6, w: 3.0, h: 1.1, fill: { color: "1E293B" }, rectRadius: 0.08 });
    slide.addText(f.v, { x: fx, y: 4.7, w: 3.0, h: 0.45, fontSize: 20, bold: true, color: ACCENT, fontFace: "Segoe UI", align: "center" });
    slide.addText(f.l, { x: fx, y: 5.15, w: 3.0, h: 0.35, fontSize: 11, color: MUTED, fontFace: "Segoe UI", align: "center" });
  });
}

// ─── SLIDE 5: Workflow & Benefits ───────────────────────────────────────────
{
  const slide = baseSlide("Workflow & Benefits", "From PR open to fix applied — in minutes");

  // Workflow steps (left half)
  const steps = [
    "Developer opens a Pull Request in Azure DevOps",
    "Reviewer clicks  Run AI Review  in the dashboard",
    "AI analyzes changed files & posts inline comments",
    "Risk score + Root Cause Analysis generated instantly",
    "Developer applies AI-suggested fix in one click",
  ];

  steps.forEach((s, i) => {
    const y = 1.35 + i * 1.0;
    slide.addShape(prs.ShapeType.rect, {
      x: 0.3, y, w: 0.5, h: 0.5,
      fill: { color: ACCENT }, rectRadius: 0.25
    });
    slide.addText(String(i + 1), { x: 0.3, y: y + 0.02, w: 0.5, h: 0.45, fontSize: 14, bold: true, color: WHITE, align: "center" });
    slide.addText(s, { x: 0.95, y: y + 0.05, w: 5.7, h: 0.42, fontSize: 12.5, color: LIGHT, fontFace: "Segoe UI" });
  });

  // connector line
  slide.addShape(prs.ShapeType.line, { x: 0.55, y: 1.85, w: 0, h: 3.6, line: { color: ACCENT, width: 1, dashType: "dash" } });

  // Benefits (right half)
  const benefits = [
    { icon: "⚡", text: "Reviews done in minutes, not hours" },
    { icon: "✅", text: "Consistent quality across all PRs" },
    { icon: "🛡", text: "Fewer bugs reaching production" },
    { icon: "🎯", text: "Engineers focus on logic, not boilerplate" },
    { icon: "📈", text: "Pattern insights improve team standards" },
  ];

  slide.addText("KEY BENEFITS", {
    x: 7.0, y: 1.3, w: 5.8, h: 0.35,
    fontSize: 11, bold: true, color: ACCENT, fontFace: "Segoe UI", align: "left"
  });

  benefits.forEach((b, i) => {
    const y = 1.7 + i * 0.95;
    slide.addShape(prs.ShapeType.rect, {
      x: 7.0, y, w: 5.9, h: 0.78,
      fill: { color: "1E293B" }, line: { color: "334155", width: 1 }, rectRadius: 0.07
    });
    slide.addText(b.icon, { x: 7.1, y: y + 0.1, w: 0.5, h: 0.5, fontSize: 18 });
    slide.addText(b.text, { x: 7.65, y: y + 0.17, w: 5.1, h: 0.4, fontSize: 13, color: LIGHT, fontFace: "Segoe UI" });
  });
}

// ─── Save ───────────────────────────────────────────────────────────────────
prs.writeFile({ fileName: "e:/Project-AI/AI-Code-review-Claude/AI-Code-Review-Presentation.pptx" })
  .then(() => console.log("✅  Saved: AI-Code-Review-Presentation.pptx"))
  .catch(e => console.error("❌", e));
