import fs from "node:fs/promises";
import path from "node:path";
import { FileBlob, PresentationFile } from "@oai/artifact-tool";

const deck = "C:/ai/projects/magnifier/output/태양계_대학원_강의_애니메이션_최종.pptx";
const output = "C:/ai/projects/magnifier/.deck-build/rendered";
await fs.mkdir(output, { recursive: true });
const presentation = await PresentationFile.importPptx(await FileBlob.load(deck));
for (let index = 0; index < 16; index += 1) {
  const slide = presentation.slides.getItem(index);
  const png = await presentation.export({ slide, format: "png", scale: 1 });
  await fs.writeFile(path.join(output, `slide-${String(index + 1).padStart(2, "0")}.png`), new Uint8Array(await png.arrayBuffer()));
}
const montage = await presentation.export({
  format: "png",
  montage: { format: "png", width: 1600, columns: 4, padding: 18, gap: 18, background: "#10131A" },
  scale: 1,
});
await fs.writeFile(path.join(output, "montage.png"), new Uint8Array(await montage.arrayBuffer()));
console.log(output);
