#!/usr/bin/env node
import fs from "node:fs";
import path from "node:path";
import pixelmatch from "pixelmatch";
import { PNG } from "pngjs";

const SCREEN_ALIASES = {
  settlement: ["settlement", "battle_report", "battle-report"],
  mainmenu: ["mainmenu", "main_menu", "main-menu"],
  cards: ["cards", "formation", "deck"],
  explore: ["explore", "starmap", "star_map", "star-map"],
  missions: ["missions", "mission", "quest"],
  battle: ["battle"],
};

const SUPPORTED_SCREENS = ["battle", "cards", "explore", "missions", "mainmenu", "settlement"];

function printHelp() {
  console.log(`gf-visual-diff - Local visual regression tool for Galactic Frontier

Usage:
  node compare.mjs --current-dir <path> [options]

Pairing order:
  1. subject   baseline quest-<id>.png / battle-<encounter>.png  <->  current NN-quest-<id>.png / NN-battle-<encounter>.png
  2. exact     same filename
  3. screen    canonical baseline (<screen>.png) <-> best current shot for that screen
  Subject baselines are only used for their own quest/encounter, never as a generic fallback.

Options:
  --baseline-dir <path>      Directory containing baseline PNGs (default: Screenshots/baseline)
  --baseline-set <csv>       Optional sub-folder(s) of --baseline-dir (e.g. midgame) whose PNGs override
                             same-named root baselines for this run (context-specific screens)
  --current-dir <path>       Directory containing current run PNGs (required)
  --out-dir <path>           Output directory for diff PNGs and reports (default: Screenshots/diff/<label>)
  --threshold <number>       pixelmatch color threshold 0..1 (default: 0.1)
  --max-diff-percent <num>   Max allowed diff percentage before failing (default: 0.5)
  --masks-dir <path>         Directory containing <screen>.json masks (default: Tools/gf-visual-diff/masks)
  --run-label <label>        Run label recorded in reports (default: basename of --current-dir)
  --screens <csv>            Comma-separated screen filter (e.g. battle,cards,explore,missions,mainmenu,settlement)
  --fail-on-diff             Exit with code 1 if any screen fails or sizes mismatch
  -h, --help                 Show this help message
`);
}

function parseArgs(argv) {
  const opts = {
    baselineDir: "Screenshots/baseline",
    baselineSets: [],
    currentDir: "",
    outDir: "",
    threshold: 0.1,
    maxDiffPercent: 0.5,
    masksDir: "Tools/gf-visual-diff/masks",
    runLabel: "",
    screens: null,
    failOnDiff: false,
    help: false,
  };

  for (let i = 0; i < argv.length; i++) {
    const arg = argv[i];
    const next = () => {
      if (i + 1 >= argv.length) {
        throw new Error(`Missing value for ${arg}`);
      }
      return argv[++i];
    };

    switch (arg) {
      case "-h":
      case "--help":
        opts.help = true;
        break;
      case "--baseline-dir":
        opts.baselineDir = next();
        break;
      case "--baseline-set":
        opts.baselineSets.push(
          ...next()
            .split(",")
            .map((s) => s.trim())
            .filter(Boolean)
        );
        break;
      case "--current-dir":
        opts.currentDir = next();
        break;
      case "--out-dir":
        opts.outDir = next();
        break;
      case "--threshold":
        opts.threshold = Number(next());
        if (!Number.isFinite(opts.threshold) || opts.threshold < 0 || opts.threshold > 1) {
          throw new Error("--threshold must be a number between 0 and 1");
        }
        break;
      case "--max-diff-percent":
        opts.maxDiffPercent = Number(next());
        if (!Number.isFinite(opts.maxDiffPercent) || opts.maxDiffPercent < 0 || opts.maxDiffPercent > 100) {
          throw new Error("--max-diff-percent must be a number between 0 and 100");
        }
        break;
      case "--masks-dir":
        opts.masksDir = next();
        break;
      case "--run-label":
        opts.runLabel = next();
        break;
      case "--screens":
        opts.screens = new Set(
          next()
            .split(",")
            .map((s) => canonicalizeScreen(s.trim()) || s.trim().toLowerCase())
            .filter(Boolean)
        );
        break;
      case "--fail-on-diff":
        opts.failOnDiff = true;
        break;
      default:
        throw new Error(`Unknown argument: ${arg}`);
    }
  }
  return opts;
}

