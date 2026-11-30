// Forwards raw browser key events to C# (WebKeyInput -> KeyStateTracker) so movement keys survive keyboard tools
// such as UniKey (Telex) that replace keystrokes with injected characters. Batch format, one event per line:
// "d|key|code" (keydown), "u|key|code" (keyup), "b" (window lost focus).
mergeInto(LibraryManager.library, {
  CC_Keys_Start: function () {
    if (window.__ccKeys) return;
    var q = [];
    window.__ccKeys = q;
    var clean = function (s) { return (s || "").replace(/[|\n]/g, ""); };
    window.addEventListener("keydown", function (e) { q.push("d|" + clean(e.key) + "|" + clean(e.code)); }, true);
    window.addEventListener("keyup", function (e) { q.push("u|" + clean(e.key) + "|" + clean(e.code)); }, true);
    window.addEventListener("blur", function () { q.push("b"); }, true);
  },

  CC_Keys_Drain: function () {
    var q = window.__ccKeys;
    if (!q || q.length === 0) return 0;
    var s = q.join("\n") + "\n";
    q.length = 0;
    return stringToNewUTF8(s);
  }
});
