# New Year's gift test checklist

Goal: the first time your PC is on in a new year, the buddy gives you a gift, a wrapped box that opens into a heartwarming message, once a year.

Get the build the same way as before: download the `DesktopBuddy-win-x64` artifact from the pull request's latest **build** run. Exit the old version first.

To test it before January, turn off **Set the time automatically** in Windows Settings > Time & language > Date & time, and move the date into next year. Turn it back on when you're done.

| # | What to do | What should happen | Pass? |
| --- | --- | --- | --- |
| 1 | Start the buddy today | No gift. Diagnostics shows **New Year gift: next on first start in** next year | |
| 2 | Set the date to 1 January next year | Within a second the buddy hops and shows an orange-edged bubble titled **Happy New Year!** saying it got you a little something, with "Click to open" | |
| 3 | Leave it for a few minutes | It stays. Nothing else talks over it | |
| 4 | Click the bubble | The buddy hops again and the bubble now says **My gift to you** with a warm message and "Click to close" | |
| 5 | Click it again | It goes away. Diagnostics now names the year after | |
| 6 | Exit and start the buddy again, and also try 2 January | No second gift | |
| 7 | While the gift shows (before step 4), add a reminder for a minute away and let it come due | The reminder waits; after you close the gift, it shows straight away |
| 8 | Move the date on another year, this time to 5 January (as if the PC was off over the holiday) | A new gift comes straight away, with a different message from last year's | |
| 9 | Hide the buddy from the tray, then let the gift come due | A Windows notification says your buddy has a gift for you. Show the buddy: the wrapped gift is waiting | |
| 10 | Exit before clicking the wrapped gift, start again | The wrapped gift shows again, since it wasn't opened | |
