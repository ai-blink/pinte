import fs from "node:fs/promises";
import path from "node:path";
import { pathToFileURL } from "node:url";
import { Presentation, PresentationFile } from "@oai/artifact-tool";

const workspaceDir = "C:/ai/projects/magnifier";
const SKILL_DIR = "C:/Users/user/.codex/plugins/cache/openai-primary-runtime/presentations/26.904.11930/skills/presentations";
const RUNTIME_PYTHON = "C:/Users/user/.cache/codex-runtimes/codex-primary-runtime/dependencies/python/python.exe";
const TMP_DIR = path.join(workspaceDir, ".deck-build");
const ASSET_DIR = path.join(TMP_DIR, "assets");
const FINAL_PPTX = path.join(workspaceDir, "output", "태양계_대학원_강의_애니메이션_최종.pptx");
const STAGING_DIR = path.join(workspaceDir, ".codex-finalizer");

const {
  resolvePresentationFont,
  finalizePresentation,
} = await import(pathToFileURL(path.join(SKILL_DIR, "container_tools", "artifact_tool_utils.mjs")).href);

const FONT = resolvePresentationFont({ fontFamily: "Noto Sans KR" });
const C = {
  bg: "#050811",
  bg2: "#091322",
  white: "#F5F7FB",
  soft: "#B8C3D7",
  muted: "#75829A",
  aqua: "#76D7FF",
  blue: "#5A8CFF",
  gold: "#FFC56D",
  coral: "#FF8C78",
  ice: "#CFE9FF",
  line: "#25334A",
};
const W = 1280;
const H = 720;

await fs.mkdir(TMP_DIR, { recursive: true });
await fs.mkdir(STAGING_DIR, { recursive: true });
await fs.mkdir(path.dirname(FINAL_PPTX), { recursive: true });

const assets = {};
for (const name of [
  "solar-system-montage.jpg",
  "protoplanetary-disk.jpg",
  "earth-blue-marble.jpg",
  "jupiter-juno.jpg",
  "saturn-cassini.jpg",
  "pluto-heart.jpg",
  "asteroid-belt.jpg",
  "pale-blue-dot.jpg",
  "earth-saturn-rings.jpg",
  "sun-nustar.jpg",
  "k2-138-system.jpg",
  "jovian-family.jpg",
]) {
  assets[name] = await fs.readFile(path.join(ASSET_DIR, name));
}

const presentation = Presentation.create({ slideSize: { width: W, height: H } });

function text(slide, value, position, options = {}) {
  const shape = slide.shapes.add({
    geometry: "textbox",
    position,
    fill: "none",
    line: { style: "solid", fill: "none", width: 0 },
  });
  shape.text = value;
  shape.text.style = {
    typeface: FONT,
    fontSize: options.size ?? 20,
    color: options.color ?? C.white,
    bold: options.bold ?? false,
    autoFit: "shrinkText",
    ...(options.italic ? { italic: true } : {}),
    ...(options.align ? { align: options.align } : {}),
  };
  return shape;
}

function rect(slide, position, fill, options = {}) {
  return slide.shapes.add({
    geometry: options.geometry ?? "rect",
    position,
    fill,
    line: options.line ?? { style: "solid", fill: "none", width: 0 },
    ...(options.borderRadius ? { borderRadius: options.borderRadius } : {}),
  });
}

function image(slide, name, position, options = {}) {
  return slide.images.add({
    blob: assets[name],
    contentType: "image/jpeg",
    alt: options.alt ?? name,
    fit: options.fit ?? "cover",
    position,
    ...(options.geometry ? { geometry: options.geometry } : {}),
    ...(options.borderRadius ? { borderRadius: options.borderRadius } : {}),
    ...(options.crop ? { crop: options.crop } : {}),
  });
}

function base(slide, number, section = "태양계 물리") {
  slide.background.fill = C.bg;
  rect(slide, { left: 56, top: 42, width: 32, height: 3 }, C.aqua);
  text(slide, section, { left: 100, top: 25, width: 420, height: 26 }, { size: 13, color: C.soft, bold: true });
  text(slide, String(number).padStart(2, "0"), { left: 1160, top: 28, width: 64, height: 24 }, { size: 13, color: C.muted, bold: true, align: "right" });
}

function title(slide, value, subtitle = "") {
  text(slide, value, { left: 56, top: 78, width: 1120, height: 58 }, { size: 34, bold: true, color: C.white });
  if (subtitle) {
    text(slide, subtitle, { left: 58, top: 143, width: 1030, height: 35 }, { size: 17, color: C.soft });
  }
}

function note(slide, lines) {
  slide.speakerNotes.textFrame.setText(lines.join("\n"));
  slide.speakerNotes.setVisible(true);
}

function rule(slide, x, y, width, color = C.line, height = 1) {
  rect(slide, { left: x, top: y, width, height }, color);
}

function point(slide, x, y, r, fill, label = "", labelOffset = { x: 0, y: 0 }, labelOptions = {}) {
  rect(slide, { left: x - r, top: y - r, width: r * 2, height: r * 2 }, fill, { geometry: "ellipse" });
  if (label) {
    text(slide, label, { left: x + labelOffset.x, top: y + labelOffset.y, width: labelOptions.width ?? 130, height: 26 }, { size: labelOptions.size ?? 14, color: labelOptions.color ?? C.soft, bold: labelOptions.bold ?? false, align: labelOptions.align });
  }
}

