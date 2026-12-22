// Run from a clean, detached checkout with the complete tag history.
import { execFileSync } from 'node:child_process';
import { writeFileSync } from 'node:fs';

function git(...args) {
  return execFileSync('git', args, { encoding: 'utf8' }).trimEnd();
}

function requireCondition(ok, message) {
  if (!ok) throw new Error(message);
}

const stable = /^(0|[1-9]\d*)\.(0|[1-9]\d*)\.(0|[1-9]\d*)$/;
function valid(version) {
  return stable.test(version) && version.split('.').every(n => Number(n) <= 2147483647);
}

function compare(a, b) {
  const parts = b.split('.');
  return a.split('.').map((part, i) => Number(part) - Number(parts[i])).find(n => n !== 0) ?? 0;
}

const request = process.argv[2] ?? '';
const version = request.slice('release/'.length);
requireCondition(request.startsWith('release/') && valid(version), 'Expected release/X.Y.Z, for example release/2.2.1.');
const tag = 'v' + version;
const ref = 'refs/tags/' + request;
const source = git('rev-parse', 'HEAD');
requireCondition(git('rev-parse', '--abbrev-ref', 'HEAD') === 'HEAD', 'Use a detached checkout.');
requireCondition(git('rev-parse', ref + '^{commit}') === source, 'The requested tag does not match HEAD.');
requireCondition(!git('status', '--porcelain'), 'Use a clean checkout.');
requireCondition(git('rev-parse', '--is-shallow-repository') === 'false', 'Fetch the full history and tags.');

const releases = git('tag', '--list').split('\n')
  .map(name => ({ name, number: name.replace(/^v/, '') }))
  .filter(r => valid(r.number))
  .sort((a, b) => compare(b.number, a.number));
const previous = releases[0];
requireCondition(previous && compare(version, previous.number) > 0,
  'Choose a version above ' + previous?.name + '. Published tags are immutable.');

const manifestPath = 'package.json';
const notesPath = 'CHANGELOG.md';
const manifest = JSON.parse(git('show', 'HEAD:' + manifestPath));
requireCondition(manifest.name === 'com.infinitex.bflibrary', 'Unexpected package identifier.');
const last = 'refs/tags/' + previous.name;
const prior = JSON.parse(git('show', last + ':' + manifestPath));
requireCondition(prior.name === manifest.name && prior.version === previous.number, 'Check the previous release manifest.');

// Published commits contain generated metadata. Development continues on their source parent.
const trailer = git('log', '-1', '--format=%B', last).match(/^BFLibrary-Source: ([0-9a-f]{40})$/m);
const base = trailer ? git('rev-parse', last + '^1') : git('rev-parse', last + '^{commit}');
requireCondition(!trailer || trailer[1] === base, 'Invalid release history.');
requireCondition(git('merge-base', base, source) === base, 'Include the previous release source before tagging.');
// The UPM package lives at the repository root. Exclude tooling and release documentation.
const paths = ['.', ':(exclude).github', ':(exclude).idea', ':(exclude).gitignore',
  ':(exclude)README.md', ':(exclude)README.md.meta', ':(exclude)CHANGELOG.md', ':(exclude)CHANGELOG.md.meta'];
requireCondition(git('diff', '--name-only', base, source, '--', ...paths),
  'No package changes since ' + previous.name + '.');

const subjects = git('log', '--no-merges', '--format=%s', base + '..' + source, '--', ...paths);
const annotation = git('for-each-ref', '--format=%(objecttype)', ref) === 'tag'
  ? git('for-each-ref', '--format=%(contents:subject)', ref).trim() : '';
const entries = annotation && annotation !== request && annotation !== tag
  ? [annotation] : subjects.split('\n').filter(Boolean);
requireCondition(entries.length > 0, 'Add a summary to the annotated tag.');
// The original 2.2.0 commit predates CHANGELOG.md.
const historyRef = git('rev-parse', last + '^{commit}') === '044931dcd533c7e8dc1afa31f47f8ccb1bf519ba' ? 'HEAD' : last;
const history = git('show', historyRef + ':' + notesPath);
requireCondition(history.split('\n').includes('## ' + previous.number), 'Missing previous release notes.');
requireCondition(/^# Changelog\s/.test(history), 'Expected a Changelog heading.');
const notes = ['# Changelog', '', '## ' + version, '', ...entries.map(line => '- ' + line),
  '', history.slice('# Changelog'.length).trim(), ''].join('\n');

manifest.version = version;
writeFileSync(manifestPath, JSON.stringify(manifest, null, 2) + '\n');
writeFileSync(notesPath, notes);
git('add', '--', manifestPath, notesPath);
git('diff', '--cached', '--check');
git('commit', '-m', 'Release BFLibrary ' + tag, '-m', 'BFLibrary-Source: ' + source);
const published = JSON.parse(git('show', 'HEAD:' + manifestPath));
requireCondition(published.name === 'com.infinitex.bflibrary' && 'v' + published.version === tag,
  'Generated package does not match the release tag.');
requireCondition(git('show', 'HEAD:' + notesPath) === notes.trimEnd(), 'Generated release notes do not match.');
requireCondition(git('diff', '--name-only', source, 'HEAD', '--', ':(exclude)package.json', ':(exclude)CHANGELOG.md') === '',
  'Unexpected package changes in the release commit.');
console.log('Validated ' + tag + ' from ' + request + ' at ' + source);
