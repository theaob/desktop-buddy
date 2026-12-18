# Statistics test checklist

Goal: Desktop Buddy keeps track of how long the buddy was on screen, how many times it was clicked, and a few other things it got up to, and shows them in a Statistics window.

Get the build the same way as before: download the `DesktopBuddy-win-x64` artifact from the pull request's latest **build** run. Exit the old version first.

| # | What to do | What should happen | Pass? |
| --- | --- | --- | --- |
| 1 | Right-click the tray icon | There is a new **Statistics...** item above Settings. The buddy's own right-click menu has it too | |
| 2 | Open Statistics on a first run | Two columns, **Today** and **All time**. Times say "under a minute", counts are 0. The line below says counting started today, on 1 day | |
| 3 | Leave it open for a couple of minutes | **On screen** and **Desktop Buddy running** tick up to "1 min", "2 min" without reopening the window | |
| 4 | Click the buddy 5 times | **Clicks** goes up by 5 in both columns | |
| 5 | Drag the buddy somewhere and drop it | **Picked up and carried** goes up by 1. A drag doesn't count as a click | |
| 6 | Pet it until it rolls over, or scratch it when it asks | **Belly rubs** goes up | |
| 7 | Hide the buddy from the tray for 2 minutes, then show it | **Desktop Buddy running** kept counting; **On screen** did not | |
| 8 | Open a fullscreen video for a minute | Same as above: on-screen time pauses while the buddy is hidden for fullscreen | |
| 9 | Leave the PC alone for 3+ minutes with the buddy showing | **On screen** keeps counting; **...while you were there** stops after about 2 minutes away | |
| 10 | Let it nap, play with the yarn (or bone), pounce on the mouse, leave a mess and clean it | **Naps**, **Games played**, **Pounces on the mouse** and **Messes cleaned up** each go up | |
| 11 | Finish a short focus session, get a break reminder, click a reminder away | **Focus sessions finished**, **Break reminders** and **Your reminders done** each go up | |
| 12 | Exit Desktop Buddy and start it again | All the numbers are still there | |
| 13 | Kill it from Task Manager instead, then start it again | At most the last minute is lost | |
| 14 | Use it on a second day | **Today** starts again from zero; **All time** keeps the totals; the line below says 2 days and gives the daily average and the best day | |
| 15 | Press **Reset statistics**, then **No** | Nothing changes | |
| 16 | Press **Reset statistics**, then **Yes** | Everything goes back to zero and counting starts from today | |
| 17 | Look in `%APPDATA%\DesktopBuddy` | The numbers are in `stats.json`, next to `settings.json` | |
