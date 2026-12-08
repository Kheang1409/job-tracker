import fs from 'fs';
import path from 'path';

const DIST_DIR = 'dist';
const SOURCE_FILES = [
  'manifest.json',
  'background.js',
  'api.js',
  'content.js',
  'linkedin.js',
  'linkedin.css',
  'indeed.js',
  'indeed.css',
  'autofill.js',
  'autofill.css',
  'popup.html',
  'popup.js',
  'popup.css',
  'review-modal.html',
  'review-modal.js',
  'review-modal.css'
];

function build() {
  console.log('Building JobTracker Extension v2.0.0...');

  if (!fs.existsSync(DIST_DIR)) {
    fs.mkdirSync(DIST_DIR, { recursive: true });
  }

  // Copy source files
  for (const file of SOURCE_FILES) {
    const src = path.join('.', file);
    const dest = path.join(DIST_DIR, file);

    if (fs.existsSync(src)) {
      const dir = path.dirname(dest);
      if (!fs.existsSync(dir)) {
        fs.mkdirSync(dir, { recursive: true });
      }
      fs.copyFileSync(src, dest);
      console.log(`  Copied: ${file}`);
    } else {
      console.warn(`  Warning: ${file} not found`);
    }
  }

  // Copy icons
  const iconsSrc = path.join('.', 'icons');
  const iconsDest = path.join(DIST_DIR, 'icons');
  if (fs.existsSync(iconsSrc)) {
    copyDir(iconsSrc, iconsDest);
    console.log('  Copied: icons/');
  }

  // Validate manifest
  const manifestPath = path.join(DIST_DIR, 'manifest.json');
  const manifest = JSON.parse(fs.readFileSync(manifestPath, 'utf-8'));
  console.log(`\nManifest Validation:`);
  console.log(`  Name: ${manifest.name}`);
  console.log(`  Version: ${manifest.version}`);
  console.log(`  Manifest Version: ${manifest.manifest_version}`);
  console.log(`  Permissions: ${manifest.permissions?.join(', ')}`);
  console.log(`  Host Permissions: ${manifest.host_permissions?.join(', ')}`);
  console.log(`  Content Scripts: ${manifest.content_scripts?.length}`);
  console.log(`  Background: ${manifest.background?.service_worker}`);

  console.log('\nBuild complete!');
  console.log(`Output directory: ${DIST_DIR}/`);
}

function copyDir(src, dest) {
  if (!fs.existsSync(dest)) {
    fs.mkdirSync(dest, { recursive: true });
  }

  for (const entry of fs.readdirSync(src, { withFileTypes: true })) {
    const srcPath = path.join(src, entry.name);
    const destPath = path.join(dest, entry.name);

    if (entry.isDirectory()) {
      copyDir(srcPath, destPath);
    } else {
      fs.copyFileSync(srcPath, destPath);
    }
  }
}

build();