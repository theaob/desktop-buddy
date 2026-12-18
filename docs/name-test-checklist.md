# Buddy name test checklist

Goal: you can give the buddy a name, and it uses it.

Get the build the same way as before: download the `DesktopBuddy-win-x64` artifact from the pull request's latest **build** run. Exit the old version first.

| # | What to do | What should happen | Pass? |
| --- | --- | --- | --- |
| 1 | Open Settings | There is a **Name** box above the buddy picker, empty, with a grey line under it: "Leave empty to call it Buddy." (or the picked buddy's own name, such as Mocha) | |
| 2 | Hover the tray icon and the buddy, before naming it | The tray says "Buddy - Desktop Buddy" (or "Mocha - Desktop Buddy"); the buddy's tooltip says "Buddy: click to pet, drag to move" | |
| 3 | Type "Noodle" in the Name box | The tray and buddy tooltips change to Noodle as you type. The buddy doesn't speak yet | |
| 4 | Click another control, or close Settings | The buddy hops and says hello to Noodle once, in its own voice (mrrp, wuf or tweet) | |
| 5 | Exit and start the app again | The name is still Noodle in Settings and on the tooltips | |
| 6 | Try to type more than 24 characters, or only spaces | It stops at 24. Only spaces counts as no name | |
| 7 | Clear the box with a designed buddy picked, then pick a different buddy | The hint and the tooltips follow the picked buddy's own name (Bean, Skye, ...) | |
| 8 | Give it a name, hide the buddy from the tray, and let a reminder come due | The Windows notification's title is "Reminder from Noodle" | |
| 9 | Pick a dog, then a bird, and rename each | The hello line is a woof for dogs and a tweet for birds | |