// 01 Cover
{
  const s = presentation.slides.add();
  s.background.fill = C.bg;
  image(s, "solar-system-montage.jpg", { left: 0, top: 0, width: W, height: H }, { alt: "NASA artist concept of the Solar System", fit: "cover" });
  rect(s, { left: 0, top: 0, width: 530, height: H }, "#050811");
  rect(s, { left: 58, top: 174, width: 62, height: 4 }, C.aqua);
  text(s, "태양계", { left: 56, top: 205, width: 420, height: 72 }, { size: 52, bold: true });
  text(s, "원시 원반에서\n동역학적 구조까지", { left: 58, top: 298, width: 420, height: 126 }, { size: 30, color: C.ice, bold: true });
  text(s, "대학원 강의용\n행성 형성 · 궤도 동역학 · 탐사 증거", { left: 60, top: 480, width: 380, height: 82 }, { size: 18, color: C.soft });
  text(s, "2026", { left: 60, top: 645, width: 100, height: 25 }, { size: 14, color: C.muted });
  note(s, [
    "시각 자료: NASA/JPL-Caltech, Solar System Montage with Eight Planets Artist Concept (PIA10969).",
    "https://images.nasa.gov/details/PIA10969",
    "본 이미지는 행성의 상대 크기나 거리를 축척대로 표현하지 않은 개념도다.",
  ]);
}

// 02 System overview
{
  const s = presentation.slides.add();
  base(s, 2, "시스템 개관");
  title(s, "태양계는 46억 년 동안 재배열된 중력계", "행성 목록보다 질량 분포, 조성 구배, 공명 구조를 함께 읽어야 한다");
  image(s, "sun-nustar.jpg", { left: 744, top: 200, width: 468, height: 430 }, { alt: "Composite image of the Sun from NuSTAR, Hinode, and SDO", fit: "cover" });
  rect(s, { left: 744, top: 592, width: 468, height: 38 }, "#08111F");
  text(s, "태양이 질량 중심과 에너지원을 동시에 제공한다", { left: 770, top: 601, width: 410, height: 20 }, { size: 14, color: C.ice, bold: true });
  const facts = [
    ["8", "행성", "내행성의 암석권과 외행성의 휘발성 성분은 원반의 온도 구배를 기록한다"],
    ["5", "공식 명명 왜행성", "왜행성과 소천체는 행성 형성 뒤 남은 질량과 궤도 이력을 보존한다"],
    ["99.8%", "태양의 질량 비중", "태양의 중력이 장기 안정성의 기준점을 만든다"],
  ];
  facts.forEach((f, i) => {
    const y = 232 + i * 122;
    text(s, f[0], { left: 70, top: y, width: 138, height: 58 }, { size: 33, bold: true, color: i === 2 ? C.gold : C.aqua });
    text(s, f[1], { left: 214, top: y + 9, width: 220, height: 31 }, { size: 19, bold: true });
    text(s, f[2], { left: 214, top: y + 44, width: 450, height: 54 }, { size: 16, color: C.soft });
    if (i < facts.length - 1) rule(s, 70, y + 111, 574);
  });
  note(s, [
    "핵심 근거: NASA Solar System Exploration, Solar System Facts.",
    "https://science.nasa.gov/solar-system/",
    "NASA는 태양계를 태양, 8개 행성, 5개 공식 명명 왜행성, 다수의 위성·소천체로 설명한다.",
    "시각 자료: NASA/JPL-Caltech/GSFC, NuSTAR Stares at the Sun (PIA19821). https://images.nasa.gov/details/PIA19821",
  ]);
}

// 03 Scale
{
  const s = presentation.slides.add();
  base(s, 3, "스케일");
  title(s, "거리 스케일이 직관을 먼저 무너뜨린다", "아래 도식은 대수 축이다. 행성의 크기와 거리 모두 실제 비율이 아니다");
  text(s, "1 AU", { left: 62, top: 232, width: 140, height: 50 }, { size: 32, color: C.gold, bold: true });
  text(s, "태양–지구 평균 거리\n약 1억 5천만 km", { left: 62, top: 290, width: 190, height: 62 }, { size: 16, color: C.soft });
  const left = 310;
  const scaleW = 820;
  const max = Math.log10(31);
  const objects = [
    ["수성", 0.39, C.muted], ["금성", 0.72, C.gold], ["지구", 1, C.aqua], ["화성", 1.52, C.coral],
    ["목성", 5.2, "#E9B885"], ["토성", 9.58, "#E9D88A"], ["천왕성", 19.2, "#8AD4E9"], ["해왕성", 30.1, C.blue],
  ];
  rule(s, left, 394, scaleW, C.soft, 2);
  for (const [name, au, color] of objects) {
    const x = left + (Math.log10(au + 1) / max) * scaleW;
    rule(s, x, 379, 1, color, 30);
    point(s, x, 394, name === "목성" ? 10 : 7, color);
    text(s, name, { left: x - 42, top: 422, width: 84, height: 28 }, { size: 13, color: C.soft, align: "center" });
    text(s, `${au} AU`, { left: x - 42, top: 452, width: 84, height: 25 }, { size: 12, color: C.muted, align: "center" });
  }
  text(s, "내행성 영역", { left: 310, top: 522, width: 240, height: 32 }, { size: 17, bold: true, color: C.ice });
  text(s, "상대적으로 고온이며, 암석과 금속이 응축한 영역", { left: 310, top: 554, width: 280, height: 50 }, { size: 15, color: C.soft });
  text(s, "거대행성 영역", { left: 737, top: 522, width: 260, height: 32 }, { size: 17, bold: true, color: C.ice });
  text(s, "가스와 얼음이 더해져 큰 핵과 두꺼운 외피가 성장한 영역", { left: 737, top: 554, width: 345, height: 50 }, { size: 15, color: C.soft });
  note(s, [
    "근거: NASA Sun Facts. 1 AU는 태양과 지구의 평균 거리이며 약 1억 5천만 km다.",
    "https://science.nasa.gov/sun/facts/",
    "도식은 강의용 대수 축이다. 실제 행성 반지름과 간격은 표현하지 않는다.",
  ]);
}