function canonicalizeScreen(token) {
  if (!token) return null;
  const lower = token.toLowerCase();
  for (const [canonical, aliases] of Object.entries(SCREEN_ALIASES)) {
    if (aliases.includes(lower)) return canonical;
  }
  return null;
}

/**
 * Classifies a screenshot filename into a canonical screen ID and priority rank.
 * Higher rank = stronger/more specific match when multiple current shots map to the same screen.
 */
/** Subject baseline stem: quest-<questId> or battle-<encounterId> (content-specific, opt-in by id). */
const SUBJECT_STEM = /^(quest|battle)-(.+)$/;

/** Current shot stem without the gf-verify "NN-" index prefix (e.g. 03-battle-enc_mid_static -> battle-enc_mid_static). */
function subjectKey(stem) {
  return stem.replace(/^\d+-/, "");
}

function classifyFilename(filename) {
  const stem = path.basename(filename, path.extname(filename)).toLowerCase();

  const subject = stem.match(SUBJECT_STEM);
  if (subject) {
    return { screen: subject[1] === "quest" ? "missions" : "battle", rank: 50, stem, subject: true };
  }

  // Exact canonical or alias filename (e.g., battle.png, battle_report.png, formation.png)
  const exact = canonicalizeScreen(stem);
  if (exact) {
    const isCanonical = stem === exact;
    return { screen: exact, rank: isCanonical ? 100 : 90, stem };
  }

  // gf-verify / gf-capture pattern: NN-screen-<id>
  const screenMatch = stem.match(/^\d+-screen-([a-z0-9_-]+)$/);
  if (screenMatch) {
    const sid = screenMatch[1];
    const canonical = canonicalizeScreen(sid);
    if (canonical) {
      return { screen: canonical, rank: sid === canonical ? 85 : 80, stem };
    }
    return { screen: sid, rank: 75, stem };
  }

  // gf-verify pattern: NN-quest-<id> or NN-battle-<encounter>
  const kindMatch = stem.match(/^\d+-(quest|battle)-.+$/);
  if (kindMatch) {
    const kind = kindMatch[1];
    return { screen: kind === "quest" ? "missions" : "battle", rank: 60, stem };
  }

  // Fuzzy token match in order of specificity (settlement/battle_report before battle)
  const ordered = ["settlement", "mainmenu", "cards", "explore", "missions", "battle"];
  for (const canonical of ordered) {
    for (const alias of SCREEN_ALIASES[canonical]) {
      if (stem.includes(alias)) {
        return { screen: canonical, rank: alias === canonical ? 40 : 30, stem };
      }
    }
  }

  return { screen: null, rank: 0, stem };
}

function listPngs(dirPath) {
  if (!fs.existsSync(dirPath)) return [];
  return fs
    .readdirSync(dirPath, { withFileTypes: true })
    .filter((entry) => entry.isFile() && entry.name.toLowerCase().endsWith(".png"))
    .map((entry) => entry.name)
    .sort((a, b) => a.localeCompare(b));
}

function loadJsonIfExists(filePath) {
  if (!fs.existsSync(filePath)) return null;
  const raw = fs.readFileSync(filePath, "utf8");
  return JSON.parse(raw);
}

