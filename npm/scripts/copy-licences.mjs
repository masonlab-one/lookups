// Copies the repository's licence files next to the npm package before a build, so the published package carries
// them. The copies are not committed (see .gitignore): the files at the repository root are the only source.
import { copyFileSync } from 'node:fs';
import { join } from 'node:path';

for (const name of ['LICENSE-MIT', 'LICENSE-APACHE', 'NOTICE']) {
  copyFileSync(join(import.meta.dirname, '..', '..', name), join(import.meta.dirname, '..', name));
}