// 04 Formation
{
  const s = presentation.slides.add();
  base(s, 4, "형성");
  title(s, "붕괴하는 분자운이 원반과 중심별을 만든다", "각운동량 보존은 납작한 원반을 만들고, 중력과 충돌은 미세입자를 행성 재료로 바꾼다");
  image(s, "protoplanetary-disk.jpg", { left: 56, top: 208, width: 706, height: 424 }, { alt: "Artist concept of a protoplanetary disk", fit: "cover" });
  rect(s, { left: 706, top: 208, width: 56, height: 424 }, "#050811");
  const stages = [
    ["01", "구름 붕괴", "자기중력으로 수축한 가스·먼지가 회전 속도를 높인다"],
    ["02", "원시 원반", "중심에는 원시태양, 주변에는 온도와 조성이 다른 원반이 남는다"],
    ["03", "미행성", "충돌·응집을 반복한 고체 응집체가 중력 성장의 씨앗이 된다"],
  ];
  stages.forEach((item, i) => {
    const y = 229 + i * 122;
    text(s, item[0], { left: 828, top: y, width: 64, height: 35 }, { size: 16, color: C.aqua, bold: true });
    text(s, item[1], { left: 900, top: y - 2, width: 255, height: 34 }, { size: 21, bold: true });
    text(s, item[2], { left: 900, top: y + 39, width: 286, height: 54 }, { size: 16, color: C.soft });
    if (i < 2) rule(s, 828, y + 108, 326);
  });
  note(s, [
    "근거: NASA, How Do Planets Form?",
    "https://science.nasa.gov/exoplanets/how-do-planets-form/",
    "먼지 입자는 충돌·응집으로 자갈과 미행성으로 성장한다. 가스는 고체 입자의 부착을 돕는다.",
    "시각 자료: NASA/JPL-Caltech, Protoplanetary Disk Artist Concept (PIA20645). https://images.nasa.gov/details/PIA20645",
  ]);
}

// 05 Snow line
{
  const s = presentation.slides.add();
  base(s, 5, "조성 구배");
  title(s, "얼음선은 행성의 조성과 성장 속도를 가른다", "원반의 온도 구배가 암석 행성과 거대행성 핵의 출발 조건을 다르게 만든다");
  rect(s, { left: 60, top: 224, width: 1120, height: 286 }, "#08111F");
  rect(s, { left: 60, top: 224, width: 490, height: 286 }, "#1D1722");
  rect(s, { left: 550, top: 224, width: 630, height: 286 }, "#0B1C2C");
  rect(s, { left: 546, top: 224, width: 8, height: 286 }, C.aqua);
  point(s, 165, 367, 48, "#FFB04E");
  text(s, "원시태양", { left: 106, top: 432, width: 120, height: 28 }, { size: 16, bold: true, color: C.gold, align: "center" });
  text(s, "고온 영역", { left: 292, top: 258, width: 160, height: 36 }, { size: 22, color: C.gold, bold: true, align: "center" });
  text(s, "암석 · 금속 응축\n휘발성 성분은 기체 상태", { left: 264, top: 320, width: 220, height: 62 }, { size: 17, color: C.soft, align: "center" });
  text(s, "수성 · 금성 · 지구 · 화성", { left: 238, top: 413, width: 280, height: 28 }, { size: 16, color: C.ice, bold: true, align: "center" });
  text(s, "얼음선", { left: 508, top: 530, width: 84, height: 27 }, { size: 15, color: C.aqua, bold: true, align: "center" });
  text(s, "저온 영역", { left: 767, top: 258, width: 180, height: 36 }, { size: 22, color: C.aqua, bold: true, align: "center" });
  text(s, "물·암모니아·메탄 등\n응축 가능한 얼음이 고체 질량을 더한다", { left: 710, top: 320, width: 330, height: 62 }, { size: 17, color: C.soft, align: "center" });
  text(s, "목성 · 토성 · 천왕성 · 해왕성", { left: 692, top: 413, width: 380, height: 28 }, { size: 16, color: C.ice, bold: true, align: "center" });
  text(s, "수업 질문", { left: 60, top: 565, width: 100, height: 26 }, { size: 15, color: C.aqua, bold: true });
  text(s, "같은 원반에서 왜 지구형 행성과 거대행성은 서로 다른 질량·조성의 경로를 택했는가", { left: 164, top: 563, width: 960, height: 34 }, { size: 18, color: C.white });
  note(s, [
    "근거: NASA, How Do Planets Form?",
    "https://science.nasa.gov/exoplanets/how-do-planets-form/",
    "NASA는 물이 얼 수 있을 만큼 차가운 원반의 바깥 영역에서 얼음과 먼지가 거대행성 핵을 더 빨리 성장시킬 수 있다고 설명한다.",
    "도식은 강의 설명용 개념도이며 거리 축척을 나타내지 않는다.",
  ]);
}