function loadMaskForScreen(masksDir, screenKey, stem) {
  if (!masksDir || !fs.existsSync(masksDir)) return null;

  const defaultMask = loadJsonIfExists(path.join(masksDir, "_default.json"));
  const candidates = [];
  // Most specific first: a subject mask (e.g. battle-enc_mid_static.json) beats the screen mask.
  if (stem) candidates.push(stem);
  if (screenKey && !candidates.includes(screenKey)) {
    if (!candidates.includes(screenKey)) candidates.push(screenKey);
    if (SCREEN_ALIASES[screenKey]) {
      for (const alias of SCREEN_ALIASES[screenKey]) {
        if (!candidates.includes(alias)) candidates.push(alias);
      }
    }
  }

  let screenMask = null;
  let maskFile = null;
  for (const name of candidates) {
    const p = path.join(masksDir, `${name}.json`);
    if (fs.existsSync(p)) {
      screenMask = loadJsonIfExists(p);
      maskFile = p;
      break;
    }
  }

  if (!defaultMask && !screenMask) return null;

  // "extends": "<mask>" inherits ignoreRects (and unset threshold / maxDiffPercent) from another mask.
  let baseMask = null;
  if (screenMask?.extends) {
    baseMask = loadJsonIfExists(path.join(masksDir, `${screenMask.extends}.json`));
    if (!baseMask) console.warn(`Warning: mask ${maskFile} extends missing ${screenMask.extends}.json`);
  }

  return {
    maskFile,
    description: screenMask?.description ?? defaultMask?.description ?? "",
    threshold: screenMask?.threshold ?? baseMask?.threshold ?? defaultMask?.threshold,
    maxDiffPercent: screenMask?.maxDiffPercent ?? baseMask?.maxDiffPercent ?? defaultMask?.maxDiffPercent,
    includeAA: screenMask?.includeAA ?? baseMask?.includeAA ?? defaultMask?.includeAA ?? false,
    ignoreRects: [
      ...(Array.isArray(defaultMask?.ignoreRects) ? defaultMask.ignoreRects : []),
      ...(Array.isArray(baseMask?.ignoreRects) ? baseMask.ignoreRects : []),
      ...(Array.isArray(screenMask?.ignoreRects) ? screenMask.ignoreRects : []),
    ],
    defaultUnits: screenMask?.units ?? defaultMask?.units ?? "pixels",
  };
}

function buildMaskAndApply(baselineData, currentData, width, height, maskConfig) {
  const maskedMap = new Uint8Array(width * height);
  const workingCurrent = Buffer.from(currentData);
  const appliedRects = [];

  if (maskConfig && Array.isArray(maskConfig.ignoreRects)) {
    for (const rect of maskConfig.ignoreRects) {
      const units = rect.units ?? maskConfig.defaultUnits ?? "pixels";
      const rx = units === "normalized" ? Math.round(rect.x * width) : Math.round(rect.x);
      const ry = units === "normalized" ? Math.round(rect.y * height) : Math.round(rect.y);
      const rw = units === "normalized" ? Math.round(rect.width * width) : Math.round(rect.width);
      const rh = units === "normalized" ? Math.round(rect.height * height) : Math.round(rect.height);

      const x0 = Math.max(0, Math.min(width, rx));
      const y0 = Math.max(0, Math.min(height, ry));
      const x1 = Math.max(x0, Math.min(width, rx + rw));
      const y1 = Math.max(y0, Math.min(height, ry + rh));

      for (let y = y0; y < y1; y++) {
        const rowOffset = y * width;
        for (let x = x0; x < x1; x++) {
          const idx = rowOffset + x;
          if (!maskedMap[idx]) {
            maskedMap[idx] = 1;
            const p = idx * 4;
            workingCurrent[p] = baselineData[p];
            workingCurrent[p + 1] = baselineData[p + 1];
            workingCurrent[p + 2] = baselineData[p + 2];
            workingCurrent[p + 3] = baselineData[p + 3];
          }
        }
      }

      appliedRects.push({
        x: x0,
        y: y0,
        width: x1 - x0,
        height: y1 - y0,
        reason: rect.reason ?? "",
      });
    }
  }

  let maskedPixels = 0;
  for (let i = 0; i < maskedMap.length; i++) {
    if (maskedMap[i]) maskedPixels++;
  }

  return { workingCurrent, maskedMap, maskedPixels, appliedRects };
}

function overlayMaskedTint(diffData, maskedMap, width, height) {
  for (let y = 0; y < height; y++) {
    for (let x = 0; x < width; x++) {
      const idx = y * width + x;
      if (!maskedMap[idx]) continue;

      const isBorder =
        x === 0 ||
        x === width - 1 ||
        y === 0 ||
        y === height - 1 ||
        !maskedMap[idx - 1] ||
        !maskedMap[idx + 1] ||
        !maskedMap[idx - width] ||
        !maskedMap[idx + width];

      const p = idx * 4;
      if (isBorder) {
        diffData[p] = 0;
        diffData[p + 1] = 200;
        diffData[p + 2] = 255;
        diffData[p + 3] = 255;
      } else {
        diffData[p] = Math.round(diffData[p] * 0.75);
        diffData[p + 1] = Math.min(255, Math.round(diffData[p + 1] * 0.75 + 45));
        diffData[p + 2] = Math.min(255, Math.round(diffData[p + 2] * 0.75 + 70));
        diffData[p + 3] = 255;
      }
    }
  }
}

