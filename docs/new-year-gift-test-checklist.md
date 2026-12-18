# New Year's gift test checklist

Goal: on New Year's Day the buddy gives you a gift, a wrapped box that opens into a heartwarming message, once a year.

Get the build the same way as before: download the `DesktopBuddy-win-x64` artifact from the pull request's latest **build** run. Exit the old version first.

To test it before January, turn off **Set the time automatically** in Windows Settings > Time & language > Date & time, and set the date to 1 January. Turn it back on when you're done.

| # | What to do | What should happen | Pass? |
| --- | --- | --- | --- |
| 1 | Set the date to 31 December and start the buddy | No gift. Diagnostics shows **New Year gift: never opened** | |
| 2 | Set the date to 1 January (any time of day) | Within a second the buddy hops and shows an orange-edged bubble titled **Happy New Year!** saying it got you a little something, with "Click to open" | |
| 3 | Leave it for a few minutes | It stays. Nothing else talks over it | |
| 4 | Click the bubble | The buddy hops again and the bubble now says **My gift to you** with a warm message and "Click to close" | |
| 5 | Click it again | It goes away. Diagnostics shows **last opened** with this year | |
| 6 | Exit and start the buddy again, still on 1 January | No second gift | |
| 7 | Set a reminder due on 1 January, then (with a fresh settings file or next year's date) let the gift show | The reminder waits; after you close the gift, the reminder shows straight away | |
| 8 | Set the date to 1 January of the next year | A new gift comes, with a different message from last year's | |
| 9 | Hide the buddy from the tray, then let the gift come due | A Windows notification says your buddy has a gift for you. Show the buddy: the wrapped gift is waiting | |
| 10 | Exit before clicking the wrapped gift, start again on 1 January | The wrapped gift shows again, since it wasn't opened | |