// 06 Assembly and instability
{
  const s = presentation.slides.add();
  base(s, 6, "조립과 재배열");
  title(s, "원반이 사라진 뒤에도 중력은 구조를 계속 바꾼다", "가스의 소멸, 거대 충돌, 행성 산란과 공명이 오늘의 궤도 배열을 만든다");
  rule(s, 92, 385, 1080, C.soft, 2);
  const marks = [
    [130, "원반", "가스·먼지"], [330, "핵 성장", "미행성 병합"], [550, "거대행성", "빠른 가스 획득"], [790, "거대 충돌", "지구형 행성 조립"], [1030, "장기 진화", "공명·산란·충돌"],
  ];
  marks.forEach((m, i) => {
    const c = i === 2 ? C.gold : i === 3 ? C.coral : C.aqua;
    point(s, m[0], 385, 12, c);
    text(s, m[1], { left: m[0] - 90, top: 273, width: 180, height: 34 }, { size: 19, color: C.white, bold: true, align: "center" });
    text(s, m[2], { left: m[0] - 96, top: 315, width: 192, height: 44 }, { size: 15, color: C.soft, align: "center" });
  });
  text(s, "약 0", { left: 91, top: 416, width: 100, height: 30 }, { size: 14, color: C.muted });
  text(s, "수백만 년", { left: 425, top: 416, width: 150, height: 30 }, { size: 14, color: C.muted, align: "center" });
  text(s, "수천만 년", { left: 706, top: 416, width: 150, height: 30 }, { size: 14, color: C.muted, align: "center" });
  text(s, "46억 년", { left: 1050, top: 416, width: 120, height: 30 }, { size: 14, color: C.muted, align: "right" });
  rect(s, { left: 92, top: 510, width: 1080, height: 83 }, "#0B1422");
  text(s, "핵심 관점", { left: 122, top: 532, width: 132, height: 28 }, { size: 17, color: C.gold, bold: true });
  text(s, "태양계의 현재 모습은 ‘형성 종료’가 아니라, 초기 조건과 이후 동역학이 겹쳐 남긴 결과다", { left: 278, top: 528, width: 840, height: 40 }, { size: 21, color: C.white, bold: true });
  note(s, [
    "근거: NASA, How Do Planets Form? 및 Solar System: Facts.",
    "https://science.nasa.gov/exoplanets/how-do-planets-form/",
    "https://science.nasa.gov/solar-system/solar-system-facts/",
    "NASA는 목성·토성이 태양계 첫 1천만 년 안에 빠르게 형성되었고, 암석 행성은 수천만 년에 걸쳐 형성될 수 있다고 설명한다.",
    "도식은 시간 규모의 상대적 설명이며 정밀 연대 모델을 대체하지 않는다.",
  ]);
}

// 07 Terrestrial worlds
{
  const s = presentation.slides.add();
  base(s, 7, "내행성");
  title(s, "암석 행성은 같은 재료에서 서로 다른 표면을 만든다", "질량, 내부 열, 대기 손실, 물의 존재가 수성·금성·지구·화성의 경로를 갈라 놓았다");
  image(s, "earth-blue-marble.jpg", { left: 746, top: 204, width: 460, height: 438 }, { alt: "Blue Marble view of Earth", fit: "cover" });
  text(s, "지구", { left: 774, top: 222, width: 140, height: 36 }, { size: 24, color: C.white, bold: true });
  text(s, "대기와 액체 물, 판구조 운동이\n장기 기후와 표면 환경을 연결한다", { left: 774, top: 267, width: 350, height: 60 }, { size: 17, color: C.ice });
  const rows = [
    ["수성", "작은 반지름과 태양 근접성", C.muted],
    ["금성", "두꺼운 CO₂ 대기와 강한 온실 효과", C.gold],
    ["지구", "물·대기·지질 순환의 결합", C.aqua],
    ["화성", "얇아진 대기와 과거 수성 환경의 흔적", C.coral],
  ];
  rows.forEach((r, i) => {
    const y = 239 + i * 84;
    point(s, 91, y + 14, 8, r[2]);
    text(s, r[0], { left: 114, top: y - 2, width: 100, height: 30 }, { size: 20, bold: true });
    text(s, r[1], { left: 218, top: y, width: 420, height: 47 }, { size: 17, color: C.soft });
    if (i < rows.length - 1) rule(s, 80, y + 57, 560);
  });
  text(s, "비교의 단위는 ‘지구와 닮았는가’가 아니라, 각 행성이 열과 휘발성 성분을 어떻게 잃고 보존했는가다", { left: 80, top: 605, width: 1040, height: 30 }, { size: 18, color: C.ice, italic: true });
  note(s, [
    "근거: NASA Earth Facts.",
    "https://science.nasa.gov/earth/facts/",
    "NASA는 지구가 약 45억 년 전 태양계 물질의 중력적 응집으로 형성되었으며 핵·맨틀·지각을 가진 암석 행성이라고 설명한다.",
    "시각 자료: NASA/NOAA/GSFC/Suomi NPP/VIIRS, Blue Marble 2012. https://images.nasa.gov/details/GSFC_20171208_Archive_e001386",
  ]);
}

