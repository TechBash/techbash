import { promises as fs } from 'node:fs';
import path from 'node:path';
import { fileURLToPath } from 'node:url';
import * as esbuild from 'esbuild';

const __filename = fileURLToPath(import.meta.url);
const __dirname = path.dirname(__filename);
const root = path.resolve(__dirname, '..');
const stylesRoot = path.join(root, 'site', 'styles');
const scriptsRoot = path.join(root, 'site', 'scripts');
const outputRoot = path.join(root, 'dist', 'assets');

async function exists(targetPath) {
  try {
    await fs.access(targetPath);
    return true;
  } catch {
    return false;
  }
}

async function collectFiles(dir) {
  const result = [];
  if (!(await exists(dir))) {
    return result;
  }

  async function walk(current) {
    const entries = await fs.readdir(current, { withFileTypes: true });
    for (const entry of entries) {
      const full = path.join(current, entry.name);
      if (entry.isDirectory()) {
        await walk(full);
      } else {
        result.push(full);
      }
    }
  }

  await walk(dir);
  return result;
}

function libraryNameFor(filePath) {
  const base = path.basename(filePath, path.extname(filePath));
  const cleaned = base.replace(/[^a-zA-Z0-9_$]/g, '_');
  const first = cleaned.charAt(0);
  const safe = /^[a-zA-Z_$]$/.test(first) ? cleaned : `Lib_${cleaned}`;
  return safe || 'AssetLibrary';
}

function isPartial(filePath) {
  return path.basename(filePath).startsWith('_');
}

async function processCss(sourceFile, outFile) {
  await fs.mkdir(path.dirname(outFile), { recursive: true });
  await esbuild.build({
    entryPoints: [sourceFile],
    outfile: outFile,
    bundle: true,
    minify: true,
    sourcemap: false,
    target: 'es2020',
    external: ['/images/*', '/icons/*', '/fonts/*'],
    loader: {
      '.css': 'css'
    }
  });
}

async function processTypeScript(sourceFile, outFile) {
  await fs.mkdir(path.dirname(outFile), { recursive: true });
  await esbuild.build({
    entryPoints: [sourceFile],
    outfile: outFile,
    bundle: true,
    minify: true,
    sourcemap: false,
    target: 'es2020',
    format: 'iife',
    globalName: libraryNameFor(sourceFile),
    platform: 'browser'
  });
}

async function run() {
  await fs.rm(outputRoot, { recursive: true, force: true });
  await fs.mkdir(outputRoot, { recursive: true });

  const styleFiles = await collectFiles(stylesRoot);
  for (const file of styleFiles) {
    if (path.extname(file).toLowerCase() !== '.css' || isPartial(file)) {
      continue;
    }
    const rel = path.relative(stylesRoot, file);
    await processCss(file, path.join(outputRoot, rel));
    console.log(`CSS: ${rel}`);
  }

  const scriptFiles = await collectFiles(scriptsRoot);
  for (const file of scriptFiles) {
    const ext = path.extname(file).toLowerCase();
    if ((ext !== '.ts' && ext !== '.js') || isPartial(file)) {
      continue;
    }
    const rel = path.relative(scriptsRoot, file);
    const relNoExt = rel.slice(0, -ext.length);
    await processTypeScript(file, path.join(outputRoot, 'scripts', `${relNoExt}.js`));
    console.log(`JS: ${rel} -> scripts/${relNoExt}.js`);
  }

  console.log('Asset pipeline completed.');
}

run().catch(err => {
  console.error(err);
  process.exitCode = 1;
});
