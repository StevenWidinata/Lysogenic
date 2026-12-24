# The first playtest

Phase 24. Players open the game on itch.io from a link you send them, play, and answer a short form.

## Set up the form (once, about five minutes)

1. Open [script.google.com](https://script.google.com) and start a new project.
2. Replace what's there with [make_form.gs](make_form.gs), then press **Run**. Google asks you to allow it to make forms.
3. The log prints two addresses. Copy the first (it has the word `PROGRESS` in it) onto the last line of `Assets/_Project/Resources/feedback-link.txt`.
4. Open the first address in a private window. You should see the questions without signing in; if not, open the form's **Publish** settings and let anyone with the link respond.
5. Open the second address, go to **Responses** and link a spreadsheet to collect the answers.
6. Build the game again. "Give feedback" now shows on the title and in the pause menu, and a small note appears once, a little after a player takes the lungs. Until the address is there, none of it shows.

The game sends nothing by itself. It opens the form with one line filled in, such as "Version 0.1.0, 23 min this visit, level 4, 15 lung cells, mouse and keyboard, 61 fps on Balanced". The player sees that line and can change or clear it.

## Put it on itch.io (once per build)

1. Build the game, then run `python docs/playtest/pack.py`. It checks the build and makes `Builds/lysogenic-web.zip`.
2. On itch.io, create a new project and choose **HTML** as the kind of project. Upload the zip and tick **This file will be played in the browser**.
3. Under the embed options, choose **Click to launch in fullscreen**.
4. Copy the words from [itch-page.md](itch-page.md), and use the pictures in `docs/playtest/itch/`.
5. Under visibility, choose **Restricted**, tick **Also allow a password to view page** and set one. Save, then open the page in a private window and play for a minute before you send it to anyone.

## Who to ask

Five to eight people is enough to find the big problems. Include at least two who rarely play games and one with a gamepad. If you can watch someone play, don't explain anything: write down where they stop, and what they say.

## Afterwards

Export the answers as a CSV file and hand it over. The summary goes in `docs/playtest/`, and what changes goes into the design doc. **Remove any names or email addresses first: this repo is public.**