// 08 Jupiter
{
  const s = presentation.slides.add();
  base(s, 8, "거대행성");
  title(s, "목성은 행성계의 속도 분포와 경계를 바꾼다", "가장 큰 행성의 중력은 소천체의 공명, 산란, 충돌률에 지속적으로 작용한다");
  image(s, "jupiter-juno.jpg", { left: 56, top: 202, width: 520, height: 442 }, { alt: "Crescent Jupiter with Great Red Spot from Juno", fit: "contain" });
  rule(s, 640, 232, 2, 352, C.gold, 2);
  const reasons = [
    ["질량", "목성은 원반에서 일찍 성장한 큰 중력 섭동원이다"],
    ["공명", "소행성대의 빈틈과 밀집 구조는 주기비가 만드는 장기 패턴을 보여 준다"],
    ["산란", "소천체의 궤도 에너지와 기울기를 바꾸며 외부 저장고와 내부 태양계를 연결한다"],
  ];
  reasons.forEach((r, i) => {
    const y = 243 + i * 112;
    text(s, r[0], { left: 686, top: y, width: 120, height: 33 }, { size: 21, color: C.gold, bold: true });
    text(s, r[1], { left: 826, top: y - 1, width: 342, height: 58 }, { size: 17, color: C.soft });
  });
  text(s, "Juno의 근접 관측은 거대행성을 단순한 ‘가스 공’이 아니라\n대기 흐름·자기장·위성계를 가진 복합 동역학계로 읽게 한다", { left: 660, top: 566, width: 500, height: 54 }, { size: 18, color: C.ice, bold: true });
  note(s, [
    "근거: NASA Solar System Exploration 및 Jupiter resources.",
    "https://science.nasa.gov/solar-system/",
    "시각 자료: NASA/JPL-Caltech/SwRI/MSSS; Roman Tkachenko, Crescent Jupiter with the Great Red Spot (PIA21376). https://images.nasa.gov/details/PIA21376",
    "이미지는 JunoCam 데이터 기반 시민과학 처리 결과이며 원본 저작권 표기를 따른다.",
  ]);
}

// 09 Saturn rings
{
  const s = presentation.slides.add();
  base(s, 9, "원반 물리");
  title(s, "토성의 고리는 축소된 원반 물리 실험실", "수많은 얼음 입자의 충돌, 중력, 파동이 행성 고리의 경계와 무늬를 만든다");
  image(s, "saturn-cassini.jpg", { left: 555, top: 200, width: 657, height: 444 }, { alt: "Saturn's rings and shadow from Cassini", fit: "cover" });
  rect(s, { left: 555, top: 590, width: 657, height: 54 }, "#060A12");
  text(s, "Cassini가 본 고리는 밝은 장식이 아니라, 미세입자의 집단 운동이 드러난 구조다", { left: 588, top: 606, width: 584, height: 22 }, { size: 14, color: C.ice });
  text(s, "입자 원반", { left: 66, top: 248, width: 230, height: 36 }, { size: 24, color: C.gold, bold: true });
  text(s, "고리는 얇지만 수많은 입자가 서로 충돌하는 집단계다. 개별 입자의 궤도 변화가 거시적 띠와 파동으로 나타난다.", { left: 66, top: 302, width: 405, height: 92 }, { size: 18, color: C.soft });
  rule(s, 66, 430, 410, C.line, 2);
  text(s, "공명과 경계", { left: 66, top: 457, width: 260, height: 36 }, { size: 24, color: C.aqua, bold: true });
  text(s, "위성의 반복 중력 섭동은 특정 반지름에 구조를 남긴다. 원시 행성 원반에서도 같은 질문이 더 큰 스케일로 등장한다.", { left: 66, top: 511, width: 405, height: 92 }, { size: 18, color: C.soft });
  note(s, [
    "시각 자료: NASA/JPL-Caltech/Space Science Institute, The Edge of the Night (PIA17199). https://images.nasa.gov/details/PIA17199",
    "Cassini는 2006년 11월 촬영한 모자이크에서 토성의 그림자와 고리 입자의 조명 차이를 기록했다.",
    "강의 연결: 충돌 원반과 공명 구조는 원시 행성 원반의 집단 동역학을 설명하는 비교 사례다.",
  ]);
}

