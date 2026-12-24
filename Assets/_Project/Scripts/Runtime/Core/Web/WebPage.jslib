// Runtime/Core/WebPage.cs's way out to the page. The page may not have the function (another template), so it's asked for first.
mergeInto(LibraryManager.library, {
  LysogenicReady: function () {
    if (typeof window.lysogenicReady === "function") window.lysogenicReady();
  },
  LysogenicOpen: function (address) {
    // Not "noopener" in the call: that always returns null, so a blocked tab would look the same as an open one.
    var tab = window.open(UTF8ToString(address), "_blank");
    if (!tab) return 0;
    tab.opener = null;
    return 1;
  }
});