function pairFiles(baselineFiles, currentFiles, screenFilter, currentDir) {
  // baselineFiles: [{ file, name }] where file may include a set folder (midgame/missions.png)
  const baseInfo = baselineFiles.map((b) => ({ file: b.file, name: b.name, ...classifyFilename(b.name) }));
  // mtime lets reused label folders prefer this run's shot over stale ones from older runs.
  const currInfo = currentFiles.map((file) => ({
    file,
    mtime: currentDir ? fs.statSync(path.join(currentDir, file)).mtimeMs : 0,
    ...classifyFilename(file),
  }));
  const newestFirst = (a, c) => c.mtime - a.mtime || a.file.localeCompare(c.file);

  const filteredBase = screenFilter
    ? baseInfo.filter((b) => b.screen && screenFilter.has(b.screen))
    : baseInfo;

  const usedCurr = new Set();
  const usedBase = new Set();
  const pairs = [];

  // Pass 0: subject match (quest-<id> / battle-<encounter> baselines pair only with that id)
  for (const b of filteredBase) {
    if (!b.subject) continue;
    const curr = currInfo
      .filter((c) => !usedCurr.has(c.file) && subjectKey(c.stem) === b.stem)
      .sort(newestFirst)[0];
    if (curr) {
      usedBase.add(b.file);
      usedCurr.add(curr.file);
      pairs.push({
        screen: b.stem,
        canonicalScreen: b.screen,
        matchType: "subject",
        baselineFile: b.file,
        currentFile: curr.file,
      });
    }
  }

  // Pass 1: exact filename match
  for (const b of filteredBase) {
    if (usedBase.has(b.file)) continue;
    const exactCurr = currInfo.find((c) => !usedCurr.has(c.file) && c.file.toLowerCase() === b.name.toLowerCase());
    if (exactCurr) {
      usedBase.add(b.file);
      usedCurr.add(exactCurr.file);
      pairs.push({
        screen: b.screen ?? b.stem,
        canonicalScreen: b.screen,
        matchType: "exact",
        baselineFile: b.file,
        currentFile: exactCurr.file,
      });
    }
  }

  // Pass 2: logical screen match (highest rank first); subject baselines never act as fallback
  for (const b of filteredBase) {
    if (usedBase.has(b.file) || !b.screen || b.subject) continue;
    const candidates = currInfo
      .filter((c) => !usedCurr.has(c.file) && c.screen === b.screen)
      .sort((a, c) => c.rank - a.rank || newestFirst(a, c));

    if (candidates.length > 0) {
      const chosen = candidates[0];
      usedBase.add(b.file);
      usedCurr.add(chosen.file);
      pairs.push({
        screen: b.screen,
        canonicalScreen: b.screen,
        matchType: "screen",
        baselineFile: b.file,
        currentFile: chosen.file,
      });
    }
  }

  const missingInCurrent = filteredBase
    .filter((b) => !usedBase.has(b.file) && !b.subject)
    .map((b) => ({
      file: b.file,
      screen: b.screen ?? b.stem,
    }));
  // Subject baselines for quests/encounters this run did not capture (informational only).
  const subjectNotCaptured = filteredBase.filter((b) => !usedBase.has(b.file) && b.subject).map((b) => b.file);

  const unmatchedInCurrent = currInfo
    .filter((c) => !usedCurr.has(c.file))
    .filter((c) => !screenFilter || (c.screen && screenFilter.has(c.screen)))
    .map((c) => ({
      file: c.file,
      screen: c.screen ?? c.stem,
    }));

  return { pairs, missingInCurrent, unmatchedInCurrent, subjectNotCaptured };
}

/**
 * Root baselines plus optional set folders. A set PNG overrides the root PNG with the same name
 * (e.g. midgame/missions.png replaces missions.png for a Ch5-6 run); root PNGs stay as fallback.
 */
function collectBaselines(baselineDir, sets) {
  const byName = new Map();
  for (const name of listPngs(baselineDir)) {
    byName.set(name.toLowerCase(), { file: name, name, absPath: path.join(baselineDir, name), set: null });
  }
  const missingSets = [];
  for (const set of sets) {
    const setDir = path.join(baselineDir, set);
    if (!fs.existsSync(setDir)) {
      missingSets.push(set);
      continue;
    }
    for (const name of listPngs(setDir)) {
      byName.set(name.toLowerCase(), {
        file: `${set}/${name}`,
        name,
        absPath: path.join(setDir, name),
        set,
      });
    }
  }
  const list = [...byName.values()].sort((a, b) => a.name.localeCompare(b.name));
  return { list, missingSets };
}

