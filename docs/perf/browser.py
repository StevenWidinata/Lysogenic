"""Which browser the other scripts here open (Phase 23.4). Set BROWSER to chrome or msedge for the installed one, or firefox
for Playwright's own copy (python -m playwright install firefox). Left out: Playwright's Chromium, as in the earlier phases."""
import os
NAME = os.environ.get("BROWSER", "chromium")
FIREFOX = NAME == "firefox"
def launch(p, args):
    """A real window, so the graphics chip draws as it would for a player."""
    if FIREFOX:
        return p.firefox.launch(headless=False, firefox_user_prefs={"media.autoplay.default": 0, "widget.windows.window_occlusion_tracking.enabled": False})
    return p.chromium.launch(headless=False, args=args, **({} if NAME == "chromium" else {"channel": NAME}))
