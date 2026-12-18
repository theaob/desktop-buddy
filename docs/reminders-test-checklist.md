# Reminders test checklist

Goal: you can set your own reminders, and the buddy shows each one in its bubble when it's due until you click it.

Get the build the same way as before: download the `DesktopBuddy-win-x64` artifact from the pull request's latest **build** run. Exit the old version first.

| # | What to do | What should happen | Pass? |
| --- | --- | --- | --- |
| 1 | Right-click the tray icon | There is a new **Reminders...** item above Settings. The buddy's own right-click menu has it too | |
| 2 | Open Reminders | It says there are no reminders yet. The time is filled in with the next quarter hour, at least 30 min away | |
| 3 | Type "Stretch", press **10 min**, then **Add reminder** | It appears in the list with today's date and the time 10 min from now | |
| 4 | Press **Add reminder** with nothing typed, or with the time "25:99" | A red line explains what's missing; nothing is added | |
| 5 | Add a one-off reminder for a time earlier today | It says that time has already passed | |
| 6 | Add one for 1-2 minutes from now (type the time) and wait | When it's due the buddy hops and shows it in a bubble with an orange edge, a "Reminder" title and "Click when done" | |
| 7 | Leave it alone for a few minutes | It stays. No belly-scratch asks, grumbles or cleanup lines replace it | |
| 8 | Drag the buddy around while it shows | The bubble follows | |
| 9 | Click the bubble | It goes away, and the one-off reminder is gone from the list | |
| 10 | Add two reminders a minute apart, and wait until both are due | The first shows with "(1 more waiting)"; clicking it shows the second straight away | |
| 11 | Add a reminder with **Every day**, let it show and click it | It stays in the list, now set for tomorrow at the same time | |
| 12 | Add a reminder with **Every weekday** for a Saturday | The list shows it as every weekday; Diagnostics' next reminder is on Monday | |
| 13 | Let a reminder show, then remove it in the Reminders window | The bubble goes away within a second | |
| 14 | Start a focus timer and let a reminder come due | The reminder covers the countdown; after clicking it, the countdown comes back | |
| 15 | Hide the buddy from the tray menu and let a reminder come due | A Windows notification shows it. Show the buddy again: the bubble is waiting until you click it | |
| 16 | Set a reminder, exit Desktop Buddy, wait until after its time, start it again | It shows right away | |
| 17 | Open Diagnostics | A **Reminders** line shows how many are set, how many are due, and when the next one is | |