function buildMarkdownReport(report) {
  const lines = [];
  lines.push(`# Visual Regression Report: \`${report.runLabel}\``);
  lines.push("");
  lines.push(`- **Timestamp:** ${report.timestamp}`);
  lines.push(`- **Baseline Dir:** \`${report.baselineDir}\``);
  lines.push(`- **Current Dir:** \`${report.currentDir}\``);
  lines.push(`- **Output Dir:** \`${report.outDir}\``);
  lines.push(`- **Masks Dir:** \`${report.masksDir}\``);
  lines.push(`- **Baseline Sets:** ${report.baselineSets.length ? report.baselineSets.map((s) => `\`${s}\``).join(", ") : "_(root only)_"}`);
  lines.push(`- **Default Threshold:** \`${report.defaultThreshold}\` | **Default Max Diff %:** \`${report.defaultMaxDiffPercent}%\``);
  lines.push(
    `- **Summary:** ${report.summary.passed} passed, ${report.summary.failed} failed, ${report.summary.sizeMismatch} size mismatch, ${report.summary.missingInCurrent} missing in current, ${report.summary.unmatchedInCurrent} unmatched in current`
  );
  lines.push("");

  if (report.results.length > 0) {
    lines.push("## Comparisons");
    lines.push("");
    lines.push("| Screen | Baseline | Current | Size | Threshold | Masked | Diff Pixels | Diff % | Max % | Status | Diff Image |");
    lines.push("| --- | --- | --- | --- | --- | --- | ---: | ---: | ---: | --- | --- |");
    for (const r of report.results) {
      const sizeStr = r.dimensions ? `${r.dimensions.width}x${r.dimensions.height}` : `${r.baselineDimensions?.width}x${r.baselineDimensions?.height} vs ${r.currentDimensions?.width}x${r.currentDimensions?.height}`;
      const maskedStr = r.maskedPercent !== undefined ? `${r.maskedPercent.toFixed(2)}%` : "-";
      const diffPxStr = r.diffPixels !== undefined ? String(r.diffPixels) : "-";
      const diffPctStr = r.diffPercent !== undefined ? `${r.diffPercent.toFixed(4)}%` : "-";
      const diffImgCell = r.diffImage ? `[\`${path.basename(r.diffImage)}\`](./${path.basename(r.diffImage)})` : "-";
      const statusBadge = r.status === "pass" ? "PASS" : r.status === "size_mismatch" ? "SIZE_MISMATCH" : "FAIL";
      lines.push(
        `| \`${r.screen}\` | \`${r.baselineFile}\` | \`${r.currentFile}\` | ${sizeStr} | ${r.threshold} | ${maskedStr} | ${diffPxStr} | ${diffPctStr} | ${r.maxDiffPercent}% | **${statusBadge}** | ${diffImgCell} |`
      );
    }
    lines.push("");
  } else {
    lines.push("## Comparisons");
    lines.push("");
    lines.push("_No paired screenshots were found to compare._");
    lines.push("");
  }

  const maskedResults = report.results.filter((r) => r.mask && r.mask.appliedRects.length > 0);
  if (maskedResults.length > 0) {
    lines.push("## Applied Masks");
    lines.push("");
    for (const r of maskedResults) {
      lines.push(`### \`${r.screen}\` (\`${path.basename(r.mask.maskFile)}\`)`);
      if (r.mask.description) lines.push(`${r.mask.description}`);
      lines.push("");
      for (const rect of r.mask.appliedRects) {
        const reason = rect.reason ? ` — ${rect.reason}` : "";
        lines.push(`- \`[${rect.x}, ${rect.y}, ${rect.width}x${rect.height}]\`${reason}`);
      }
      lines.push("");
    }
  }

  if (report.missingInCurrent.length > 0) {
    lines.push("## Missing in Current");
    lines.push("");
    for (const m of report.missingInCurrent) {
      lines.push(`- \`${m.file}\` (screen: \`${m.screen}\`)`);
    }
    lines.push("");
  }

  if (report.subjectNotCaptured.length > 0) {
    lines.push("## Subject Baselines Not Captured (info)");
    lines.push("");
    lines.push(report.subjectNotCaptured.map((f) => `\`${f}\``).join(", "));
    lines.push("");
  }

  if (report.unmatchedInCurrent.length > 0) {
    lines.push("## Unmatched in Current");
    lines.push("");
    for (const u of report.unmatchedInCurrent) {
      lines.push(`- \`${u.file}\` (classified as: \`${u.screen}\`)`);
    }
    lines.push("");
  }

  return lines.join("\n");
}

