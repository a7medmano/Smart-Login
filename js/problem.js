/*
 * One reference per problem, so a visitor can say "it broke, SL-K3F9-0A2B" and that string is in the
 * console and in the list this page keeps. A page with no server has no request id to borrow, so it
 * mints its own: a reference is worth exactly as much as the fact that it is written down once.
 */
(function (root, factory) {
  var api = factory(root);
  if (typeof module === 'object' && module.exports) module.exports = api;
  if (root) root.ProblemLog = api;
})(typeof globalThis !== 'undefined' ? globalThis : this, function (root) {
  var KEY = 'sl-problems';
  var LIMIT = 20;
  var PREFIX = 'SL';

  function mint(now, random) {
    var seconds = Math.floor((now === undefined ? Date.now() : now) / 1000).toString(36).toUpperCase();
    var noise = Math.floor((random === undefined ? Math.random() : random) * Math.pow(36, 4))
      .toString(36).toUpperCase();
    while (noise.length < 4) noise = '0' + noise;
    return PREFIX + '-' + seconds + '-' + noise;
  }

  function usableStorage(candidate) {
    try {
      if (!candidate) return null;
      var probe = '__problem-probe__';
      candidate.setItem(probe, '1');
      candidate.removeItem(probe);
      return candidate;
    } catch (e) {
      return null;
    }
  }

  function recent(storage) {
    try {
      var raw = storage && storage.getItem(KEY);
      var parsed = raw ? JSON.parse(raw) : [];
      return Array.isArray(parsed) ? parsed : [];
    } catch (e) {
      return [];
    }
  }

  function record(where, message, options) {
    options = options || {};
    var now = options.now === undefined ? Date.now() : options.now;
    var entry = {
      reference: mint(now, options.random),
      at: new Date(now).toISOString(),
      where: String(where || 'unknown'),
      message: String(message || 'no detail')
    };

    var storage = options.storage === undefined ? usableStorage(root && root.localStorage) : options.storage;
    if (storage) {
      try {
        var kept = recent(storage);
        kept.push(entry);
        storage.setItem(KEY, JSON.stringify(kept.slice(-LIMIT)));
      } catch (e) {
        // A full or blocked store is not worth a second failure on top of the first.
      }
    }

    if (options.console !== false && typeof console !== 'undefined' && console.error) {
      console.error('[' + PREFIX + '] ' + entry.where + ': ' + entry.message + ' reference=' + entry.reference);
    }
    return entry;
  }

  return { KEY: KEY, LIMIT: LIMIT, PREFIX: PREFIX, mint: mint, record: record, recent: recent };
});
