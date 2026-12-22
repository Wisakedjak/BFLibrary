import { test } from 'node:test';
import assert from 'node:assert/strict';
import { execFileSync, spawnSync } from 'node:child_process';
import { copyFileSync, mkdirSync, mkdtempSync, rmSync, writeFileSync } from 'node:fs';
import { tmpdir } from 'node:os';
import { join } from 'node:path';

test('Publish successive tags from development without rewriting source or older releases', t => {
  const cwd = mkdtempSync(join(tmpdir(), 'bfl-release-'));
  t.after(() => rmSync(cwd, { recursive: true, force: true }));
  const git = (...args) => execFileSync('git', args, { cwd, encoding: 'utf8' }).trimEnd();
  const write = (path, value) => writeFileSync(join(cwd, path), value);
  const commit = message => {
    git('add', '.');
    git('commit', '-qm', message);
    return git('rev-parse', 'HEAD');
  };
  const prepare = (tag, expectedFailure) => {
    const result = spawnSync(process.execPath, ['.github/release/prepare.mjs', tag], { cwd, encoding: 'utf8' });
    if (expectedFailure) {
      assert.notEqual(result.status, 0);
      assert.match(result.stderr, expectedFailure);
    } else {
      assert.equal(result.status, 0, result.stderr);
      assert.match(result.stdout, /Validated v/);
    }
  };

  git('init', '-q', '-b', 'main');
  git('config', 'user.name', 'Test');
  git('config', 'user.email', 'test@example.invalid');
  git('config', 'commit.gpgsign', 'false');
  git('config', 'core.autocrlf', 'false');
  mkdirSync(join(cwd, '.github/release'), { recursive: true });
  copyFileSync('.github/release/prepare.mjs', join(cwd, '.github/release/prepare.mjs'));
  const manifest = 'package.json';
  const notes = 'CHANGELOG.md';
  write(manifest, '{"name":"com.infinitex.bflibrary","version":"2.2.0","unity":"6000.7"}\n');
  write(notes, '# Changelog\n\n## 2.2.0\n\n- Earlier release\n');
  const initial = commit('Baseline');
  git('tag', 'v2.2.0');
  git('switch', '-q', '--detach');
  for (const tag of ['release/2.2.01', 'v2.2.1', 'release/2.2.1-beta', 'release/2147483648.0.0']) {
    prepare(tag, /Expected release/);
  }
  git('tag', 'release/2.1.9');
  prepare('release/2.1.9', /above v2.2.0/);
  write('README.md', 'docs');
  write('.github/release/example.txt', 'tooling');
  commit('Documentation only');
  git('tag', 'release/2.2.2');
  prepare('release/2.2.2', /No package changes/);
  git('switch', '-q', 'main');
  write('New.cs', '// example\n');
  const first = commit('Örnek özellik');
  git('tag', 'release/2.2.1');
  git('switch', '-q', '--detach');
  prepare('release/2.2.1');
  git('tag', 'v2.2.1');
  assert.equal(JSON.parse(git('show', 'HEAD:' + manifest)).unity, '6000.7');
  assert.equal(git('rev-parse', 'main'), first);
  assert.equal(git('rev-parse', 'release/2.2.1'), first);
  assert.equal(JSON.parse(git('show', 'v2.2.1:' + manifest)).version, '2.2.1');
  assert.match(git('show', 'v2.2.1:' + notes), /## 2.2.1\n\n- Örnek özellik/);
  git('switch', '-q', '--detach', first);
  prepare('release/2.2.1', /above v2.2.1/);
  git('switch', '-q', 'main');
  write('New.cs', '// improved\n');
  const second = commit('Second change');
  git('tag', '-a', 'release/2.2.10', '-m', 'İyileştirmeler');
  git('switch', '-q', '--detach');
  prepare('release/2.2.10');
  git('tag', 'v2.2.10');
  assert.equal(JSON.parse(git('show', 'HEAD:' + manifest)).version, '2.2.10');
  assert.match(git('show', 'HEAD:' + notes), /## 2\.2\.10\n\n- İyileştirmeler\n\n## 2\.2\.1\n\n- Örnek özellik\n\n## 2\.2\.0/);
  assert.equal(git('rev-parse', 'main'), second);
  assert.equal(git('rev-parse', 'v2.2.0'), initial);
  git('switch', '-q', '--detach', first);
  git('tag', 'release/2.2.11');
  prepare('release/2.2.11', /Include the previous/);
  write(manifest, '{"name":"wrong.identifier","version":"2.2.0"}');
  commit('Broken identifier');
  git('tag', 'release/2.2.12');
  prepare('release/2.2.12', /Unexpected package identifier/);
});
