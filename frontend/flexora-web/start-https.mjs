import { spawnSync } from 'node:child_process';
import { mkdtempSync, unlinkSync, rmdirSync } from 'node:fs';
import { tmpdir } from 'node:os';
import { join } from 'node:path';

function run(command, args) {
  const child = spawnSync(command, args, { stdio: 'inherit' });
  if (child.error) throw child.error;
  return child.status ?? 1;
}

if (run('dotnet', ['dev-certs', 'https', '--check', '--trust'])) {
  console.error('Run dotnet dev-certs https --trust once, then retry npm start.');
  process.exit(1);
}

// Angular needs PEM files. Keep them outside the workspace for this run only.
const dir = mkdtempSync(join(tmpdir(), 'flexora-https-'));
const cert = join(dir, 'localhost.pem');
const key = join(dir, 'localhost.key');
try {
  const result = run('dotnet', ['dev-certs', 'https', '--export-path', cert, '--format', 'PEM', '--no-password']);
  if (result) throw new Error('Could not export the localhost development certificate.');
  process.exitCode = run(process.execPath, [
    'node_modules/@angular/cli/bin/ng.js', 'serve', '--ssl', '--ssl-cert', cert,
    '--ssl-key', key, '--proxy-config', 'proxy.conf.json', ...process.argv.slice(2),
  ]);
} finally {
  for (const file of [key, cert]) {
    try { unlinkSync(file); } catch (err) { if (err.code !== 'ENOENT') throw err; }
  }
  rmdirSync(dir);
}
