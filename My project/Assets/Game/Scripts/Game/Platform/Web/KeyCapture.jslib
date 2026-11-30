// Forwards raw browser key events to C# (WebKeyInput -> KeyStateTracker) so movement keys survive keyboard tools
// such as UniKey (Telex) that replace keystrokes with injected characters. Batch format, one event per line:
// "d|key|code" (keydown), "u|key|code" (keyup), "b" (window lost focus).
mergeInto(LibraryManager.library, {
  CC_Keys_Start: function () {
    if (window.__ccKeys) return;
    var q = [];
    window.__ccKeys = q;
    var clean = function (s) { return (s || "").replace(/[|\n]/g, ""); };
    var push = function (line) {
      // When full, keep only a release-everything marker: the next drain starts from a clean state.
      if (q.length >= window.__ccKeysCap) { q.length = 0; q.push("b"); }
      q.push(line);
    };
    window.addEventListener("keydown", function (e) { push("d|" + clean(e.key) + "|" + clean(e.code)); }, true);
    window.addEventListener("keyup", function (e) { push("u|" + clean(e.key) + "|" + clean(e.code)); }, true);
    // Only the window itself losing focus (tab switch, click on the parent page) releases keys; blur events of
    // elements inside the page (Unity's hidden input, the canvas) also reach this capture listener and are ignored.
    window.addEventListener("blur", function (e) { if (e.target === window) q.push("b"); }, true);
    document.addEventListener("visibilitychange", function () { if (document.hidden) q.push("b"); });
    // Nobody drains the queue outside a level; never let it grow without bound.
    window.__ccKeysCap = 512;
  },

  CC_Keys_Drain: function () {
    var q = window.__ccKeys;
    if (!q || q.length === 0) return 0;
    var s = q.join("\n") + "\n";
    q.length = 0;
    return stringToNewUTF8(s);
  }
});