// 10 Ocean worlds
{
  const s = presentation.slides.add();
  base(s, 10, "위성계");
  title(s, "생명가능성의 조건은 ‘별에서의 거리’만으로 정해지지 않는다", "얼음 위성에서는 조석 가열과 내부 화학이 액체 물의 가능성을 넓힌다");
  image(s, "jovian-family.jpg", { left: 56, top: 212, width: 524, height: 406 }, { alt: "Jovian family portrait from Juno", fit: "cover" });
  rect(s, { left: 622, top: 227, width: 22, height: 22 }, C.gold, { geometry: "ellipse" });
  rule(s, 655, 238, 96, C.gold, 2);
  text(s, "중력 변화", { left: 764, top: 220, width: 214, height: 34 }, { size: 22, color: C.gold, bold: true });
  text(s, "타원 궤도와 공명은 위성 내부에 반복 변형을 준다", { left: 764, top: 262, width: 380, height: 52 }, { size: 17, color: C.soft });
  rect(s, { left: 622, top: 361, width: 22, height: 22 }, C.aqua, { geometry: "ellipse" });
  rule(s, 655, 372, 96, C.aqua, 2);
  text(s, "조석 가열", { left: 764, top: 354, width: 214, height: 34 }, { size: 22, color: C.aqua, bold: true });
  text(s, "마찰 열은 얼음 껍질 아래 액체층을 유지할 에너지원을 제공할 수 있다", { left: 764, top: 396, width: 380, height: 52 }, { size: 17, color: C.soft });
  rect(s, { left: 622, top: 495, width: 22, height: 22 }, C.coral, { geometry: "ellipse" });
  rule(s, 655, 506, 96, C.coral, 2);
  text(s, "화학적 구배", { left: 764, top: 488, width: 260, height: 34 }, { size: 22, color: C.coral, bold: true });
  text(s, "물·암석 상호작용과 산화환원 반응은 탐사 우선순위를 만든다", { left: 764, top: 530, width: 380, height: 52 }, { size: 17, color: C.soft });
  note(s, [
    "근거: NASA Solar System Exploration, Ocean Worlds resources.",
    "https://science.nasa.gov/solar-system/",
    "강의 도식은 조석 가열의 개념 경로를 나타낸다. 특정 위성의 해양 존재를 이 슬라이드만으로 단정하지 않는다.",
    "시각 자료: NASA/JPL-Caltech/SwRI/MSSS, Jovian Family Portrait (PIA25966). https://images.nasa.gov/details/PIA25966",
  ]);
}

// 11 Small bodies
{
  const s = presentation.slides.add();
  base(s, 11, "소천체");
  title(s, "소행성·혜성은 형성 당시의 재료와 동역학을 보존한다", "행성이 되지 못한 물질은 오히려 태양계 초기 조건을 읽는 기록 보관소가 된다");
  image(s, "asteroid-belt.jpg", { left: 686, top: 204, width: 520, height: 426 }, { alt: "Illustration of asteroid belt evolution scenarios", fit: "cover" });
  text(s, "암석성 잔존물", { left: 68, top: 239, width: 260, height: 35 }, { size: 24, color: C.gold, bold: true });
  text(s, "소행성대는 행성 형성이 완결되지 않았던 영역의 질량과 충돌 이력을 품고 있다.", { left: 68, top: 288, width: 490, height: 58 }, { size: 18, color: C.soft });
  rule(s, 68, 382, 520, C.line, 2);
  text(s, "휘발성 잔존물", { left: 68, top: 411, width: 260, height: 35 }, { size: 24, color: C.aqua, bold: true });
  text(s, "혜성과 외부 태양계 소천체는 차가운 원반 영역의 얼음, 유기물, 궤도 교란 기록을 운반한다.", { left: 68, top: 460, width: 490, height: 58 }, { size: 18, color: C.soft });
  text(s, "왜 지금 소천체를 탐사하는가", { left: 68, top: 552, width: 330, height: 30 }, { size: 17, color: C.white, bold: true });
  text(s, "원시 물질을 직접 분석하면 원반 모델과 행성 이동 가설을 검증할 수 있다", { left: 68, top: 586, width: 540, height: 40 }, { size: 17, color: C.ice });
  note(s, [
    "근거: NASA, Asteroids, Comets & Meteors.",
    "https://science.nasa.gov/asteroids-comets-meteors/",
    "NASA는 소행성·혜성·유성체를 약 46억 년 전 태양계 형성에서 남은 암석·얼음·금속 조각으로 설명한다.",
    "시각 자료: NASA/JPL-Caltech, Scenarios for the Evolution of Asteroid Belts (PIA16212). https://images.nasa.gov/details/PIA16212",
  ]);
}

// 12 Kuiper Belt
{
  const s = presentation.slides.add();
  base(s, 12, "외부 태양계");
  title(s, "카이퍼 벨트는 차가운 원반의 화석 저장고", "해왕성 바깥의 얼음 천체는 외부 태양계 형성과 행성 이동 가설을 시험할 표본을 제공한다");
  image(s, "pluto-heart.jpg", { left: 56, top: 209, width: 520, height: 423 }, { alt: "Pluto surface seen by New Horizons", fit: "cover" });
  text(s, "Pluto와 Arrokoth", { left: 640, top: 234, width: 400, height: 38 }, { size: 27, color: C.ice, bold: true });
  text(s, "New Horizons의 근접 비행은 멀리 있는 작은 천체가 지질적으로도, 조성적으로도 얼마나 다양할 수 있는지 보여 주었다.", { left: 640, top: 290, width: 485, height: 77 }, { size: 19, color: C.soft });
  rule(s, 640, 401, 476, C.line, 2);
  text(s, "동역학적 분류", { left: 640, top: 432, width: 300, height: 35 }, { size: 23, color: C.aqua, bold: true });
  text(s, "공명 천체, 산란 원반, 고전적 카이퍼 벨트의 궤도 분포는 해왕성의 초기 진화를 역으로 제한한다.", { left: 640, top: 481, width: 484, height: 77 }, { size: 19, color: C.soft });
  text(s, "한 장의 명제", { left: 640, top: 590, width: 130, height: 27 }, { size: 16, color: C.gold, bold: true });
  text(s, "가장 멀리 있는 작은 천체가 태양계 역사에서 가장 오래된 문장을 남긴다", { left: 788, top: 587, width: 370, height: 32 }, { size: 17, color: C.white, bold: true });
  note(s, [
    "근거: NASA, Kuiper Belt.",
    "https://science.nasa.gov/solar-system/kuiper-belt/",
    "NASA는 카이퍼 벨트를 해왕성 궤도 너머로 펼쳐진 도넛 모양의 얼음 천체 영역으로 설명하며, Pluto와 Arrokoth를 포함한다.",
    "시각 자료: NASA/JHUAPL/SwRI, A Heart on Pluto (PIA19702). https://images.nasa.gov/details/PIA19702",
  ]);
}

