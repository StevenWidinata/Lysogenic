// Runtime/Core/WebPage.cs's way out to the page. The page may not have the function (another template), so it's asked for first.
mergeInto(LibraryManager.library, {
  LysogenicReady: function () {
    if (typeof window.lysogenicReady === "function") window.lysogenicReady();
  }
});
