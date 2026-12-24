const test = require('node:test');
const assert = require('node:assert');
const ProblemLog = require('../js/problem.js');

function fakeStorage() {
  const map = new Map();
  return {
    getItem: (k) => (map.has(k) ? map.get(k) : null),
    setItem: (k, v) => map.set(k, String(v)),
    removeItem: (k) => map.delete(k),
    size: () => map.size
  };
}

test('a reference is a stable, quotable string', () => {
  const a = ProblemLog.mint(1700000000000, 0.5);
  const b = ProblemLog.mint(1700000000000, 0.5);
  assert.match(a, /^SL-[0-9A-Z]+-[0-9A-Z]{4}$/);
  assert.equal(a, b, 'the same moment and the same noise must give the same reference');
  assert.notEqual(a, ProblemLog.mint(1700000000000, 0.6));
});

test('a recorded problem is kept with its reference and can be read back', () => {
  const storage = fakeStorage();
  const entry = ProblemLog.record('signup', 'storage refused the write', { storage, console: false, now: 1700000000000, random: 0.25 });
  const kept = ProblemLog.recent(storage);
  assert.equal(kept.length, 1);
  assert.equal(kept[0].reference, entry.reference);
  assert.equal(kept[0].where, 'signup');
  assert.equal(kept[0].message, 'storage refused the write');
});

test('the log keeps the newest twenty and drops the rest', () => {
  const storage = fakeStorage();
  for (let i = 0; i < 25; i++) {
    ProblemLog.record('signup', 'problem ' + i, { storage, console: false, now: 1700000000000 + i * 1000, random: i / 100 });
  }
  const kept = ProblemLog.recent(storage);
  assert.equal(kept.length, ProblemLog.LIMIT);
  assert.equal(kept[kept.length - 1].message, 'problem 24');
  assert.equal(kept[0].message, 'problem 5');
});

test('a corrupt store is read as empty instead of throwing', () => {
  const storage = fakeStorage();
  storage.setItem(ProblemLog.KEY, '{not json');
  assert.deepEqual(ProblemLog.recent(storage), []);
});

test('a store that refuses writes still produces a reference', () => {
  const refusing = { getItem: () => null, setItem: () => { throw new Error('quota'); }, removeItem: () => {} };
  const entry = ProblemLog.record('login', 'quota', { storage: refusing, console: false, now: 1700000000000, random: 0.1 });
  assert.match(entry.reference, /^SL-/);
});

test('the console line carries the same reference', () => {
  const lines = [];
  const original = console.error;
  console.error = (line) => lines.push(String(line));
  try {
    const entry = ProblemLog.record('signup', 'boom', { storage: fakeStorage(), now: 1700000000000, random: 0.9 });
    assert.equal(lines.length, 1);
    assert.ok(lines[0].includes('reference=' + entry.reference), lines[0]);
  } finally {
    console.error = original;
  }
});

test('recording with no storage at all still works and still gives a reference', () => {
  // This is the case the page actually hits when localStorage is blocked: no storage, no throw.
  const entry = ProblemLog.record('signup', 'no storage available', { console: false, now: 1700000000000, random: 0.3 });
  assert.match(entry.reference, /^SL-/);
});