// 13 Heliosphere
{
  const s = presentation.slides.add();
  base(s, 13, "태양권");
  title(s, "태양계의 물리적 경계는 행성 궤도보다 더 멀리 있다", "태양풍이 만드는 태양권은 성간매질과 맞닿으며, Voyager가 그 경계를 직접 측정했다");
  rect(s, { left: 64, top: 218, width: 670, height: 400 }, "#08111F");
  rect(s, { left: 132, top: 276, width: 440, height: 250 }, "none", { geometry: "ellipse", line: { style: "solid", fill: C.blue, width: 2 } });
  rect(s, { left: 180, top: 305, width: 338, height: 192 }, "none", { geometry: "ellipse", line: { style: "solid", fill: C.aqua, width: 2 } });
  point(s, 344, 402, 22, C.gold, "태양", { x: -23, y: 34 }, { width: 55, size: 14, color: C.gold, align: "center", bold: true });
  text(s, "태양풍 지배 영역", { left: 286, top: 274, width: 210, height: 28 }, { size: 15, color: C.aqua, bold: true, align: "center" });
  text(s, "종단 충격파", { left: 94, top: 476, width: 120, height: 28 }, { size: 14, color: C.soft });
  text(s, "태양권계면", { left: 516, top: 522, width: 135, height: 28 }, { size: 14, color: C.blue });
  text(s, "성간 공간", { left: 85, top: 246, width: 120, height: 28 }, { size: 14, color: C.muted });
  image(s, "pale-blue-dot.jpg", { left: 808, top: 235, width: 358, height: 290 }, { alt: "Voyager 1 Pale Blue Dot image of Earth", fit: "cover" });
  text(s, "Voyager 1: 2012\nVoyager 2: 2018", { left: 808, top: 552, width: 310, height: 58 }, { size: 20, color: C.ice, bold: true });
  text(s, "두 탐사선은 태양권 바깥에서 성간 플라스마와 자기장을 측정하는 유일한 인공물이다", { left: 808, top: 620, width: 360, height: 42 }, { size: 15, color: C.soft });
  note(s, [
    "근거: NASA, Voyager Interstellar Mission.",
    "https://science.nasa.gov/mission/voyager/interstellar-mission/",
    "Voyager 1은 2012년, Voyager 2는 2018년 태양권계면을 통과했다. 두 탐사선은 태양권 밖에서 운용된 유일한 우주선이다.",
    "시각 자료: NASA/JPL, Solar System Portrait - Earth as Pale Blue Dot (PIA00452). https://images.nasa.gov/details/PIA00452",
    "도식은 태양권 경계의 개념적 구조이며 거리 축척을 나타내지 않는다.",
  ]);
}

// 14 Evidence
{
  const s = presentation.slides.add();
  base(s, 14, "증거와 탐사");
  title(s, "탐사는 사진을 넘어서 궤도·조성·장(場)을 측정한다", "한 번의 이미지보다, 시간에 걸친 궤적과 다중 기기의 데이터가 모델을 바꾼다");
  image(s, "earth-saturn-rings.jpg", { left: 732, top: 201, width: 474, height: 432 }, { alt: "Earth between Saturn's rings viewed by Cassini", fit: "cover" });
  const methods = [
    ["원격 관측", "분광, 광도곡선, 열복사로 대기·표면·궤도 정보를 얻는다"],
    ["근접 비행", "중력장·자기장·입자 계측이 세계의 내부와 환경을 드러낸다"],
    ["시료 분석", "동위원소와 광물 조성은 형성 시점과 물질 기원을 제한한다"],
  ];
  methods.forEach((m, i) => {
    const y = 235 + i * 120;
    text(s, String(i + 1).padStart(2, "0"), { left: 65, top: y, width: 46, height: 30 }, { size: 16, color: C.aqua, bold: true });
    text(s, m[0], { left: 125, top: y - 3, width: 250, height: 34 }, { size: 22, color: C.white, bold: true });
    text(s, m[1], { left: 125, top: y + 41, width: 500, height: 50 }, { size: 17, color: C.soft });
    if (i < 2) rule(s, 65, y + 107, 560);
  });
  text(s, "강의 운영 팁", { left: 66, top: 598, width: 125, height: 28 }, { size: 16, color: C.gold, bold: true });
  text(s, "각 슬라이드의 예쁜 이미지 뒤에 어떤 측정량이 숨어 있는지 학생에게 되묻는다", { left: 204, top: 596, width: 470, height: 34 }, { size: 17, color: C.ice });
  note(s, [
    "근거: NASA Solar System Exploration. https://science.nasa.gov/solar-system/",
    "NASA의 Eyes on the Solar System은 탐사 데이터와 이미지를 사용해 태양계의 시뮬레이션 뷰를 제공한다.",
    "시각 자료: NASA/JPL-Caltech/Space Science Institute, Earth Between the Rings of Saturn (PIA21445). https://images.nasa.gov/details/PIA21445",
  ]);
}