function main() {
  const opts = parseArgs(process.argv.slice(2));
  if (opts.help) {
    printHelp();
    process.exit(0);
  }
  if (!opts.currentDir) {
    printHelp();
    console.error("Error: --current-dir is required.");
    process.exit(2);
  }

  const cwd = process.cwd();
  const baselineDir = path.resolve(cwd, opts.baselineDir);
  const currentDir = path.resolve(cwd, opts.currentDir);
  const runLabel = opts.runLabel || path.basename(currentDir) || "run";
  const outDir = path.resolve(cwd, opts.outDir || path.join("Screenshots", "diff", runLabel));
  const masksDir = path.resolve(cwd, opts.masksDir);

  if (!fs.existsSync(currentDir)) {
    console.error(`Error: --current-dir does not exist: ${currentDir}`);
    process.exit(2);
  }

  fs.mkdirSync(outDir, { recursive: true });

  const { list: baselineFiles, missingSets } = collectBaselines(baselineDir, opts.baselineSets);
  const currentFiles = listPngs(currentDir);
  for (const set of missingSets) {
    console.warn(`Warning: baseline set folder not found: ${path.join(baselineDir, set)}`);
  }
  const baselineByFile = new Map(baselineFiles.map((b) => [b.file, b]));

  if (!fs.existsSync(baselineDir) || baselineFiles.length === 0) {
    console.warn(
      `Warning: No baseline PNGs found in ${baselineDir}. Run Tools/gf-visual-diff/bootstrap-baselines.ps1 or capture baselines (1600x900, seed 42).`
    );
  }

  const { pairs, missingInCurrent, unmatchedInCurrent, subjectNotCaptured } = pairFiles(
    baselineFiles,
    currentFiles,
    opts.screens,
    currentDir
  );

  const results = [];
  for (const pair of pairs) {
    const baselinePath = baselineByFile.get(pair.baselineFile).absPath;
    const currentPath = path.join(currentDir, pair.currentFile);

    const baselinePng = PNG.sync.read(fs.readFileSync(baselinePath));
    const currentPng = PNG.sync.read(fs.readFileSync(currentPath));

    const stem = path.basename(pair.baselineFile, path.extname(pair.baselineFile)).toLowerCase();
    const maskConfig = loadMaskForScreen(masksDir, pair.canonicalScreen ?? pair.screen, stem);
    const effectiveThreshold = maskConfig?.threshold ?? opts.threshold;
    const effectiveMaxDiff = maskConfig?.maxDiffPercent ?? opts.maxDiffPercent;
    const includeAA = maskConfig?.includeAA ?? false;

    if (baselinePng.width !== currentPng.width || baselinePng.height !== currentPng.height) {
      results.push({
        screen: pair.screen,
        matchType: pair.matchType,
        baselineFile: pair.baselineFile,
        currentFile: pair.currentFile,
        status: "size_mismatch",
        baselineDimensions: { width: baselinePng.width, height: baselinePng.height },
        currentDimensions: { width: currentPng.width, height: currentPng.height },
        threshold: effectiveThreshold,
        maxDiffPercent: effectiveMaxDiff,
      });
      continue;
    }

    const { width, height } = baselinePng;
    const totalPixels = width * height;
    const { workingCurrent, maskedMap, maskedPixels, appliedRects } = buildMaskAndApply(
      baselinePng.data,
      currentPng.data,
      width,
      height,
      maskConfig
    );

    const diffPng = new PNG({ width, height });
    const diffPixels = pixelmatch(
      baselinePng.data,
      workingCurrent,
      diffPng.data,
      width,
      height,
      {
        threshold: effectiveThreshold,
        includeAA,
      }
    );

    if (maskedPixels > 0) {
      overlayMaskedTint(diffPng.data, maskedMap, width, height);
    }

    // One diff per baseline file so two battle pairs no longer overwrite each other.
    const diffFilename = `${pair.baselineFile.replace(/\.png$/i, "").replace(/[^\w.-]+/g, "_")}-diff.png`;
    const diffPath = path.join(outDir, diffFilename);
    fs.writeFileSync(diffPath, PNG.sync.write(diffPng));

    const comparedPixels = Math.max(1, totalPixels - maskedPixels);
    const diffPercent = (diffPixels / comparedPixels) * 100;
    const maskedPercent = (maskedPixels / totalPixels) * 100;
    const pass = diffPercent <= effectiveMaxDiff;

    results.push({
      screen: pair.screen,
      matchType: pair.matchType,
      baselineFile: pair.baselineFile,
      currentFile: pair.currentFile,
      diffImage: path.relative(cwd, diffPath).replace(/\\/g, "/"),
      dimensions: { width, height },
      totalPixels,
      maskedPixels,
      maskedPercent: Number(maskedPercent.toFixed(4)),
      comparedPixels,
      diffPixels,
      diffPercent: Number(diffPercent.toFixed(6)),
      threshold: effectiveThreshold,
      maxDiffPercent: effectiveMaxDiff,
      status: pass ? "pass" : "fail",
      mask: maskConfig
        ? {
            maskFile: maskConfig.maskFile ? path.relative(cwd, maskConfig.maskFile).replace(/\\/g, "/") : null,
            description: maskConfig.description,
            appliedRects,
          }
        : null,
    });
  }

  const passed = results.filter((r) => r.status === "pass").length;
  const failed = results.filter((r) => r.status === "fail").length;
  const sizeMismatch = results.filter((r) => r.status === "size_mismatch").length;

  const report = {
    tool: "gf-visual-diff",
    supportedScreens: SUPPORTED_SCREENS,
    runLabel,
    timestamp: new Date().toISOString(),
    baselineDir: path.relative(cwd, baselineDir).replace(/\\/g, "/") || ".",
    currentDir: path.relative(cwd, currentDir).replace(/\\/g, "/") || ".",
    outDir: path.relative(cwd, outDir).replace(/\\/g, "/") || ".",
    masksDir: path.relative(cwd, masksDir).replace(/\\/g, "/") || ".",
    baselineSets: opts.baselineSets,
    defaultThreshold: opts.threshold,
    defaultMaxDiffPercent: opts.maxDiffPercent,
    summary: {
      totalCompared: results.length,
      passed,
      failed,
      sizeMismatch,
      missingInCurrent: missingInCurrent.length,
      unmatchedInCurrent: unmatchedInCurrent.length,
      subjectNotCaptured: subjectNotCaptured.length,
    },
    results,
    missingInCurrent,
    unmatchedInCurrent,
    subjectNotCaptured,
  };

  const jsonPath = path.join(outDir, "report.json");
  const mdPath = path.join(outDir, "report.md");
  fs.writeFileSync(jsonPath, JSON.stringify(report, null, 2) + "\n", "utf8");
  fs.writeFileSync(mdPath, buildMarkdownReport(report) + "\n", "utf8");

  console.log(`=== gf-visual-diff: ${runLabel} ===`);
  console.log(`Compared: ${results.length} | Passed: ${passed} | Failed: ${failed} | SizeMismatch: ${sizeMismatch}`);
  console.log(`Missing in current: ${missingInCurrent.length} | Unmatched in current: ${unmatchedInCurrent.length}`);
  for (const r of results) {
    if (r.status === "size_mismatch") {
      console.log(`  [${r.status.toUpperCase()}] ${r.screen}: ${r.baselineFile} vs ${r.currentFile}`);
    } else {
      console.log(
        `  [${r.status.toUpperCase()}] ${r.screen} (${r.matchType}: ${r.baselineFile}): diff=${r.diffPercent.toFixed(4)}% (${r.diffPixels}/${r.comparedPixels} px, masked=${r.maskedPercent.toFixed(2)}%) -> ${r.diffImage}`
      );
    }
  }
  console.log(`Report JSON: ${path.relative(cwd, jsonPath).replace(/\\/g, "/")}`);
  console.log(`Report MD:   ${path.relative(cwd, mdPath).replace(/\\/g, "/")}`);

  if (opts.failOnDiff && (failed > 0 || sizeMismatch > 0 || results.length === 0)) {
    process.exit(1);
  }
}

main();