// 15 Exoplanet comparison
{
  const s = presentation.slides.add();
  base(s, 15, "외계행성 비교");
  title(s, "태양계는 행성계 이론을 검증하는 하나의 표본이다", "외계행성의 다양한 궤도 구조는 우리 태양계를 일반적 결과가 아니라 비교 기준으로 보게 한다");
  image(s, "k2-138-system.jpg", { left: 690, top: 220, width: 510, height: 390 }, { alt: "Artist illustration of the K2-138 planetary system", fit: "cover" });
  text(s, "태양계에서 묻는 질문", { left: 66, top: 233, width: 400, height: 36 }, { size: 24, color: C.gold, bold: true });
  text(s, "왜 거대행성은 멀리 있고, 왜 내행성은 비교적 넓게 떨어져 있으며, 왜 지구형 행성은 소수인가", { left: 66, top: 285, width: 508, height: 78 }, { size: 19, color: C.soft });
  rule(s, 66, 403, 540, C.line, 2);
  text(s, "외계행성이 주는 비교", { left: 66, top: 437, width: 400, height: 36 }, { size: 24, color: C.aqua, bold: true });
  text(s, "공명 사슬, 가까운 궤도의 행성, 다른 질량 분포는 초기 원반과 이동 과정의 가능한 경로를 확장한다", { left: 66, top: 489, width: 508, height: 78 }, { size: 19, color: C.soft });
  text(s, "결론", { left: 66, top: 608, width: 72, height: 28 }, { size: 17, color: C.white, bold: true });
  text(s, "태양계는 유일한 정답이 아니라, 세밀하게 측정할 수 있는 기준 실험이다", { left: 153, top: 605, width: 470, height: 32 }, { size: 18, color: C.ice, bold: true });
  note(s, [
    "근거: NASA, How Do Planets Form? https://science.nasa.gov/exoplanets/how-do-planets-form/",
    "NASA는 행성계를 하나 이상의 행성뿐 아니라 왜행성, 소행성, 자연위성, 유성체, 혜성을 포함할 수 있는 중력 결합된 천체 집합으로 정의한다.",
    "시각 자료: NASA/JPL-Caltech, K2-138 6 Planets Artwork (PIA23002). https://images.nasa.gov/details/PIA23002",
  ]);
}

// 16 Close
{
  const s = presentation.slides.add();
  s.background.fill = C.bg;
  rect(s, { left: 58, top: 112, width: 72, height: 4 }, C.aqua);
  text(s, "세 가지 세미나 질문", { left: 58, top: 150, width: 700, height: 60 }, { size: 42, color: C.white, bold: true });
  const questions = [
    ["01", "원시 원반의 조성 구배만으로 암석 행성과 거대행성의 차이를 충분히 설명할 수 있는가"],
    ["02", "행성 이동과 공명은 소행성대·카이퍼 벨트의 분포에 어떤 관측 가능한 흔적을 남겼는가"],
    ["03", "태양계의 특이성은 어디까지이며, 외계행성 표본이 이 결론을 어떻게 바꿀 수 있는가"],
  ];
  questions.forEach((q, i) => {
    const y = 273 + i * 110;
    text(s, q[0], { left: 62, top: y, width: 58, height: 32 }, { size: 17, color: C.gold, bold: true });
    text(s, q[1], { left: 156, top: y - 5, width: 880, height: 58 }, { size: 24, color: C.ice, bold: true });
    if (i < 2) rule(s, 62, y + 76, 1040, C.line, 2);
  });
  text(s, "참고 자료와 이미지 출처는 각 슬라이드의 발표자 노트에 수록", { left: 62, top: 646, width: 560, height: 28 }, { size: 15, color: C.muted });
  note(s, [
    "종합 참고: NASA Solar System Exploration, Solar System Facts, How Do Planets Form?, Kuiper Belt, Voyager Interstellar Mission.",
    "모든 슬라이드의 구체적 근거와 이미지 출처는 해당 슬라이드의 발표자 노트에 수록했다.",
  ]);
}

const requirements = {
  explicitTotalSlideCount: 16,
  requiredNativeTableOwnerSlides: [],
  requiredNativeChartOwnerSlides: [],
};
const fontPolicy = { basis: "design", families: [FONT] };
const candidatePath = path.join(STAGING_DIR, "solar-system-candidate.pptx");
await (await PresentationFile.exportPptx(presentation)).save(candidatePath);

const result = await finalizePresentation({
  ...requirements,
  workspaceDir,
  candidatePath,
  finalPath: FINAL_PPTX,
  pythonExecutable: RUNTIME_PYTHON,
  integrityValidatorPath: path.join(SKILL_DIR, "container_tools", "inspect_presentation_package_integrity.py"),
  layoutValidatorPath: path.join(SKILL_DIR, "container_tools", "inspect_presentation_layout_geometry.py"),
  layoutArgs: [
    "--expected-slide-size-emu", "12192000,6858000",
    "--validate-bullet-geometry",
    "--validate-heading-fit",
  ],
  fontPolicy,
  verifyArtifactToolImport: true,
  receiptPath: path.join(STAGING_DIR, "solar-system-validation-final.json"),
});

console.log(JSON.stringify({ finalPath: FINAL_PPTX, validation: result }, null, 2));
